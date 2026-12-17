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


class TransformedCrackedSection:
    """Eriksson Beam's cracked analysis (criteria.cracked_prestress = "eriksson"): one linear strain
    profile over the whole (composite) height, no concrete tension, steel prestrained.

    regions: [(solids, voids, weight)] polygons of the concrete, weight = E / Ec (1 for the precast,
    n_top for a topping); the concrete is integrated exactly above the neutral axis.
    steel: [(y, area, Es / Ec, f0, weight of the concrete it displaces)], f0 the steel stress at zero
    concrete strain (decompression stress for strands; tension +).
    Loads: N (axial, tension +) and M (sagging +, about y = 0).

    For a trial neutral axis at depth c below the top, the section is the linear transformed cracked
    section (concrete above the axis, steel at Es/Ec, less the concrete it displaces above the axis)
    and the concrete stress follows from N - sum f0 A and M + sum f0 A y. The axis is found as
    Eriksson does, by bisection on c over [0, h] until the stress at the trial axis is below `tol`
    (1 psi); the section and the stresses are those at the last trial axis.

    top=True (analyse; Eriksson's analysis at a hogging point): the mirror image - cracked where the
    top is in tension, the concrete below the axis in compression, the steel displacing it there, c
    (Eriksson's CompositeCracked Height there) the axis's height above the bottom plus the topping
    depth of a topped member, the axis within the precast (README item 17)."""

    def __init__(self, regions, ybot, ytop):
        self.regions, self.ybot, self.ytop = regions, ybot, ytop
        self.face = None      # the tension face of the last analyse: "bottom", "top" or None

    def _concrete(self, yna, below=False):
        """Weighted A, Q, I (about y = 0) of the concrete above yna (below it with below=True)."""
        from .section import polygon_terms
        from .shapes import _clip
        A = Q = I = 0.0
        for solids, voids, w in self.regions:
            for polys, sgn in ((solids, w), (voids, -w)):
                for p in polys:
                    if below:
                        c = _clip(p, yna, keep_above=False) if yna < max(q[1] for q in p) else p
                    else:
                        c = _clip(p, yna, keep_above=True) if yna > min(q[1] for q in p) else p
                    if len(c) >= 3:
                        a, q, i = polygon_terms(c)
                        A, Q, I = A + sgn * a, Q + sgn * q, I + sgn * i
        return A, Q, I

    def state(self, yna, steel, N, M, below=False):
        """(A, cy, I, sigma(y)) of the cracked transformed section with its neutral axis at yna (the
        concrete above it in compression; below it with below=True)."""
        A, Q, I = self._concrete(yna, below)
        Fs = Ms = 0.0
        for y, a, ns, f0, wd in steel:
            comp = y <= yna if below else y >= yna
            w = a * (ns - (wd if comp else 0.0))
            A, Q, I = A + w, Q + w * y, I + w * y * y
            Fs, Ms = Fs + f0 * a, Ms + f0 * a * y
        cy = Q / A
        Ic = I - A * cy * cy
        Nn = N - Fs                       # net axial force on the transformed section (tension +)
        Mc = M + Ms + Nn * cy             # sagging moment about its centroid
        return A, cy, Ic, (lambda y: Nn / A - Mc * (y - cy) / Ic)

    def analyse(self, steel, N, M, tol=1.0, levels=60, top=False, top_offset=0.0):
        """Returns (cracked, depth c, A, cy, I, sigma(y)); not cracked when the tension face is in
        compression in the uncracked transformed section (props of that section, c above the height).
        The tension face is the bottom; with top=True (a hogging point) the top: the mirror image,
        the axis then by bisection on c over [top_offset, h] at the height c - top_offset above the
        bottom (Eriksson's Height c; top_offset = the topping depth T of a topped member: the axis anywhere
        in the precast, never in the topping), uncracked where an axis at the precast's top still has no
        tension there (README item 17).
        self.face: the cracked face ("bottom" / "top"), None when uncracked."""
        h = self.ytop - self.ybot
        A, cy, I, sig = self.state(self.ybot - 1e-6, steel, N, M)
        self.face = None
        if top:
            if sig(self.ytop) <= 0:
                return False, h + 1e-6, A, cy, I, sig
            # the axis stays in the precast (c over [T, h]: yna from its bottom to its top); with no tension at
            # an axis at the precast's top (the hogging tension in the topping alone) Eriksson's bisection runs
            # to that end and the point is uncracked
            yh = self.ytop - top_offset
            if top_offset > 0 and self.state(yh, steel, N, M, below=True)[3](yh) <= 0:
                return False, h + 1e-6, A, cy, I, sig
            self.face = "top"
            lo, hi = top_offset, h
            for _ in range(levels):
                c = 0.5 * (lo + hi)
                yna = self.ybot + c - top_offset
                A, cy, I, sig = self.state(yna, steel, N, M, below=True)
                if I <= 1e-9 * h ** 4:
                    lo = c    # a trial axis at the bottom, below the steel (no section yet): higher
                    continue
                f = sig(yna)
                if abs(f) < tol:
                    break
                if f > 0:
                    hi = c    # tension at the trial axis: the axis is lower
                else:
                    lo = c
            return True, c, A, cy, I, sig
        if sig(self.ybot) <= 0:
            return False, h + 1e-6, A, cy, I, sig
        self.face = "bottom"
        lo, hi = 0.0, h
        for _ in range(levels):
            c = 0.5 * (lo + hi)
            yna = self.ytop - c
            A, cy, I, sig = self.state(yna, steel, N, M)
            f = sig(yna)
            if abs(f) < tol:
                break
            if f > 0:
                hi = c        # tension at the trial axis: the axis is higher
            else:
                lo = c
        return True, c, A, cy, I, sig
