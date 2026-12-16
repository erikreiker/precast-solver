"""Products: each kind of precast member as its own sub-application (as Eriksson Beam's "new project ->
section type"): starting design, single-column input form, applicable design checks, result highlights
and input sanity checks.

    from dt_solver import products
    products.list_products()                 # [{"key", "title", "short", "kinds", "primary", "icon"}, ...]
    p = products.get("double_tee")           # Product
    m = p.new(span_ft=60, depth_in=32)       # JSON model (dict) -> json_input.from_dict / save as .json
    products.for_model(m).key                # product of a JSON model (from section.type)
    products.for_member(member).key          # product of a model.DoubleTee (from shape.kind)

Command line: python -m dt_solver products | python -m dt_solver new double_tee -o design.json
"""
from . import double_tee, hollow_core, inverted_tee, l_beam, polygon, spandrel, stadium_riser

PRODUCTS = [double_tee.PRODUCT, inverted_tee.PRODUCT, l_beam.PRODUCT, spandrel.PRODUCT, hollow_core.PRODUCT,
            stadium_riser.PRODUCT, polygon.PRODUCT]
_BY_KEY = {p.key: p for p in PRODUCTS}
_ALIASES = {"dt": "double_tee", "double tee": "double_tee", "tee": "double_tee", "single tee": "double_tee",
            "it": "inverted_tee", "inverted tee": "inverted_tee", "t-girder": "inverted_tee", "t_girder": "inverted_tee",
            "tgirder": "inverted_tee", "l beam": "l_beam", "l-girder": "l_beam", "l_girder": "l_beam", "lb": "l_beam",
            "lgirder": "l_beam", "hc": "hollow_core", "hollow core": "hollow_core", "riser": "stadium_riser",
            "stadium riser": "stadium_riser", "custom": "polygon"}


def get(key):
    k = str(key).strip()
    p = _BY_KEY.get(k) or _BY_KEY.get(_ALIASES.get(k.lower(), k.lower()))
    if p is None:
        raise KeyError(f"unknown product {key!r}; one of: {', '.join(_BY_KEY)}")
    return p


def for_kind(kind):
    k = (kind or "double tee").lower()
    for p in PRODUCTS:
        if k in [x.lower() for x in p.kinds]:
            return p
    if k == "tee":
        return double_tee.PRODUCT
    raise KeyError(f"no product for section kind {kind!r}")


def for_member(member):
    """Product of a model.DoubleTee (any shape)."""
    return for_kind(member.shape.kind)


def for_model(model):
    """Product of a JSON model (dict), from section.type."""
    return for_kind((model.get("section") or {}).get("type", "double tee"))


def list_products():
    return [p.describe() for p in PRODUCTS]


def new(key, **kw):
    return get(key).new(**kw)
