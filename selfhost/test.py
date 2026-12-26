#!/usr/bin/env python3
"""Compile a run of definitions from kernel/prim.fs with meta.fs in
the simulator and compare with the host's bytes.

    ./c64.sh && python3 selfhost/test.py [FIRST LAST]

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


def source_piece(first, last, inside):
    with open(os.path.join(host.ROOT, "kernel", "prim.fs")) as f:
        lines = f.read().splitlines()

    def find(name, start):
        for i in range(start, len(lines)):
            if re.match(rf":\s+{re.escape(name)}(\s|$)", lines[i]):
                return i
        sys.exit(f"{name}: no colon definition in kernel/prim.fs")

    a = find(first, 0)
    b = find(last, a)
    # The closing ";" is not one inside a "\" comment.
    code = lambda line: re.split(r"(?:^|\s)\\(?:\s|$)", line)[0]
    while not re.search(r"(^|\s);(\s|$)", code(lines[b])):
        b += 1
    # The host skips a colon definition when a primitive of that name
    # exists (undef-words), so drop those: keep the definitions whose
    # symbol lies inside the range.
    kept, skipped, keep = [], [], True
    for line in lines[a:b + 1]:
        head = re.match(r":\s+(\S+)", line)
        if head:
            keep = inside(head.group(1))
            if not keep:
                skipped.append(head.group(1))
        if keep:
            kept.append(line)
    for name in (first, last):
        if name in skipped:
            sys.exit(f"{name} is a primitive on the host, not a colon word")
    return "\n".join(kept) + "\n", skipped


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


def case_source(image, syms, start, end, spoil):
    want = list(image[start - host.BASE:end - host.BASE])
    if spoil:
        want[len(want) // 2] ^= 1
    out = ["hex", f"{start:x} set-origin"]
    out += [f"{h:x} theads {i:x} cells + !"
            for i, h in enumerate(chain_heads(image, syms, start))]
    out.append("create expect")
    for i in range(0, len(want), 8):
        out.append(" ".join(f"{b:02x} c," for b in want[i:i + 8]))
    out += [f"{len(want):x} constant #expect", "decimal",
            ": verify ( -- )",
            "  #expect 0 ?do",
            "    tbuf i + c@ expect i + c@ <> if",
            '      ." DIFFER at " torg @ i + u. ." want " expect i + c@ .',
            '      ." got " tbuf i + c@ . unloop exit then',
            "  loop",
            "  tp @ torg @ - #expect <> if",
            '    ." DIFFER in length " tp @ torg @ - . exit then',
            '  ." SAME " #expect . ." bytes" ;']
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


def main():
    args = [a for a in sys.argv[1:] if a != "--break"]
    first, last = args if args else ("negate", "*/")
    image, syms = host.build()
    start, end = host.word_range(image, syms, first, last)
    where = {n.lower(): a for a, k, n in syms if k == "word"}
    docol = next(a for a, _, n in syms if n == ":docol")
    for name in (first, last):
        at = where.get(name.lower(), host.BASE) - host.BASE
        if int.from_bytes(image[at:at + 2], "little") != docol:
            sys.exit(f"{name} is not a colon word in the image")
    piece, skipped = source_piece(
        first, last, lambda n: start <= where.get(n.lower(), 0) < end)
    count = len(re.findall(r"(?m)^:\s", piece))

    # Immediate words are left out: calling one instead of running
    # it would compile wrong code silently.
    table = "".join(f"{a:x} constant {n}\n"
                    for a, k, n in syms if k != "immediate")
    files = {
        "order": open(os.path.join(host.ROOT, "kernel-ec", "order.fs"),
                      "rb").read(),
        "meta": open(os.path.join(host.ROOT, "selfhost", "meta.fs"),
                     "rb").read(),
        "syms": ("get-current tsyms set-current hex\n" + table
                 + "decimal set-current\n").encode(),
        "case": case_source(image, syms, start, end,
                            "--break" in sys.argv).encode(),
        "src": piece.encode(),
    }
    steps = ["include order", "unused .( U0 ) u.", "include meta",
             "unused .( U1 ) u.", "include syms", "unused .( U2 ) u.",
             "include case", 's" src" compile-file', "verify"]
    typed = lambda n: "".join(s + "\n" for s in steps[:n])

    _, boot = run(files, "")
    _, meta = run(files, typed(4))
    _, table_done = run(files, typed(6))
    _, ready = run(files, typed(7))
    _, built = run(files, typed(8))
    text, _ = run(files, typed(9))

    verdict = re.search(r"(SAME|DIFFER)[^\r\n]*", text)
    if not verdict:
        sys.exit(text)
    print(f"{count} definitions, ${start:04x}-${end - 1:04x}: "
          + verdict.group(0).replace(" ok", ""))
    if skipped:
        print(f"primitives on the host, so skipped: {' '.join(skipped)}")
    if verdict.group(1) != "SAME":
        print(text[-1500:])
    free = [int(x) for x in re.findall(r"U[012] (\d+)", text)]
    print(f"dictionary: compiler {free[0] - free[1]} bytes, symbol table "
          f"{free[1] - free[2]} bytes ({table.count(chr(10))} symbols), "
          f"{free[2]} free before the case")
    secs = lambda c: c / CPU_HZ
    print(f"at 1 MHz, no disk time: load compiler {secs(meta - boot):.1f} s,"
          f" symbols {secs(table_done - meta):.1f} s,"
          f" compile {secs(built - ready):.2f} s"
          f" ({secs(built - ready) / count:.3f} s a definition)")
    return 0 if verdict.group(1) == "SAME" else 1


if __name__ == "__main__":
    sys.exit(main())
