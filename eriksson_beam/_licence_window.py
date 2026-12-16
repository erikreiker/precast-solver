"""Helper process: closes Eriksson's "License" window in one given process after a delay.

Run by runtime.verify_licence while Eriksson's licence check is in progress. The check
blocks the parent's main thread inside a modal dialog, so this has to be a separate process.
It sends WM_CLOSE (the same as clicking the window's X / Close) and nothing else; what the
licence check then returns is still decided by Eriksson's code.

usage: python _licence_window.py <pid> <delay_seconds> <title> [<title> ...]
Prints one line per window it closed.
"""
import ctypes
import ctypes.wintypes as wt
import sys
import time

WM_CLOSE = 0x0010
SYNCHRONIZE = 0x00100000
user32 = ctypes.windll.user32
kernel32 = ctypes.windll.kernel32
EnumWindowsProc = ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)


def windows_of(pid, titles):
    found = []

    def visit(hwnd, _):
        owner = wt.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(owner))
        if owner.value == pid and user32.IsWindowVisible(hwnd):
            buf = ctypes.create_unicode_buffer(256)
            user32.GetWindowTextW(hwnd, buf, 256)
            if buf.value in titles:
                found.append((hwnd, buf.value))
        return True

    user32.EnumWindows(EnumWindowsProc(visit), 0)
    return found


def main():
    pid, delay, titles = int(sys.argv[1]), float(sys.argv[2]), set(sys.argv[3:])
    parent = kernel32.OpenProcess(SYNCHRONIZE, False, pid)
    first_seen = {}
    while kernel32.WaitForSingleObject(parent, 50) != 0:  # until the parent exits (or we're killed)
        now = time.monotonic()
        for hwnd, title in windows_of(pid, titles):
            first_seen.setdefault(hwnd, now)
            if now - first_seen[hwnd] >= delay:
                user32.PostMessageW(hwnd, WM_CLOSE, 0, 0)
                print(f"closed '{title}' window after {now - first_seen[hwnd]:.2f} s", flush=True)
                first_seen[hwnd] = float("inf")  # once per window


if __name__ == "__main__":
    main()
