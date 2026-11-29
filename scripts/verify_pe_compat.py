#!/usr/bin/env python3
"""
Automated PE Binary Compatibility Gate for HavRate Windows Legacy Native Editions.

Directly parses the PE32 header and Import Directory Table (IAT) to verify:
  1. Architecture is 32-bit x86 (IMAGE_FILE_MACHINE_I386).
  2. PE Major/Minor OS & Subsystem versions match or are below the target bare OS:
       - win95:   <= 4.0 (Windows 95 RTM, Aug 1995)
       - win2000: <= 4.0 (Windows NT 4.0 / 2000)
       - winxp:   <= 5.1 (Windows XP RTM, Oct 2001)
  3. ZERO CRT / runtime DLLs imported (strictly forbids msvcrt.dll, ucrtbase.dll,
     vcruntime*, libgcc*, msimg32.dll, mscoree.dll, etc.).
  4. Every single imported symbol is in the verified bare-OS export whitelist
     (and for win95, strictly zero *W wide-char Win32 imports).
"""

import argparse
import struct
import sys
from pathlib import Path

ALLOWED_DLLS = {"kernel32.dll", "user32.dll", "gdi32.dll", "comctl32.dll"}

COMMON_KERNEL32 = {
    "CloseHandle", "ExitProcess", "GetLocalTime", "GetModuleHandleA",
    "GlobalAlloc", "GlobalFree", "GlobalLock", "GlobalUnlock",
}
ANSI_KERNEL32 = {
    "CreateDirectoryA", "CreateFileA", "GetEnvironmentVariableA",
    "GetModuleFileNameA", "GetPrivateProfileIntA", "GetPrivateProfileStringA",
    "WritePrivateProfileStringA",
}
WIDE_KERNEL32 = {
    "CreateDirectoryW", "CreateFileW", "GetEnvironmentVariableW",
    "GetModuleFileNameW", "GetPrivateProfileIntW", "GetPrivateProfileStringW",
    "WritePrivateProfileStringW",
}

COMMON_USER32 = {
    "AdjustWindowRect", "BeginPaint", "CheckDlgButton", "CheckMenuItem",
    "CheckRadioButton", "CloseClipboard", "CreateMenu", "CreatePopupMenu",
    "DestroyAcceleratorTable", "DestroyWindow", "EmptyClipboard", "EnableWindow",
    "EndPaint", "FillRect", "FrameRect", "GetClientRect", "GetDlgCtrlID",
    "GetDlgItem", "GetMenu", "GetSysColor", "GetSysColorBrush", "GetSystemMetrics",
    "GetWindowRect", "InvalidateRect", "IsDlgButtonChecked", "IsWindow",
    "KillTimer", "OffsetRect", "OpenClipboard", "PostQuitMessage", "PtInRect",
    "RedrawWindow", "SetClipboardData", "SetCursor", "SetForegroundWindow", "SetTimer",
    "SetWindowPos", "ShowWindow", "TranslateMessage", "UpdateWindow",
}
ANSI_USER32 = {
    "AppendMenuA", "CreateAcceleratorTableA", "CreateWindowExA", "DefWindowProcA",
    "DispatchMessageA", "DrawTextA", "GetDlgItemTextA", "GetMessageA",
    "GetWindowTextA", "LoadCursorA", "LoadIconA", "MessageBoxA", "PostMessageA",
    "RegisterClassA", "SendMessageA", "SetDlgItemTextA", "SetWindowTextA",
    "TranslateAcceleratorA",
}
WIDE_USER32 = {
    "AppendMenuW", "CreateAcceleratorTableW", "CreateWindowExW", "DefWindowProcW",
    "DispatchMessageW", "DrawTextW", "GetDlgItemTextW", "GetMessageW",
    "GetWindowTextW", "LoadCursorW", "LoadIconW", "MessageBoxW", "PostMessageW",
    "RegisterClassW", "SendMessageW", "SetDlgItemTextW", "SetWindowTextW",
    "TranslateAcceleratorW",
}

