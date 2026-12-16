"""Cross-section geometry and properties (polygons + point areas, weighted by modular ratio)."""
import math
from dataclasses import dataclass


@dataclass
class Props:
    A: float
    yb: float      # centroid from bottom
    I: float       # about horizontal centroidal axis
    H: float       # overall height
    Sb: float
    St: float

    @property
    def yt(self):
        return self.H - self.yb


def polygon_terms(pts):
    """Area, first moment about y=0 and second moment about y=0 of a simple polygon (any winding)."""
    A = Qx = Ixx = 0.0
    n = len(pts)
    for i in range(n):
        x0, y0 = pts[i]
        x1, y1 = pts[(i + 1) % n]
        c = x0 * y1 - x1 * y0
        A += c
        Qx += (y0 + y1) * c
        Ixx += (y0 * y0 + y0 * y1 + y1 * y1) * c
    A /= 2.0
    Qx /= 6.0
    Ixx /= 12.0
    if A < 0:
        A, Qx, Ixx = -A, -Qx, -Ixx
    return A, Qx, Ixx


def perimeter(pts):
    return sum(math.dist(pts[i], pts[(i + 1) % len(pts)]) for i in range(len(pts)))


def _toward(p, q, d):
    L = math.dist(p, q)
    return (p[0] + (q[0] - p[0]) * d / L, p[1] + (q[1] - p[1]) * d / L)


def double_tee_outline(shape):
    """Clockwise outline of the bare double tee, y = 0 at the stem bottoms."""
    W, tf, hs = shape.flange_width, shape.flange_thickness, shape.stem_height
    H = hs + tf
    cj, cb = shape.chamfer_stem_flange, shape.chamfer_stem_bottom
    pts = [(0.0, H), (W, H), (W, hs)]
    for xc in reversed(shape.stem_centres()):
        rt = (xc + shape.stem_top_width / 2, hs)
        rb = (xc + shape.stem_bottom_width / 2, 0.0)
        lb = (xc - shape.stem_bottom_width / 2, 0.0)
        lt = (xc - shape.stem_top_width / 2, hs)
        if cj > 0:
            pts += [(rt[0] + cj, hs), _toward(rt, rb, cj)]
        else:
            pts.append(rt)
        if cb > 0:
            pts += [_toward(rb, rt, cb), (rb[0] - cb, 0.0), (lb[0] + cb, 0.0), _toward(lb, lt, cb)]
        else:
            pts += [rb, lb]
        if cj > 0:
            pts += [_toward(lt, lb, cj), (lt[0] - cj, hs)]
        else:
            pts.append(lt)
    pts.append((0.0, hs))
    return pts


class Section:
    """Weighted collection of polygons and point areas. Weight = E / E_ref (transformed section)."""

    def __init__(self):
        self.polys = []    # (pts, weight)
        self.points = []   # (y, area, weight, x)  weight already (n - 1) for embedded steel

    def add_polygon(self, pts, weight=1.0):
        self.polys.append((pts, weight))

    def add_point(self, y, area, weight, x=0.0):
        self.points.append((y, area, weight, x))

    def props(self):
        A = Q = I0 = 0.0
        ymax, ymin = -1e30, 1e30
        for pts, w in self.polys:
            a, q, i = polygon_terms(pts)
            A += w * a
            Q += w * q
            I0 += w * i
            ymax = max(ymax, max(p[1] for p in pts))
            ymin = min(ymin, min(p[1] for p in pts))
        for y, a, w, _x in self.points:
            A += w * a
            Q += w * a * y
            I0 += w * a * y * y
        yb = Q / A
        I = I0 - A * yb * yb
        H = ymax - ymin
        return Props(A, yb - ymin, I, H, I / (yb - ymin), I / (ymax - yb))

    def props_unsymmetric(self):
        """Properties for vertical-plane loading of a section free to bend about an inclined axis
        (no lateral restraint): curvature uses I_eff = Izz - Izy^2 / Iyy and the extreme-fibre
        section moduli are taken over every vertex (stress varies across the width)."""
        A = Sx = Sy = Ixx = Iyy = Ixy = 0.0
        verts = []
        for pts, w in self.polys:
            n = len(pts)
            a = sx = sy = ixx = iyy = ixy = 0.0
            for i in range(n):
                x0, y0 = pts[i]
                x1, y1 = pts[(i + 1) % n]
                c = x0 * y1 - x1 * y0
                a += c
                sx += (x0 + x1) * c
                sy += (y0 + y1) * c
                ixx += (y0 * y0 + y0 * y1 + y1 * y1) * c
                iyy += (x0 * x0 + x0 * x1 + x1 * x1) * c
                ixy += (x0 * y1 + 2 * x0 * y0 + 2 * x1 * y1 + x1 * y0) * c
            sg = w * (1 if a > 0 else -1)
            A += sg * a / 2
            Sx += sg * sx / 6
            Sy += sg * sy / 6
            Ixx += sg * ixx / 12
            Iyy += sg * iyy / 12
            Ixy += sg * ixy / 24
            if w > 0:
                verts += list(pts)
        for y, a, w, x in self.points:
            A += w * a
            Sx += w * a * x
            Sy += w * a * y
            Ixx += w * a * y * y
            Iyy += w * a * x * x
            Ixy += w * a * x * y
        xc, yc = Sx / A, Sy / A
        Izz = Ixx - A * yc * yc
        Iy = Iyy - A * xc * xc
        Izy = Ixy - A * xc * yc
        D = Izz * Iy - Izy * Izy
        I_eff = D / Iy
        # stress per unit sagging moment at a vertex: -k, k = (Iy (y - yc) - Izy (x - xc)) / D
        ks = [(Iy * (y - yc) - Izy * (x - xc)) / D for x, y in verts]
        ymin = min(p[1] for p in verts)
        ymax = max(p[1] for p in verts)
        out = Props(A, yc - ymin, I_eff, ymax - ymin, 1.0 / -min(ks), 1.0 / max(ks))
        out.u = Unsym(A, xc, yc, Izz, Iy, Izy, D, verts)
        return out


