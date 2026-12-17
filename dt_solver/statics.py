"""Shear and moment for a member on two supports (with overhangs), loads in lb/in and lb."""


class Loading:
    """Distributed segments (x0, x1, w0, w1), point loads (x, P), downward positive, and applied
    moments (x, M0): M0 > 0 drops the sagging moment by M0 across x (Eriksson's point moments)."""

    def __init__(self):
        self.segments = []
        self.points = []
        self.moments = []

    def add_uniform(self, x0, x1, w0, w1=None):
        if x1 > x0 and (w0 or w1):
            self.segments.append((x0, x1, w0, w0 if w1 is None else w1))

    def add_point(self, x, P):
        if P:
            self.points.append((x, P))

    def add_moment(self, x, M0):
        if M0:
            self.moments.append((x, M0))

    def scaled(self, f):
        out = Loading()
        out.segments = [(a, b, w0 * f, w1 * f) for a, b, w0, w1 in self.segments]
        out.points = [(x, P * f) for x, P in self.points]
        out.moments = [(x, M * f) for x, M in self.moments]
        return out

    def __add__(self, other):
        out = Loading()
        out.segments = self.segments + other.segments
        out.points = self.points + other.points
        out.moments = self.moments + other.moments
        return out

    def clip(self, a, b, inside=True):
        """The part of the loading between a and b (inside) or outside it."""
        out = Loading()
        for x0, x1, w0, w1 in self.segments:
            w = lambda t: w0 + (w1 - w0) * (t - x0) / (x1 - x0)
            pieces = [(max(x0, a), min(x1, b))] if inside else [(x0, min(x1, a)), (max(x0, b), x1)]
            for p, q in pieces:
                if q > p:
                    out.segments.append((p, q, w(p), w(q)))
        keep = lambda x: (a <= x <= b) == inside
        out.points = [(x, P) for x, P in self.points if keep(x)]
        out.moments = [(x, M) for x, M in self.moments if keep(x)]
        return out

    def _moments_left(self, x):
        return sum(M for xm, M in self.moments if xm < x)

    # resultant and its moment about x = 0 of the load lying left of x
    def _left(self, x):
        F = Mx = 0.0
        for a, b, w0, w1 in self.segments:
            if x <= a:
                continue
            e = min(x, b)
            slope = (w1 - w0) / (b - a)
            we = w0 + slope * (e - a)
            L = e - a
            f = (w0 + we) / 2 * L
            if f:
                xc = a + L * (w0 + 2 * we) / (3 * (w0 + we)) if (w0 + we) else a + L / 2
                F += f
                Mx += f * xc
        for xp, P in self.points:
            if xp < x:
                F += P
                Mx += P * xp
        return F, Mx

    def total(self, L):
        return self._left(L + 1e-9)


class SimpleBeam:
    def __init__(self, length, xa, xb):
        self.L, self.xa, self.xb = length, xa, xb

    def reactions(self, load):
        F, Mx = load.total(self.L)
        Rb = (Mx - F * self.xa - load._moments_left(self.L + 1e-9)) / (self.xb - self.xa)
        return F - Rb, Rb

    def VM(self, load, x, side=+1):
        """Shear (just right of x when side=+1) and moment at x. Sagging moment positive."""
        Ra, Rb = self.reactions(load)
        xe = x + side * 1e-9
        F, Mx = load._left(xe)
        V = -F
        M = -(F * x - Mx) - load._moments_left(xe)
        if self.xa < xe:
            V += Ra
            M += Ra * (x - self.xa)
        if self.xb < xe:
            V += Rb
            M += Rb * (x - self.xb)
        return V, M

    def torque(self, load, x, side=+1):
        """Internal torque at x (just right of x when side=+1) from distributed / concentrated torques
        (the load's segments and points), the member restrained against twist at both supports with
        uniform GJ: a torque between the supports divides between them in inverse proportion to its
        distance from each, and a torque on an overhang goes to the support next to it in full (no
        lever arm, unlike a force: VM would hand the far support (x - xa)/(xb - xa) of it, in the
        opposite sense). Same as VM's shear when there are no overhang torques."""
        F, _ = load.total(self.L)
        F_left = load._left(self.xa)[0]                     # torque applied before the first support
        inner = load.clip(self.xa, self.xb, inside=True)    # between the supports (inclusive)
        Fi, Mi = inner.total(self.L)
        Rb = (F - F_left - Fi) + (Mi - Fi * self.xa) / (self.xb - self.xa)
        Ra = F - Rb
        xe = x + side * 1e-9
        T = -load._left(xe)[0]
        if self.xa < xe:
            T += Ra
        if self.xb < xe:
            T += Rb
        return T

    def deflection(self, curvature, x, n=400):
        """Deflection at x (upward positive) from a curvature function kappa(x) (1/in, sagging +),
        by integrating twice and enforcing zero deflection at the two supports."""
        L = self.L
        xs = [L * i / n for i in range(n + 1)]
        k = [curvature(t) for t in xs]
        theta = [0.0]
        for i in range(n):
            theta.append(theta[-1] + (k[i] + k[i + 1]) / 2 * (xs[i + 1] - xs[i]))
        y = [0.0]
        for i in range(n):
            y.append(y[-1] + (theta[i] + theta[i + 1]) / 2 * (xs[i + 1] - xs[i]))

        def interp(arr, t):
            j = min(int(t / L * n), n - 1)
            f = (t - xs[j]) / (xs[j + 1] - xs[j])
            return arr[j] + f * (arr[j + 1] - arr[j])

        ya, yb = interp(y, self.xa), interp(y, self.xb)
        # y'' = kappa with y up: sagging (kappa > 0) puts the span below the support chord
        line = lambda t: ya + (yb - ya) * (t - self.xa) / (self.xb - self.xa)
        if isinstance(x, (list, tuple)):   # deflections at several points (overhang tips included)
            return [interp(y, t) - line(t) for t in x]
        return interp(y, x) - line(x)

    def deflection_stations(self, stations, kappa, x):
        """Deflection at x (upward positive) from the curvatures kappa at the given stations (sorted, in),
        Eriksson Beam's way: rotation and then deflection by the trapezoidal rule between consecutive
        stations, zero deflection at the two supports. Between stations the curvature is taken linear
        (rotation exact for it) and the deflection follows the same trapezoidal step."""
        xs, k = stations, kappa
        th, y = [0.0], [0.0]
        for i in range(len(xs) - 1):
            h = xs[i + 1] - xs[i]
            th.append(th[-1] + (k[i] + k[i + 1]) / 2 * h)
            y.append(y[-1] + (th[i] + th[i + 1]) / 2 * h)

        def at(t):
            j = 0
            while j < len(xs) - 2 and t > xs[j + 1]:
                j += 1
            h = xs[j + 1] - xs[j]
            u = t - xs[j]
            if h <= 0:
                return y[j]
            k_u = k[j] + (k[j + 1] - k[j]) * u / h
            th_u = th[j] + (k[j] + k_u) / 2 * u
            return y[j] + (th[j] + th_u) / 2 * u

        ya, yb = at(self.xa), at(self.xb)
        line = lambda t: ya + (yb - ya) * (t - self.xa) / (self.xb - self.xa)
        if isinstance(x, (list, tuple)):
            return [at(t) - line(t) for t in x]
        return at(x) - line(x)