COMMON_GDI32 = {
    "CreatePen", "CreateSolidBrush", "DeleteObject", "GetStockObject",
    "LineTo", "MoveToEx", "Polygon", "Rectangle", "RoundRect",
    "SelectObject", "SetBkColor", "SetBkMode", "SetTextColor",
}
ANSI_GDI32 = {"CreateFontIndirectA", "GetObjectA", "TextOutA"}
WIDE_GDI32 = {"CreateFontIndirectW", "GetObjectW", "TextOutW"}

TARGETS = {
    "win95": {
        "max_ver": (4, 0),
        "forbid_wide": True,
        "whitelist": {
            "kernel32.dll": COMMON_KERNEL32 | ANSI_KERNEL32,
            "user32.dll": COMMON_USER32 | ANSI_USER32,
            "gdi32.dll": COMMON_GDI32 | ANSI_GDI32,
            "comctl32.dll": {"InitCommonControls"},
        },
    },
    "win2000": {
        "max_ver": (4, 0),
        "forbid_wide": False,
        "whitelist": {
            "kernel32.dll": COMMON_KERNEL32 | WIDE_KERNEL32,
            "user32.dll": COMMON_USER32 | WIDE_USER32,
            "gdi32.dll": COMMON_GDI32 | WIDE_GDI32,
            "comctl32.dll": {"InitCommonControls"},
        },
    },
    "winxp": {
        "max_ver": (5, 1),
        "forbid_wide": False,
        "whitelist": {
            "kernel32.dll": COMMON_KERNEL32 | WIDE_KERNEL32,
            "user32.dll": COMMON_USER32 | WIDE_USER32,
            "gdi32.dll": COMMON_GDI32 | WIDE_GDI32,
            "comctl32.dll": {"InitCommonControls", "InitCommonControlsEx"},
        },
    },
}


def rva_to_offset(rva: int, sections: list) -> int:
    for vaddr, vsize, raw_ptr, raw_sz in sections:
        span = max(vsize, raw_sz)
        if vaddr <= rva < vaddr + span:
            return raw_ptr + (rva - vaddr)
    raise ValueError(f"RVA 0x{rva:X} does not map to any PE section")


def read_cstr(data: bytes, offset: int) -> str:
    end = data.find(b"\x00", offset)
    if end == -1:
        end = len(data)
    return data[offset:end].decode("ascii", errors="replace")


def parse_pe(path: Path) -> dict:
    data = path.read_bytes()
    if data[:2] != b"MZ":
        raise ValueError("Missing MZ header")
    pe_off = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe_off : pe_off + 4] != b"PE\x00\x00":
        raise ValueError("Missing PE signature")

    machine, num_sections, _, _, _, opt_hdr_size, _ = struct.unpack_from("<HHIIIHH", data, pe_off + 4)
    opt_off = pe_off + 24
    magic = struct.unpack_from("<H", data, opt_off)[0]
    if magic != 0x10B:
        raise ValueError(f"Expected PE32 (0x10B), got 0x{magic:X}")

    os_maj, os_min = struct.unpack_from("<HH", data, opt_off + 40)
    sub_maj, sub_min = struct.unpack_from("<HH", data, opt_off + 48)
    subsystem = struct.unpack_from("<H", data, opt_off + 68)[0]

    # DataDirectory[1] = Import Table (at opt_off + 96 + 8)
    import_rva, import_size = struct.unpack_from("<II", data, opt_off + 96 + 8)

    sections = []
    sec_off = opt_off + opt_hdr_size
    for i in range(num_sections):
        off = sec_off + i * 40
        vsize, vaddr, raw_sz, raw_ptr = struct.unpack_from("<IIII", data, off + 8)
        sections.append((vaddr, vsize, raw_ptr, raw_sz))

    imports = {}
    if import_rva != 0 and import_size != 0:
        desc_off = rva_to_offset(import_rva, sections)
        while True:
            orig_first_thunk, _, _, name_rva, first_thunk = struct.unpack_from("<IIIII", data, desc_off)
            if orig_first_thunk == 0 and name_rva == 0 and first_thunk == 0:
                break
            dll_name = read_cstr(data, rva_to_offset(name_rva, sections))
            thunk_rva = orig_first_thunk if orig_first_thunk != 0 else first_thunk
            thunk_off = rva_to_offset(thunk_rva, sections)
            syms = []
            while True:
                entry = struct.unpack_from("<I", data, thunk_off)[0]
                if entry == 0:
                    break
                if entry & 0x80000000:
                    syms.append(f"ORDINAL#{entry & 0xFFFF}")
                else:
                    hint_name_off = rva_to_offset(entry, sections)
                    syms.append(read_cstr(data, hint_name_off + 2))
                thunk_off += 4
            imports[dll_name.lower()] = sorted(syms)
            desc_off += 20

    return {
        "size": len(data),
        "machine": machine,
        "os_ver": (os_maj, os_min),
        "sub_ver": (sub_maj, sub_min),
        "subsystem": subsystem,
        "imports": imports,
    }


