"""Pure-Python API for reading and editing Eriksson Beam .ebf files (no Eriksson needed).

    from ebf_api import BeamFile, EbfDocument
    b = BeamFile.open("DT 50ft 750.ebf")      # high-level, validated, engineering units
    b.set_span_ft(60)
    b.save("DT 60ft.ebf")

    d = EbfDocument.open("DT 50ft 750.ebf")   # low-level, any field by path
    d.set("StructuralModel.DistributedLoads[0].StartLoad.Live", 500)

See ebf_api/README.md, or `python -m ebf_api schema` for every operation.
"""
from .document import EbfDocument, EbfError, RawFloat, net_double, parse_path, format_path  # noqa: F401
from .beam import BeamFile, OPS, schema  # noqa: F401
