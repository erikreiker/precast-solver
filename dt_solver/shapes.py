"""Precast section shapes -> generic polygon geometry.

Every shape produces a `Geometry`: solid polygons and voids (y = 0 at the bottom of the precast),
the sub-polygons used for shear (the "web": stems, legs, the slab between cores...), and the
reference used to place a composite topping. The same geometry drives section properties,
the flexural compression block, the cracked fibre analysis and the shear bw*d.

Shapes mirror Eriksson Beam's section types: double tee / single tee, inverted tee and L beam
(ledger), spandrel, hollow core slab, stadium riser, plus a free polygon.
"""
import math
from dataclasses import dataclass, field
from typing import List, Optional, Tuple

from . import section as sec

Pt = Tuple[float, float]


# ---------------------------------------------------------------- polygon clipping helpers

def _clip(pts, y, keep_above):
    """Sutherland-Hodgman clip of a polygon against the horizontal line y."""
    out = []
    n = len(pts)
    for i in range(n):
        p, q = pts[i], pts[(i + 1) % n]
        pin = p[1] >= y if keep_above else p[1] <= y
        qin = q[1] >= y if keep_above else q[1] <= y
        if pin:
            out.append(p)
        if pin != qin and q[1] != p[1]:
            t = (y - p[1]) / (q[1] - p[1])
            out.append((p[0] + t * (q[0] - p[0]), y))
    return out


def halfplane(pts, nx, ny, s0):
    """Area, centroid x, centroid y of the part of a polygon where nx*x + ny*y >= s0."""
    out = []
    n = len(pts)
    f = [nx * p[0] + ny * p[1] - s0 for p in pts]
    for i in range(n):
        p, q = pts[i], pts[(i + 1) % n]
        fp, fq = f[i], f[(i + 1) % n]
        if fp >= 0:
            out.append(p)
        if (fp >= 0) != (fq >= 0):
            t = fp / (fp - fq)
            out.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
    if len(out) < 3:
        return 0.0, 0.0, 0.0
    A = Sx = Sy = 0.0
    for i in range(len(out)):
        x0, y0 = out[i]
        x1, y1 = out[(i + 1) % len(out)]
        c = x0 * y1 - x1 * y0
        A += c
        Sx += (x0 + x1) * c
        Sy += (y0 + y1) * c
    if abs(A) < 1e-12:
        return 0.0, 0.0, 0.0
    return abs(A) / 2, Sx / (3 * A), Sy / (3 * A)


def band(pts, y0, y1):
    """Area and first moment (about y = 0) of the part of a polygon between y0 and y1."""
    c = _clip(_clip(pts, y0, True), y1, False)
    if len(c) < 3:
        return 0.0, 0.0
    a, q, _ = sec.polygon_terms(c)
    return a, q