@dataclass
class Unsym:
    """Biaxial properties for exact stresses in an unsymmetric section (y measured from the bottom)."""
    A: float
    xc: float
    yc: float
    Izz: float
    Iyy: float
    Izy: float
    D: float
    verts: list

    def sigma(self, P, xs, ys, M, pts=None, kp=1.0):
        """Stresses (psi, tension +) at pts (default: every vertex) from a compressive prestress
        kp*P acting at (xs, ys) and a sagging moment M about the horizontal axis."""
        Mx = -M + kp * P * (self.yc - ys)      # Mx = sum(sigma (y - yc) dA)
        My = -kp * P * (xs - self.xc)          # My = sum(sigma (x - xc) dA)
        kx = (Mx * self.Iyy - My * self.Izy) / self.D
        ky = (My * self.Izz - Mx * self.Izy) / self.D
        return [-kp * P / self.A + kx * (y - self.yc) + ky * (x - self.xc) for x, y in (pts or self.verts)]

    def curvature(self, P, xs, ys, M, E):
        """Vertical-plane curvature (sagging +) times 1: from the same Mx, My."""
        Mx = -M + P * (self.yc - ys)
        My = -P * (xs - self.xc)
        return -(Mx * self.Iyy - My * self.Izy) / (E * self.D)


def bare_section(shape):
    s = Section()
    s.add_polygon(double_tee_outline(shape))
    return s


def topping_polygon(shape, topping):
    H = shape.height
    x0 = shape.flange_width / 2 - topping.width / 2
    return [(x0, H), (x0, H + topping.thickness), (x0 + topping.width, H + topping.thickness), (x0 + topping.width, H)]


def web_area_above(shape, depth_from_top):
    """bw*d used by Eriksson for shear: stem area (stems carried up through the flange at their
    top width) between the top of the precast and `depth_from_top` below it."""
    hs, tf = shape.stem_height, shape.flange_thickness
    H = hs + tf
    y_lo = max(0.0, H - depth_from_top)
    n = shape.stem_count
    area = 0.0
    if y_lo < hs:
        w = lambda y: shape.stem_bottom_width + (shape.stem_top_width - shape.stem_bottom_width) * y / hs
        area += n * (w(y_lo) + w(hs)) / 2 * (hs - y_lo)
        area += n * shape.stem_top_width * tf
    else:
        area += n * shape.stem_top_width * (H - y_lo)
    return area


def stem_width_at(shape, y):
    hs = shape.stem_height
    if y >= hs:
        return shape.stem_count * shape.stem_top_width
    return shape.stem_count * (shape.stem_bottom_width + (shape.stem_top_width - shape.stem_bottom_width) * y / hs)
