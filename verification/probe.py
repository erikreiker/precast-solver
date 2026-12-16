"""Inspect Eriksson Beam's object model (32-bit venv). Developer tool.

    .venv32\\Scripts\\python.exe verification\\probe.py props  "<case.ebf>" StructuralModel.Dap
    .venv32\\Scripts\\python.exe verification\\probe.py types  Dap Ledge
    .venv32\\Scripts\\python.exe verification\\probe.py dump   "<case.ebf>" StructuralModel.Ledge [depth]
    .venv32\\Scripts\\python.exe verification\\probe.py results "<case.ebf>" [path under Results]
"""
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ROOT)


def walk(obj, path):
    for part in [p for p in path.split(".") if p]:
        if "[" in part:
            name, idx = part[:-1].split("[")
            obj = getattr(obj, name) if name else obj
            obj = list(obj)[int(idx)]
        else:
            obj = getattr(obj, part)
    return obj


def props(obj):
    import clr  # noqa: F401
    t = obj.GetType()
    out = []
    for p in t.GetProperties():
        try:
            v = p.GetValue(obj)
        except Exception as e:  # noqa: BLE001
            v = f"<{type(e).__name__}>"
        s = str(v)
        if len(s) > 80:
            s = s[:77] + "..."
        out.append((p.Name, p.PropertyType.Name, p.CanWrite, s))
    for f in t.GetFields():
        try:
            v = f.GetValue(obj)
        except Exception as e:  # noqa: BLE001
            v = f"<{type(e).__name__}>"
        s = str(v)
        if len(s) > 80:
            s = s[:77] + "..."
        out.append((f.Name, f.FieldType.Name, True, s))
    return t.FullName, out


def show(obj, depth=1, indent=""):
    import System
    name, ps = props(obj)
    print(f"{indent}<{name}>")
    for n, ty, w, s in ps:
        print(f"{indent}  {n}: {ty}{'' if w else ' (ro)'} = {s}")
        if depth > 1:
            try:
                m = obj.GetType().GetProperty(n) or obj.GetType().GetField(n)
                v = m.GetValue(obj)
            except Exception:  # noqa: BLE001
                continue
            if v is None or isinstance(v, (str, int, float, bool)):
                continue
            t = v.GetType()
            if t.IsPrimitive or t.IsEnum or t == System.String:
                continue
            if isinstance(v, System.Collections.IEnumerable):
                items = list(v)[:2]
                for i, it in enumerate(items):
                    if it is not None and not isinstance(it, (str, int, float, bool)):
                        print(f"{indent}    [{i}]")
                        show(it, depth - 1, indent + "      ")
                continue
            show(v, depth - 1, indent + "    ")


def types(words):
    import System
    asm = [a for a in System.AppDomain.CurrentDomain.GetAssemblies() if a.GetName().Name == "ErikssonDataStructure"][0]
    try:
        ts = asm.GetTypes()
    except System.Reflection.ReflectionTypeLoadException as e:
        ts = [t for t in e.Types if t is not None]
    for t in sorted(ts, key=lambda t: t.FullName or ""):
        fn = t.FullName or ""
        if any(w.lower() in fn.lower() for w in words) and "<" not in fn:
            kind = "enum" if t.IsEnum else ("class" if t.IsClass else "type")
            extra = ""
            if t.IsEnum:
                extra = " {" + ", ".join(System.Enum.GetNames(t)) + "}"
            print(kind, fn + extra)


def main():
    from eriksson_beam import runtime
    cmd = sys.argv[1]
    if cmd == "types":
        runtime.verify_licence()
        types(sys.argv[2:])
        return
    from eriksson_beam import Beam
    b = Beam.open(sys.argv[2])
    p = b.project
    if cmd == "results":
        import System.ComponentModel
        from Eriksson.Core.Project import Stages
        p.InitializeAnalysisWorker(None)
        p.AnalysisWorker_DoWork(p, System.ComponentModel.DoWorkEventArgs(Stages.Inplace))
        obj = walk(p.Results, sys.argv[3] if len(sys.argv) > 3 else "")
        show(obj, int(sys.argv[4]) if len(sys.argv) > 4 else 1)
        return
    obj = walk(p, sys.argv[3] if len(sys.argv) > 3 else "")
    show(obj, int(sys.argv[4]) if len(sys.argv) > 4 else (1 if cmd == "props" else 2))


if __name__ == "__main__":
    main()
