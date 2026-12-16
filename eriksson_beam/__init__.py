"""Script Eriksson Beam v5 from Python (32-bit Python + pythonnet; see README.md).

    from eriksson_beam import Beam, run_batch
"""
from .beam import Beam
from .batch import read_spans, run_batch
from .results import Results
from .runtime import LicenceError, verify_licence
from . import codec

__all__ = ["Beam", "Results", "run_batch", "read_spans", "verify_licence", "LicenceError", "codec"]