def _inside(pts, x, y):
    """Point in polygon (even-odd rule)."""
    ins = False
    n = len(pts)
    for i in range(n):
        (x1, y1), (x2, y2) = pts[i], pts[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x1 + (y - y1) * (x2 - x1) / (y2 - y1) > x:
            ins = not ins
    return ins


def in_concrete(solids, voids, x, y):
    """True if (x, y) lies inside a solid polygon and outside every void."""
    return any(_inside(p, x, y) for p in solids) and not any(_inside(p, x, y) for p in voids)


def surface_distance(solids, voids, x, y):
    """Shortest distance from (x, y) to a concrete surface: the edges of the solids and voids, leaving
    out the parts of edges with concrete on both sides (where two solid polygons meet). An edge is split
    at every other polygon's vertex lying on it, so a part of it can be a surface and a part not: the bottom
    of a composite topping's slab is a surface where it overhangs the haunch, not where the haunch is below
    it (Eriksson: holdout "HO IT overhang topping bars ledge fc3000", README 30)."""
    polys = list(solids) + list(voids)
    verts = [q for pts in polys for q in pts]
    best = math.inf
    for pts in polys:
        n = len(pts)
        for i in range(n):
            (x1, y1), (x2, y2) = pts[i], pts[(i + 1) % n]
            dx, dy = x2 - x1, y2 - y1
            L = math.hypot(dx, dy)
            if L < 1e-12:
                continue
            ts = {0.0, 1.0}
            for qx, qy in verts:
                t = ((qx - x1) * dx + (qy - y1) * dy) / (L * L)
                if 1e-9 < t < 1 - 1e-9 and abs((qx - x1) * dy - (qy - y1) * dx) / L < 1e-9:
                    ts.add(t)
            ts = sorted(ts)
            ex, ey = -dy / L * 1e-4, dx / L * 1e-4
            for ta, tb in zip(ts, ts[1:]):
                tm = (ta + tb) / 2
                mx, my = x1 + tm * dx, y1 + tm * dy
                if in_concrete(solids, voids, mx + ex, my + ey) and in_concrete(solids, voids, mx - ex, my - ey):
                    continue
                t = max(ta, min(tb, ((x - x1) * dx + (y - y1) * dy) / (L * L)))
                best = min(best, math.hypot(x - x1 - t * dx, y - y1 - t * dy))
    return best


def depth_below(solids, voids, x, y):
    """Height of the concrete directly below (x, y), down to the first surface met."""
    ys = []
    for pts in list(solids) + list(voids):
        n = len(pts)
        for i in range(n):
            (x1, y1), (x2, y2) = pts[i], pts[(i + 1) % n]
            if (x1 > x) != (x2 > x):
                yc = y1 + (x - x1) * (y2 - y1) / (x2 - x1)
                if yc < y:
                    ys.append(yc)
    for yc in sorted(ys, reverse=True):
        if not in_concrete(solids, voids, x, yc - 1e-6):
            return y - yc
    return y - min(ys) if ys else 0.0


def ellipse(cx, cy, w, h, n=180):
    return [(cx + w / 2 * math.cos(2 * math.pi * i / n), cy + h / 2 * math.sin(2 * math.pi * i / n)) for i in range(n)]


@dataclass
class Geometry:
    solids: List[List[Pt]]
    voids: List[List[Pt]] = field(default_factory=list)
    shear: List[List[Pt]] = field(default_factory=list)
    top_center_x: Optional[float] = None    # where a centred topping / haunch sits
    haunch_width: Optional[float] = None    # default haunch width (top of the stem)
    perimeter_ref: Optional[List[List[Pt]]] = None  # outlines counted for V/S (default: solids)
    top_edges: Optional[Tuple[float, float]] = None  # x of the left / right edge of the top surface (default: extents)

    @property
    def ymin(self):
        return min(p[1] for poly in self.solids for p in poly)

    @property
    def ymax(self):
        return max(p[1] for poly in self.solids for p in poly)

    @property
    def xmin(self):
        return min(p[0] for poly in self.solids for p in poly)

    @property
    def xmax(self):
        return max(p[0] for poly in self.solids for p in poly)

    @property
    def H(self):
        return self.ymax - self.ymin

    def section(self):
        s = sec.Section()
        for p in self.solids:
            s.add_polygon(p, 1.0)
        for p in self.voids:
            s.add_polygon(p, -1.0)
        return s

    def area(self):
        return sum(sec.polygon_terms(p)[0] for p in self.solids) - sum(sec.polygon_terms(p)[0] for p in self.voids)

    def band(self, y0, y1):
        """Concrete area and first moment between two heights (voids removed)."""
        a = q = 0.0
        for p in self.solids:
            da, dq = band(p, y0, y1)
            a, q = a + da, q + dq
        for p in self.voids:
            da, dq = band(p, y0, y1)
            a, q = a - da, q - dq
        return a, q

    def shear_area_above(self, depth_from_top):
        """bw*d: shear (web) area between the top of the precast and depth_from_top below it."""
        y0 = self.ymax - depth_from_top
        return sum(band(p, y0, self.ymax + 1e-9)[0] for p in self.shear)

    def shear_area_below(self, depth_from_bottom):
        """bw*d of a hogging zone (compression face at the bottom): shear (web) area between the bottom of the
        precast and depth_from_bottom above it."""
        y1 = self.ymin + depth_from_bottom
        return sum(band(p, self.ymin - 1e-9, y1)[0] for p in self.shear)

    def perimeter(self):
        loops = self.perimeter_ref if self.perimeter_ref is not None else self.solids
        return sum(sec.perimeter(p) for p in loops)

    def topping_polys(self, topping):
        """Topping slab (and haunch under it) placed on the top of the precast."""
        if not topping.present:
            return []
        H = self.ymax
        h = topping.haunch_thickness
        cx = self.top_center_x if self.top_center_x is not None else (self.xmin + self.xmax) / 2
        t0, t1 = self.top_edges if self.top_edges is not None else (self.xmin, self.xmax)
        polys = []
        if h > 0:
            hw = topping.haunch_width or self.haunch_width or (self.xmax - self.xmin)
            polys.append([(cx - hw / 2, H), (cx + hw / 2, H), (cx + hw / 2, H + h), (cx - hw / 2, H + h)])
        w = topping.width
        # left / right: flush with that edge of the top of the precast (Eriksson Beam the same: on an
        # inverted tee the slab edge is at the stem face, not at the ledge tip)
        if topping.alignment == "right":
            x1 = t1
            x0 = x1 - w
        elif topping.alignment == "left":
            x0 = t0
            x1 = x0 + w
        else:
            c = cx + (getattr(topping, "offset", 0.0) or 0.0)
            x0, x1 = c - w / 2, c + w / 2
        y0 = H + h
        polys.append([(x0, y0), (x1, y0), (x1, y0 + topping.thickness), (x0, y0 + topping.thickness)])
        return polys


# ---------------------------------------------------------------- shapes

@dataclass
class DoubleTeeShape:
    flange_width: float = 143.5
    flange_thickness: float = 2.0
    stem_height: float = 30.0
    stem_top_width: float = 7.75
    stem_bottom_width: float = 5.75
    stem_spacing: float = 72.0
    stem_count: int = 2
    first_stem: Optional[float] = None
    chamfer_stem_flange: float = 0.0
    chamfer_stem_bottom: float = 0.0
    kind: str = "double tee"

    @property
    def height(self):
        return self.flange_thickness + self.stem_height

    def stem_centres(self):
        if self.first_stem is None:
            x0 = self.flange_width / 2 - self.stem_spacing * (self.stem_count - 1) / 2
        else:
            x0 = self.first_stem
        return [x0 + i * self.stem_spacing for i in range(self.stem_count)]

    def geometry(self):
        outline = sec.double_tee_outline(self)
        hs, H = self.stem_height, self.height
        shear = []
        for xc in self.stem_centres():
            bt, bb = self.stem_top_width / 2, self.stem_bottom_width / 2
            shear.append([(xc - bb, 0.0), (xc + bb, 0.0), (xc + bt, hs), (xc + bt, H), (xc - bt, H), (xc - bt, hs)])
        return Geometry([outline], shear=shear)

    def describe(self):
        return (f"Double tee: flange {self.flange_width:g} x {self.flange_thickness:g} in, {self.stem_count} stems @ "
                f"{self.stem_spacing:g} in, {self.stem_bottom_width:g}-{self.stem_top_width:g} in wide, depth {self.height:g} in")


@dataclass
class LedgerShape:
    """Inverted tee (ledges both sides) or L beam (one ledge): a stem on a wider bottom flange."""
    flange_width: float = 40.0
    flange_left_thickness: float = 11.5
    flange_right_thickness: float = 11.5
    stem_height: float = 28.5        # above the ledges
    stem_width: float = 24.0
    stem_from_right: Optional[float] = None   # None = centred; else stem right face offset from the right edge
    kind: str = "inverted tee"

    @property
    def height(self):
        return max(self.flange_left_thickness, self.flange_right_thickness) + self.stem_height

    def stem_x(self):
        if self.stem_from_right is None:
            x0 = (self.flange_width - self.stem_width) / 2
        else:
            x0 = self.flange_width - self.stem_from_right - self.stem_width
        return x0, x0 + self.stem_width

    def geometry(self):
        W, H = self.flange_width, self.height
        tl, tr = self.flange_left_thickness, self.flange_right_thickness
        s0, s1 = self.stem_x()
        pts = [(0.0, 0.0), (W, 0.0)]
        pts += [(W, tr)] if s1 < W - 1e-9 else []
        pts += [(s1, tr)] if s1 < W - 1e-9 else []
        pts += [(s1, H), (s0, H)]
        pts += [(s0, tl), (0.0, tl)] if s0 > 1e-9 else []
        return Geometry([pts], shear=[[(s0, 0.0), (s1, 0.0), (s1, H), (s0, H)]],
                        top_center_x=(s0 + s1) / 2, haunch_width=self.stem_width, top_edges=(s0, s1))

    def describe(self):
        return (f"{self.kind.title()}: flange {self.flange_width:g} in wide, ledges {self.flange_left_thickness:g}/"
                f"{self.flange_right_thickness:g} in, stem {self.stem_width:g} x {self.stem_height:g} in, depth {self.height:g} in")


@dataclass
class SpandrelShape:
    """L spandrel: a wall (stem) with a ledge flange at the bottom on one side."""
    stem_height: float = 76.0        # above the flange
    stem_thickness: float = 8.0
    flange_width: float = 8.0        # projection beyond the wall
    flange_thickness: float = 14.0
    flange_side: str = "right"
    kind: str = "spandrel"
    cast_flat: bool = True           # cast lying on its outer face: release/stripping checked flat (as Eriksson)

    @property
    def height(self):
        return self.stem_height + self.flange_thickness

    def geometry(self):
        t, b, hf, H = self.stem_thickness, self.flange_width, self.flange_thickness, self.height
        if self.flange_side == "right":
            pts = [(0.0, 0.0), (t + b, 0.0), (t + b, hf), (t, hf), (t, H), (0.0, H)]
            wall = [(0.0, 0.0), (t, 0.0), (t, H), (0.0, H)]
        else:
            pts = [(0.0, 0.0), (t + b, 0.0), (t + b, H), (b, H), (b, hf), (0.0, hf)]
            wall = [(b, 0.0), (t + b, 0.0), (t + b, H), (b, H)]
        cx = (wall[0][0] + wall[1][0]) / 2
        return Geometry([pts], shear=[wall], top_center_x=cx, haunch_width=t, top_edges=(wall[0][0], wall[1][0]))

    def describe(self):
        return (f"Spandrel: wall {self.stem_thickness:g} in x {self.height:g} in, ledge {self.flange_width:g} x "
                f"{self.flange_thickness:g} in ({self.flange_side})")


@dataclass
class HollowCoreShape:
    width: float = 96.0
    thickness: float = 8.0
    core_count: int = 8
    core_width: float = 3.0
    core_height: float = 4.0
    core_bottom: float = 2.0          # from the bottom of the slab to the bottom of the cores
    first_core: float = 12.0          # centre of the first core from the left edge
    last_core: float = 12.0           # centre of the last core from the right edge
    core_shape: str = "ellipse"       # ellipse or rectangle
    kind: str = "hollow core"

    @property
    def height(self):
        return self.thickness

    def core_centres(self):
        if self.core_count == 1:
            return [self.first_core]
        x0, x1 = self.first_core, self.width - self.last_core
        return [x0 + (x1 - x0) * i / (self.core_count - 1) for i in range(self.core_count)]

    def geometry(self):
        W, T = self.width, self.thickness
        cy = self.core_bottom + self.core_height / 2
        voids = []
        for cx in self.core_centres():
            if self.core_shape == "rectangle":
                w, h = self.core_width / 2, self.core_height / 2
                voids.append([(cx - w, cy - h), (cx + w, cy - h), (cx + w, cy + h), (cx - w, cy + h)])
            else:
                voids.append(ellipse(cx, cy, self.core_width, self.core_height))
        # shear: the webs between cores (full depth), as Eriksson's shear section
        shear = []
        edges = [0.0] + [c for cx in self.core_centres() for c in (cx - self.core_width / 2, cx + self.core_width / 2)] + [W]
        for i in range(0, len(edges), 2):
            a, b = edges[i], edges[i + 1]
            if b > a:
                shear.append([(a, 0.0), (b, 0.0), (b, T), (a, T)])
        rect = [(0.0, 0.0), (W, 0.0), (W, T), (0.0, T)]
        return Geometry([rect], voids=voids, shear=shear, perimeter_ref=[rect])

    def describe(self):
        return (f"Hollow core: {self.width:g} x {self.thickness:g} in, {self.core_count} {self.core_shape} cores "
                f"{self.core_width:g} x {self.core_height:g} in")


@dataclass
class RiserShape:
    """Stadium riser: `rises` decks, each carried by a leg; deck tops slope toward the open end."""
    rises: int = 2
    rise_height: float = 16.0
    top_rise_height: float = 11.5
    deck_length: float = 33.0
    deck_thickness: float = 4.0
    deck_slope: float = 1.0           # drop of the deck top over its length
    leg_width: float = 6.0
    leg_slope: float = 1.0            # leg is this much narrower at the bottom
    leg_extension: float = 12.0       # leg extends below the deck it supports
    kind: str = "stadium riser"

    @property
    def height(self):
        g = self.geometry()
        return g.H

    def _levels(self):
        le, td, hr = self.leg_extension, self.deck_thickness, self.rise_height
        yb = [le + i * (hr + td) for i in range(self.rises)]
        # each deck spans from the inner face of the previous leg, so legs repeat every deck length
        xin = [(i + 1) * self.deck_length for i in range(self.rises)]
        return yb, xin

    def geometry(self):
        n, Ld, td, sd = self.rises, self.deck_length, self.deck_thickness, self.deck_slope
        wl, s2, le = self.leg_width, self.leg_slope / 2, self.leg_extension
        yb, xin = self._levels()
        ytop = yb[-1] + td + self.top_rise_height
        pts = [(0.0, yb[0])]
        for i in range(n):
            x0, x1 = xin[i], xin[i] + wl
            pts += [(x0, yb[i]), (x0 + s2, yb[i] - le), (x1 - s2, yb[i] - le)]
            pts.append((x1, yb[i + 1] if i + 1 < n else ytop))
        pts.append((xin[-1], ytop))
        for i in range(n - 1, -1, -1):
            pts.append((xin[i], yb[i] + td))
            x_prev = xin[i - 1] if i > 0 else 0.0
            pts.append((x_prev, yb[i] + td - sd))
            if i > 0:
                pts.append((x_prev, yb[i - 1] + td))
        # drop duplicate consecutive points
        clean = []
        for p in pts:
            if not clean or math.dist(p, clean[-1]) > 1e-9:
                clean.append(p)
        if math.dist(clean[0], clean[-1]) < 1e-9:
            clean.pop()
        shear = []
        for i in range(n):
            x0, x1 = xin[i], xin[i] + wl
            if i + 1 < n:
                top = lambda x, j=i + 1: yb[j] + td - sd + sd * (x - xin[j - 1]) / Ld
                shear.append([(x0, yb[i]), (x0 + s2, yb[i] - le), (x1 - s2, yb[i] - le), (x1, yb[i + 1]),
                              (x1, top(x1)), (x0, top(x0))])
            else:
                shear.append([(x0, yb[i]), (x0 + s2, yb[i] - le), (x1 - s2, yb[i] - le), (x1, ytop), (x0, ytop)])
        return Geometry([clean], shear=shear)

    def describe(self):
        return (f"Stadium riser: {self.rises} rises of {self.rise_height:g} in, decks {self.deck_length:g} x "
                f"{self.deck_thickness:g} in, legs {self.leg_width:g} in")


@dataclass
class PolygonShape:
    """Any section: outline points (y up, bottom at y = 0), optional voids and shear (web) polygons."""
    outline: List[Pt] = field(default_factory=list)
    voids: List[List[Pt]] = field(default_factory=list)
    shear: List[List[Pt]] = field(default_factory=list)
    kind: str = "polygon"

    @property
    def height(self):
        return max(p[1] for p in self.outline) - min(p[1] for p in self.outline)

    def geometry(self):
        return Geometry([list(self.outline)], voids=[list(v) for v in self.voids],
                        shear=[list(s) for s in self.shear] or [list(self.outline)])

    def describe(self):
        return f"Polygon section, {len(self.outline)} points, {len(self.voids)} voids, depth {self.height:g} in"
