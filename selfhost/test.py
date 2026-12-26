#!/usr/bin/env python3
"""Compile kernel/prim.fs with meta.fs in the simulator and compare
its colon words with the host's bytes.

    ./c64.sh && python3 selfhost/test.py

Also reports cycles and dictionary bytes. --break spoils one
expected byte, to check that a difference is reported.
"""
import os
import re
import subprocess
import sys
import tempfile

import host

sys.path.insert(0, os.path.join(host.ROOT, "test", "sim"))
import sim  # noqa: E402

CPU_HZ = 985248  # PAL C64
# The first and last words kernel/prim.fs adds to the image.
FIRST, LAST = "perform", '"newline'
# Target words meta.fs itself compiles.
OWN = [":docol", ":dovar", "lit", ";s", "branch", "?branch", "(do)",
       "(?do)", "(loop)", "(+loop)", "unloop"]


def read(*path):
    """A source file for the RAM disk, which is small: without its
    full-line comments, indentation and stack comments. Blank lines
    stay: they matter."""
    with open(os.path.join(host.ROOT, *path), encoding="latin-1") as f:
        return "".join(re.sub(r"\s\( [^)]*\)", "", line.lstrip(" \t") or "\n")
                       for line in f
                       if not re.match(r"\s*\\(\s|$)", line))


def chain_heads(image, syms, start):
    """The newest header below start in each of the 16 chains."""
    def cell(addr):
        at = addr - host.BASE
        return image[at] | image[at + 1] << 8

    wordlist = next(a for a, _, n in syms if n == "forth-wordlist")
    heads = []
    for i in range(16):
        link = cell(wordlist + 2 + 2 * i)
        while link >= start:
            link = cell(link)
        heads.append(link)
    return heads


def case_source(image, syms, start):
    out = ["hex", f"{start:x} set-origin"]
    out += [f"{h:x} theads {i:x} cells + !"
            for i, h in enumerate(chain_heads(image, syms, start))]
    out += ["decimal",
            ": dump ( -- )",
            '  cr ." COUNT " tcount @ . cr  hex',
            "  tp @ torg @ - 0 ?do",
            '    i 15 and 0= if cr ." HEX " then',
            "    tbuf i + c@ .",
            "  loop  decimal ;"]
    return "\n".join(out) + "\n"


def run(files, typed):
    with tempfile.TemporaryDirectory() as work:
        done = subprocess.run(
            [os.path.join(sim.BIN, "mos-sim"), "--cycles",
             sim.build(work, files)],
            input=typed.encode(), capture_output=True, timeout=600)
    text = (done.stdout + done.stderr).decode("latin-1")
    cycles = re.search(r"(\d+) cycles", text)
    if not cycles:
        sys.exit(text)
    return text, int(cycles.group(1))


def compare(syms, start, want, got):
    """None if equal, else where they first differ."""
    if want == got:
        return None
    at = next((i for i, (a, b) in enumerate(zip(want, got)) if a != b),
              min(len(want), len(got)))
    addr = start + at
    near = max((a, n) for a, k, n in syms if k == "word" and a <= addr)[1]
    return (f"DIFFER at ${addr:04x} (in or after {near}): "
            f"want {want[at:at + 8].hex(' ')}, got {got[at:at + 8].hex(' ')};"
            f" {len(want)} bytes wanted, {len(got)} built")


def symbol_source(image, syms, used=None):
    """The host's symbol list as Forth source for meta.fs, and its
    lines. used: take only these names (lower case). Immediate words
    are left out: calling one instead of running it would compile
    wrong code silently."""
    def wanted(name):
        return used is None or name.lower() in used

    def cell(addr):
        return int.from_bytes(image[addr - host.BASE:addr - host.BASE + 2],
                              "little")

    table = [f"{a:x} constant {n}\n" for a, k, n in syms
             if k != "immediate" and wanted(n)]
    # Constants' values, which the compiler needs (their code field
    # is :docon, the value follows).
    docon = next(a for a, _, n in syms if n == ":docon")
    consts = [f"{cell(a + 2):x} constant {n}\n" for a, k, n in syms
              if k == "word" and wanted(n) and cell(a) == docon]
    return table, ("get-current tsyms set-current hex\n" + "".join(table)
                   + "tconsts set-current\n" + "".join(consts)
                   + "decimal set-current\n")


def prim_range(image, syms):
    """Where kernel/prim.fs's colon words sit: (start, end)."""
    # The range ends with the data of "newline: a count and that
    # many characters after its code field.
    start = host.word_range(image, syms, FIRST, FIRST)[0]
    last = next(a for a, _, n in syms if n == LAST)
    return start, last + 3 + image[last + 2 - host.BASE]


def main():
    image, syms = host.build()
    start, end = prim_range(image, syms)
    want = bytearray(image[start - host.BASE:end - host.BASE])
    if "--break" in sys.argv:
        want[len(want) // 2] ^= 1
    source = read("kernel", "prim.fs")

    # Only the symbols this source can name, to fit the RAM disk.
    # Immediate words are left out: calling one instead of running
    # it would compile wrong code silently.
    used = {w.lower() for w in source.split()} | set(OWN)
    table, symbols = symbol_source(image, syms, used)
    files = {name: text.encode("latin-1") for name, text in {
        "order": read("kernel-ec", "order.fs"),
        "meta": read("selfhost", "meta.fs"),
        "syms": symbols,
        "case": case_source(image, syms, start),
        "prim": source,
    }.items()}
    steps = ["include order", "unused .( U0 ) u.", "include meta",
             "unused .( U1 ) u.", "include syms", "unused .( U2 ) u.",
             "include case", 's" prim" compile-file', "dump"]
    typed = lambda n: "".join(s + "\n" for s in steps[:n])

    _, ready = run(files, typed(7))
    _, built = run(files, typed(8))
    text, _ = run(files, typed(9))

    lines = re.findall(r"HEX ([0-9A-Fa-f ]+)", text)
    got = bytes(int(b, 16) for line in lines for b in line.split())
    count = re.search(r"COUNT (\d+)", text)
    if not count or "error" in text:
        sys.exit(text[-1500:])
    differ = compare(syms, start, bytes(want), got)
    print(f"kernel/prim.fs ${start:04x}-${end - 1:04x}, "
          f"{count.group(1)} colon definitions: "
          + (differ or f"SAME {len(want)} bytes"))
    free = [int(x) for x in re.findall(r"U[012] (\d+)", text)]
    print(f"dictionary: compiler {free[0] - free[1]} bytes, "
          f"{len(table)} symbols {free[1] - free[2]} bytes; compile "
          f"{(built - ready) / CPU_HZ:.1f} s at 1 MHz, no disk time")
    return 1 if differ else 0


if __name__ == "__main__":
    sys.exit(main())
