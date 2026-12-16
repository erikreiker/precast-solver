"""Open .ebf files in Eriksson Beam's engine and save them again (upgrades older file layouts,
e.g. the built-in templates, to the current format). Overwrites the files in place.

    .venv32\\Scripts\\python.exe verification\\resave.py file.ebf [...]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def main():
    from eriksson_beam import Beam
    for f in sys.argv[1:]:
        b = Beam.open(f)
        b.save(f)
        print("saved", f)


if __name__ == "__main__":
    main()
