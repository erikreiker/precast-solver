"""Staged strain-compatibility analysis of a cracked prestressed (composite) precast section.

Stage 1 (elastic, uncracked): effective prestress P on the transformed precast section plus the
non-composite moment Mnc.
Stage 2: the composite moment Mc is applied to the composite section. If the section is cracked,
concrete (precast and topping) carries no tension; the strands follow the concrete strain.

Gives the stage-2 curvature, the strand stress increase beyond decompression (delta fps, ACI
24.3.2 / 24.3.4 for Class C members) and the transformed properties of the cracked section in its
final state (Icr for the bilinear live-load deflection).
"""
import math


class FibreSection:
    """Horizontal fibres cut from the section geometry (precast with voids, plus topping polygons)."""

    def __init__(self, geom, top_polys, n_top, strands, Ec, Eps, dy=0.25):
        from .shapes import band
        self.Ec, self.Eps = Ec, Eps
        self.fibres = []   # (y, area, E, is_topping)
        y_lo, H = geom.ymin, geom.ymax
        n = max(1, int(round((H - y_lo) / dy)))
        for i in range(n):
            y0, y1 = y_lo + (H - y_lo) * i / n, y_lo + (H - y_lo) * (i + 1) / n
            a, q = geom.band(y0, y1)
            if a > 1e-12:
                self.fibres.append((q / a, a, Ec, False))
        self.H = H
        self.Htot = H
        if top_polys:
            t_hi = max(p[1] for poly in top_polys for p in poly)
            nt = max(1, int(round((t_hi - H) / dy)))
            for i in range(nt):
                y0, y1 = H + (t_hi - H) * i / nt, H + (t_hi - H) * (i + 1) / nt
                a = q = 0.0
                for poly in top_polys:
                    da, dq = band(poly, y0, y1)
                    a, q = a + da, q + dq
                if a > 1e-12:
                    self.fibres.append((q / a, a, Ec * n_top, True))
            self.Htot = t_hi
        self.strands = [(s.y, s.area) for s in strands]

    def response(self, sigma1, fs1, Mc, cracked, yref, strand_ys=None, bars=()):
        """sigma1(y): precast concrete stress before stage 2 (psi, compression negative).
        fs1: strand stress before stage 2 for each strand. Returns (kappa, eps0, strand stresses)
        for the stage-2 moment Mc (sagging +), strain eps(y) = eps0 - kappa * (y - yref).
        strand_ys: strand heights at this section (draped strands), default the stored ones.
        bars: bonded mild steel [(y, area, Es, stress before stage 2)], elastic."""
        Ec = self.Ec
        strands = self.strands if strand_ys is None else [(y, a) for y, (_, a) in zip(strand_ys, self.strands)]
        steel = [(y, a, self.Eps) for y, a in strands] + [(y, a, E) for y, a, E, _ in bars]
        fs1 = list(fs1) + [f for *_, f in bars]
        s1 = [sigma1(y) if not top else 0.0 for y, a, E, top in self.fibres]

        def forces(eps0, kappa):
            N = M = 0.0
            for (y, a, E, top), s0 in zip(self.fibres, s1):
                d = eps0 - kappa * (y - yref)
                s = s0 + E * d
                if cracked and s > 0:
                    s = 0.0
                ds = s - s0
                N += ds * a
                M += -ds * a * (y - yref)
            for (y, a, Es), f0 in zip(steel, fs1):
                d = eps0 - kappa * (y - yref)
                # concrete at the steel level is already counted in the fibre at that height
                active = (sigma1(y) + Ec * d) <= 0 or not cracked
                N += (Es - (Ec if active else 0.0)) * d * a
                M += -(Es - (Ec if active else 0.0)) * d * a * (y - yref)
            return N, M

        # Newton on (eps0, kappa) with a finite-difference Jacobian; start from the elastic solution
        EA = sum(E * a for y, a, E, top in self.fibres)
        EI = sum(E * a * (y - yref) ** 2 for y, a, E, top in self.fibres)
        e0, k = 0.0, Mc / EI
        for _ in range(60):
            N, M = forces(e0, k)
            rN, rM = N, M - Mc
            if abs(rN) < 1e-3 * max(1.0, abs(Mc) / 100) and abs(rM) < 1e-7 * max(1.0, abs(Mc)):
                break
            he, hk = 1e-9, 1e-10
            N1, M1 = forces(e0 + he, k)
            N2, M2 = forces(e0, k + hk)
            a11, a12 = (N1 - N) / he, (N2 - N) / hk
            a21, a22 = (M1 - M) / he, (M2 - M) / hk
            det = a11 * a22 - a12 * a21
            if det == 0:
                break
            de = (-rN * a22 + rM * a12) / det
            dk = (-a11 * rM + a21 * rN) / det
            # damp large steps
            step = 1.0
            for _ in range(20):
                Nt, Mt = forces(e0 + step * de, k + step * dk)
                if abs(Nt) + abs(Mt - Mc) * 1e-2 <= abs(rN) + abs(rM) * 1e-2 or step < 1e-3:
                    break
                step /= 2
            e0 += step * de
            k += step * dk
        fs = [f0 + Es * (e0 - k * (y - yref)) for (y, a, Es), f0 in zip(steel, fs1)]
        self.last_bar_stresses = fs[len(strands):]   # mild steel stresses (tension +), same order as bars
        self.last_props = self._cracked_props(s1, sigma1, steel, e0, k, yref, cracked)
        return k, e0, fs[:len(strands)]

    def _cracked_props(self, s1, sigma1, steel, e0, kappa, yref, cracked):
        """Transformed properties (in Ec units) of the section in its final state: concrete in
        compression plus the steel (E/Ec, less the concrete it displaces where that concrete is in
        compression). Returns (area, centroid height, I about that centroid) - Eriksson Beam's
        'CompositeCracked' section properties."""
        Ec = self.Ec
        A = Q = I0 = 0.0
        for (y, a, E, top), s0 in zip(self.fibres, s1):
            if not cracked or s0 + E * (e0 - kappa * (y - yref)) <= 0:
                w = a * E / Ec
                A, Q, I0 = A + w, Q + w * y, I0 + w * y * y
        for y, a, Es in steel:
            active = (sigma1(y) + Ec * (e0 - kappa * (y - yref))) <= 0 or not cracked
            w = a * (Es / Ec - (1.0 if active else 0.0))
            A, Q, I0 = A + w, Q + w * y, I0 + w * y * y
        if A <= 0:
            return 0.0, 0.0, 0.0
        cy = Q / A
        return A, cy, I0 - A * cy * cy
