"""Save Eriksson Beam's built-in starting projects (one per section type) from ErikssonBeam.exe.

    .venv32\\Scripts\\python.exe verification\\extract_templates.py   -> verification\\templates\\*.ebf
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)
from eriksson_beam import runtime  # noqa: E402


def main():
    runtime.load()
    import System
    out = os.path.join(ROOT, "verification", "templates")
    os.makedirs(out, exist_ok=True)
    asm = System.Reflection.Assembly.LoadFrom(runtime.BEAM_EXE)
    for name in asm.GetManifestResourceNames():
        if not name.endswith(".ebf"):
            continue
        stream = asm.GetManifestResourceStream(name)
        buf = System.IO.MemoryStream()
        stream.CopyTo(buf)
        data = bytes(buf.ToArray())
        dst = os.path.join(out, name.replace("ErikssonBeam.Resources.", ""))
        with open(dst, "wb") as f:
            f.write(data)
        print("wrote", dst, len(data), "bytes")


if __name__ == "__main__":
    main()