def main() -> int:
    ap = argparse.ArgumentParser(description="Verify PE bare-OS compatibility and zero-CRT IAT")
    ap.add_argument("--target", required=True, choices=sorted(TARGETS.keys()))
    ap.add_argument("exe", type=Path)
    args = ap.parse_args()

    spec = TARGETS[args.target]
    info = parse_pe(args.exe)

    print(f"=== PE Compatibility Audit [{args.target}] : {args.exe.name} ({info['size']} bytes) ===")
    print(f"  Machine:          0x{info['machine']:04X} ({'i386' if info['machine'] == 0x14C else 'OTHER'})")
    print(f"  OS Version:       {info['os_ver'][0]}.{info['os_ver'][1]}")
    print(f"  Subsystem Ver:    {info['sub_ver'][0]}.{info['sub_ver'][1]} (Subsystem={info['subsystem']})")
    print(f"  Imported DLLs:    {', '.join(sorted(info['imports'].keys()))}")

    errors = []
    if info["machine"] != 0x14C:
        errors.append(f"Non-32-bit x86 machine: 0x{info['machine']:04X}")
    if info["subsystem"] != 2:
        errors.append(f"Expected IMAGE_SUBSYSTEM_WINDOWS_GUI (2), got {info['subsystem']}")
    if info["os_ver"] > spec["max_ver"]:
        errors.append(f"PE OS version {info['os_ver']} exceeds target max {spec['max_ver']}")
    if info["sub_ver"] > spec["max_ver"]:
        errors.append(f"PE Subsystem version {info['sub_ver']} exceeds target max {spec['max_ver']}")

    for dll, syms in sorted(info["imports"].items()):
        print(f"  [{dll}] ({len(syms)} imports): {', '.join(syms)}")
        if dll not in ALLOWED_DLLS:
            errors.append(f"FORBIDDEN DLL imported: {dll} (breaks zero-CRT / bare-OS guarantee!)")
            continue
        allowed = spec["whitelist"].get(dll, set())
        for sym in syms:
            if spec["forbid_wide"] and sym.endswith("W"):
                errors.append(f"FORBIDDEN Unicode 'W' API on Win95/98: {dll}!{sym}")
            elif sym not in allowed:
                errors.append(f"Unverified/disallowed symbol for {args.target}: {dll}!{sym}")

    if errors:
        print("\nFAILED PE COMPATIBILITY AUDIT:", file=sys.stderr)
        for e in errors:
            print(f"  - {e}", file=sys.stderr)
        return 1

    print(f"\nPASS: {args.exe.name} is 100% verified for bare {args.target} (zero CRT, zero forbidden DLLs)!")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
