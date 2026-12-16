"""Loads Eriksson Beam's .NET engine into this (32-bit) Python process and checks the licence.

Mirrors what ErikssonBeam.exe does at startup (App.OnAppStartup_UpdateThemeName):
DRMSoftwareKey with the DRM settings from ErikssonBeam.exe.config, then VerifyLicense().
Nothing is copied out of the install folder; assemblies are resolved from it in place.
"""
import ctypes
import os
import struct
import xml.etree.ElementTree as ET

BEAM_DIR = os.environ.get("ERIKSSON_BEAM_DIR", r"C:\Program Files (x86)\Eriksson Software\Eriksson Beam v5")
BEAM_EXE = os.path.join(BEAM_DIR, "ErikssonBeam.exe")

_state = {"loaded": False, "licence": None}
_keep_alive = []  # .NET delegates must outlive this module's functions


class LicenceError(RuntimeError):
    pass


def load():
    """Start the .NET Framework runtime and reference ErikssonDataStructure.dll. Idempotent."""
    if _state["loaded"]:
        return
    if struct.calcsize("P") != 4:
        raise RuntimeError("Eriksson Beam is 32-bit: run this with 32-bit Python (e.g. .venv32).")
    if not os.path.exists(BEAM_EXE):
        raise RuntimeError(f"Eriksson Beam not found at {BEAM_DIR} (set ERIKSSON_BEAM_DIR).")

    # Licence dialogs are WPF windows; WPF requires a single-threaded apartment.
    ctypes.windll.ole32.CoInitializeEx(None, 0x2)  # COINIT_APARTMENTTHREADED
    ctypes.windll.kernel32.SetDllDirectoryW(BEAM_DIR)  # native ODA / Eyeshot DLLs

    import pythonnet
    pythonnet.load("netfx")
    import clr
    import System

    def resolve(sender, args):
        path = os.path.join(BEAM_DIR, System.Reflection.AssemblyName(args.Name).Name + ".dll")
        return System.Reflection.Assembly.LoadFrom(path) if os.path.exists(path) else None

    handler = System.ResolveEventHandler(resolve)
    _keep_alive.append(handler)
    System.AppDomain.CurrentDomain.AssemblyResolve += handler

    clr.AddReference("PresentationFramework")
    clr.AddReference("WindowsBase")
    clr.AddReference(os.path.join(BEAM_DIR, "ErikssonDataStructure.dll"))

    import System.Windows
    if System.Windows.Application.Current is None:
        app = System.Windows.Application()
        app.ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown
        _keep_alive.append(app)
    _state["loaded"] = True


def _drm_settings():
    root = ET.parse(BEAM_EXE + ".config").getroot()

    def setting(name):
        node = root.find(f".//setting[@name='{name}']/value")
        if node is None:
            raise LicenceError(f"{name} missing from ErikssonBeam.exe.config")
        return node.text or ""

    return setting


def _start_licence_window_closer(delay):
    import subprocess
    import sys

    script = os.path.join(os.path.dirname(__file__), "_licence_window.py")
    return subprocess.Popen(
        [sys.executable, "-I", script, str(os.getpid()), str(delay), *LICENCE_WINDOW_TITLES],
        stdout=subprocess.PIPE, text=True, creationflags=0x08000000)  # CREATE_NO_WINDOW


# Eriksson's licence-management window (SoftwareKey licensingGui), as seen in a blocked run.
LICENCE_WINDOW_TITLES = ("License",)


def verify_licence(auto_close_after=None):
    """Run Eriksson's own licence check once per process. Raises LicenceError if it fails.

    If Eriksson's "License" window comes up during the check it is closed (as if you clicked
    its X) after `auto_close_after` seconds: default 0.5, or env ERIKSSON_LICENCE_AUTOCLOSE;
    0 or "off" leaves it for you to answer. The licence result is still Eriksson's: if the
    check fails after the window closes (e.g. the demo has expired), this raises.

    Returns a short status string, e.g. "valid (Company, licence 123)" or "... DEMO MODE".
    """
    if _state["licence"] is not None:
        return _state["licence"]
    if auto_close_after is None:
        env = os.environ.get("ERIKSSON_LICENCE_AUTOCLOSE", "0.5").strip().lower()
        auto_close_after = 0.0 if env in ("", "0", "off", "no", "false") else float(env)
    load()
    closer = _start_licence_window_closer(auto_close_after) if auto_close_after > 0 else None
    try:
        status = _verify_licence()
    finally:
        closed = []
        if closer:
            closer.kill()
            closed = [line.strip() for line in closer.communicate()[0].splitlines() if line.strip()]
    if closed:
        status += "; Eriksson licence window auto-" + ", ".join(closed)
    _state["licence"] = status
    return status


def _verify_licence():
    import System
    from Eriksson.Licensing.SoftwareKey import DRMSoftwareKey

    setting = _drm_settings()
    app_data = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData)
    documents = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal)
    individual_dir = os.path.join(app_data, r"Eriksson Software\Eriksson Beam")
    os.makedirs(individual_dir, exist_ok=True)
    licence_info_dir = os.path.join(documents, r"Eriksson Software\Eriksson Beam")

    drm = DRMSoftwareKey(
        licence_info_dir, individual_dir, "Eriksson Beam",
        int(setting("DRMProductID")), setting("DRMManualActionIV"), setting("DRMManualActionKey"),
        int(setting("DRMRegKey2Seed")), int(setting("DRMTriggerCodeSeed")),
        System.Reflection.Assembly.LoadFrom(BEAM_EXE))
    if not drm.VerifyLicense():
        raise LicenceError("Eriksson Beam licence check failed")
    return f"valid ({drm.CompanyName}, licence {drm.LicenseID}{', DEMO MODE' if drm.DemoMode else ''})"
