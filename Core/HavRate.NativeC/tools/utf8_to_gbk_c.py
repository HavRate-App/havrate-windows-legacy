#!/usr/bin/env python3
"""
Convert UTF-8 Chinese C string literals into 3-digit octal-escaped GBK (CP936)
bytes for native bare Windows 95 / 98 / ME ANSI executables (zero unicows.dll).

Why 3-digit octal escapes (\\ooo) instead of \\xHH or raw GBK bytes?
  1. In GBK, trail bytes can be 0x5C ('\\'), which breaks C string literals if raw.
  2. In C, \\xHH greedily eats following hex digits ('0'-'9','A'-'F','a'-'f'),
     whereas \\ooo consumes at most 3 octal digits and is 100% unambiguous.
"""

import sys
from pathlib import Path

GBK_FALLBACK = {
    "¥": "￥",
    "•": "·",
    "▸": ">",
    "▾": "v",
    "✓": "√",
    "\u00a0": " ",
}


def encode_char_gbk_octal(ch: str) -> str:
    mapped = GBK_FALLBACK.get(ch, ch)
    if ord(mapped) < 128:
        if mapped == '"':
            return '\\"'
        if mapped == '\\':
            return '\\\\'
        return mapped
    try:
        raw = mapped.encode("gbk")
    except UnicodeEncodeError as exc:
        raise ValueError(f"Character U+{ord(ch):04X} ({ch!r}) is not representable in GBK (CP936)") from exc
    return "".join(f"\\{b:03o}" for b in raw)


def convert_c_source(src: str) -> str:
    out = []
    i = 0
    n = len(src)
    while i < n:
        c = src[i]
        # Line comment
        if c == "/" and i + 1 < n and src[i + 1] == "/":
            end = src.find("\n", i)
            if end == -1:
                end = n
            comment = src[i:end]
            out.append("".join(ch if ord(ch) < 128 else " " for ch in comment))
            i = end
            continue
        # Block comment
        if c == "/" and i + 1 < n and src[i + 1] == "*":
            end = src.find("*/", i + 2)
            if end == -1:
                end = n
            else:
                end += 2
            comment = src[i:end]
            out.append("".join(ch if ord(ch) < 128 else " " for ch in comment))
            i = end
            continue
        # Char literal
        if c == "'":
            out.append(c)
            i += 1
            while i < n:
                ch = src[i]
                out.append(ch)
                i += 1
                if ch == "\\" and i < n:
                    out.append(src[i])
                    i += 1
                elif ch == "'":
                    break
            continue
        # String literal
        if c == '"':
            is_wide = len(out) > 0 and out[-1] == "L" and (len(out) == 1 or not (out[-2].isalnum() or out[-2] == "_"))
            out.append('"')
            i += 1
            while i < n:
                ch = src[i]
                if ch == "\\" and i + 1 < n:
                    out.append(ch)
                    out.append(src[i + 1])
                    i += 2
                    continue
                if ch == '"':
                    out.append('"')
                    i += 1
                    break
                if ord(ch) < 128 or is_wide:
                    out.append(ch)
                else:
                    out.append(encode_char_gbk_octal(ch))
                i += 1
            continue

        out.append(c if ord(c) < 128 else " ")
        i += 1

    return "".join(out)


def main() -> int:
    if len(sys.argv) != 3:
        print(f"Usage: {sys.argv[0]} <input.c> <output.c>", file=sys.stderr)
        return 2
    in_path = Path(sys.argv[1])
    out_path = Path(sys.argv[2])
    src = in_path.read_text(encoding="utf-8")
    converted = convert_c_source(src)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(converted, encoding="ascii")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
