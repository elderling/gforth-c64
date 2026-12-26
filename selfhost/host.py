#!/usr/bin/env python3
"""Host side of self-hosting: the sub-artifacts the C64 compiler is
tested against (SELF-HOSTING.md).

    python3 selfhost/host.py                  symbol list
    python3 selfhost/host.py range FIRST LAST bytes of those words

Run ./c64.sh first. Output goes to selfhost/out/.

symbols.txt: "address kind name", hex, in address order.
range.bin:   from the header of FIRST up to the header of the word
             after LAST, cut out of the image. range.txt says where
             it sits.
"""
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "selfhost", "out")
BASE = 0x7FF  # target address of the image file's first byte (mach.fs)


def build():
    """Cross-compile again, dumping symbols. The image must not change."""
    os.makedirs(OUT, exist_ok=True)
    image = os.path.join(OUT, "kernl.fi")
    if os.path.exists(image):
        os.remove(image)
    run = subprocess.run(
        ["./preforth", "-p", ".:~+:.",
         "-e", 's" arch/6502/mach.fs" include ./kernel-ec/main.fs',
         "-e", "include ./selfhost/symbols.fs",
         "-e", "save-cross selfhost/out/kernl.fi - bye"],
        cwd=ROOT, capture_output=True, text=True, errors="replace",
        timeout=300)
    if run.returncode or not os.path.exists(image):
        sys.exit(run.stdout + run.stderr + "\nhost build failed")
    with open(image, "rb") as f, open(os.path.join(ROOT, "kernl-6502.fi"),
                                      "rb") as g:
        data = f.read()
        if data != g.read():
            sys.exit("image differs from kernl-6502.fi: run ./c64.sh")
    syms = []
    for line in run.stdout.splitlines():
        if line.startswith("SYM "):
            _, addr, kind, name = line.split()
            # cross lists some doer routines as words; like all
            # of them they are bare code, without a header.
            if name.startswith(":do"):
                kind = "doer"
            syms.append((int(addr, 16), kind, name))
    return data, sorted(syms)


def header_start(image, addr):
    """Where the header whose code field is at addr begins, or None.
    Layout: link (2), count (low 5 bits = length), name, a space if
    needed for alignment, code field."""
    end = addr - BASE
    for pad in (0, 1):
        if pad and image[end - 1] != 0x20:
            continue
        for n in range(1, 32):
            at = end - pad - n - 1
            if image[at] & 0x80 and image[at] & 0x1F == n:
                return at - 2 + BASE
    return None


def word_range(image, syms, first, last):
    words = [s for s in syms if s[1] != "doer"]
    find = {name.lower(): addr for addr, _, name in words}
    for name in (first, last):
        if name.lower() not in find:
            sys.exit(f"no such word: {name}")
    a, b = find[first.lower()], find[last.lower()]
    later = [addr for addr, _, _ in words if addr > b]
    start = header_start(image, a)
    end = header_start(image, later[0]) if later else BASE + len(image)
    if a > b or start is None or end is None:
        sys.exit("cannot cut that range")
    return start, end


def main():
    args = sys.argv[1:]
    if args and (args[0] != "range" or len(args) != 3):
        sys.exit(__doc__)
    image, syms = build()
    bad = [n for a, k, n in syms
           if k != "doer" and header_start(image, a) is None]
    if bad:
        sys.exit(f"no header at the address of: {' '.join(bad)}")
    with open(os.path.join(OUT, "symbols.txt"), "w") as f:
        f.writelines(f"{a:04x} {k} {n}\n" for a, k, n in syms)
    print(f"image unchanged; {len(syms)} symbols")
    if args:
        start, end = word_range(image, syms, args[1], args[2])
        with open(os.path.join(OUT, "range.bin"), "wb") as f:
            f.write(image[start - BASE:end - BASE])
        with open(os.path.join(OUT, "range.txt"), "w") as f:
            f.write(f"{start:04x} {end:04x} {args[1]} {args[2]}\n")
        print(f"range ${start:04x}-${end - 1:04x}, {end - start} bytes")


if __name__ == "__main__":
    main()
