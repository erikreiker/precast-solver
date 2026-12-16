"""Load helpers shared by the products: uniform area loads (psf) and eccentric ledge loads."""
from .base import UNIFORM_KEYS, get_path

CASE_TO_KEY = {c: k for k, c in UNIFORM_KEYS.items()}


def load_width_ft(model):
    """Width (ft) that *_psf loads are multiplied by: the topping width when topped, else the section width
    (json_input.from_dict uses the same rule)."""
    t = model.get("topping") or {}
    if (t.get("thickness_in") or 0) > 0 and t.get("width_in"):
        return t["width_in"] / 12.0
    sec = model.get("section", {})
    kind = (sec.get("type") or "double tee").lower()
    if kind in ("double tee", "single tee", "tee"):
        return (sec.get("flange_width_in") or 143.5) / 12.0
    if kind == "hollow core":
        return (sec.get("width") or 48.0) / 12.0
    return None


def lines_to_psf(model):
    """Move full-length, uniform, concentric line loads of the cases that have a *_psf key into the
    uniform area-load fields (exact inverse of json_input's psf -> plf). Other line loads stay."""
    loads = model.get("loads")
    width = load_width_ft(model)
    if not loads or not width:
        return model
    L = model.get("length_ft")
    keep = []
    for ln in loads.get("lines", []) or []:
        full = (abs(ln.get("start_ft") or 0.0) < 1e-9 and abs((ln.get("end_ft") if ln.get("end_ft") is not None else L)
                                                             - L) < 1e-9)
        flat = not (ln.get("ecc_in") or 0) and ln.get("ecc_end_in") in (None, 0, 0.0) and not any(
            k.endswith("_plf_end") for k in ln)
        if not (full and flat):
            keep.append(ln)
            continue
        rest = {}
        for k, v in ln.items():
            if k.endswith("_plf") and k[:-4] in CASE_TO_KEY:
                key = CASE_TO_KEY[k[:-4]] + "_psf"
                loads[key] = (loads.get(key) or 0.0) + v / width
            elif k not in ("start_ft", "end_ft", "ecc_in", "ecc_end_in"):
                rest[k] = v
        if any(k.endswith("_plf") and v for k, v in rest.items()):
            keep.append({"start_ft": ln.get("start_ft", 0.0), "end_ft": ln.get("end_ft", L), "ecc_in": 0.0, **rest})
    loads["lines"] = keep
    # move existing *_plf uniform keys too
    for k, case in UNIFORM_KEYS.items():
        v = loads.pop(k + "_plf", None)
        if v:
            loads[k + "_psf"] = (loads.get(k + "_psf") or 0.0) + v / width
    for k in list(loads):
        if k.endswith("_psf") and loads[k] is not None:
            loads[k] = round(loads[k], 9)
    return model


def ledge_lines(model):
    """Line loads with an eccentricity (ledge loads), for the elevation drawing / summaries."""
    return [ln for ln in get_path(model, "loads.lines", []) or [] if ln.get("ecc_in")]
