#!/usr/bin/env python3
"""Compile pieces of the kernel with meta.fs in the simulator and
compare them with the host's bytes.

    ./c64.sh && python3 selfhost/test.py [piece ...]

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
# name: (source files, first and last word they add to the image).
PIECES = {
    "code": (["arch/6502/prim.fs"], "noop", "c!"),
    # The rest of prim.fs, up to the files it includes.
    "code2": (["arch/6502/prim.fs"], "cmove", "(+loop)"),
    "softuart": (["arch/6502/softuart.fs"], "ascii-emit", "page"),
    "c64file": (["arch/6502/c64file.fs"], "default-drive", "c64-reset"),
    "prim": (["kernel/prim.fs"], "perform", '"newline'),
    "vars": (["kernel-ec/vars.fs", "kernel-ec/basics.fs"], "true", "hex"),
    "environ": (["kernel-ec/environ.fs"], "env=", "environment?"),
    "strio": (["compat/strcomp.fs", "kernel-ec/io.fs", "kernel-ec/nio.fs",
               "kernel-ec/errore.fs", "kernel/version.fs"],
              "str=", "version-string"),
    "c64io": (["kernel-ec/c64io.fs"], "ascii>petscii", "require"),
    "int": (["kernel-ec/int.fs"], "tib", "boot"),
    "comp": (["kernel-ec/comp.fs"], "allot", "marker"),
    # cond.fs only includes these two.
    "cond": (["kernel-ec/cbr.fs", "kernel-ec/cloop.fs"], "?struc", "?exit"),
    "saccept": (["kernel-ec/saccept.fs"], "echo", "accept"),
    "quotes": (["kernel-ec/quotes.fs"], "cliteral", 's\\"'),
    "getdoers": (["kernel-ec/getdoers.fs"], "docon:", "dodoes:"),
    "c64dos": (["kernel-ec/c64dos.fs"], "dos-buf", "dos"),
    # The last file before pass.fs, then tfinish and tboot in place
    # of pass.fs and >boot.
    "pass": (["kernel-ec/c64dos.fs"], "dos-buf", "dos"),
}
# Pieces whose own words are left out of the symbol list, so that
# meta.fs has to record them itself.
RECORDS = {"cond", "prim", "vars", "int", "comp"}
# Pieces that rely on the number base an earlier file left
# (vars.fs: hex), as they do when the whole kernel is built.
STARTS_HEX = {"strio", "comp", "quotes"}
# Pieces that are only part of a file: from the line starting with
# the first string up to the line starting with the second.
# "code" begins at the start of the image, with the PRG header.
CUT = {"code": ("hex", "code CMOVE"),
       "code2": ("code CMOVE", "UNDEF-WORDS")}
# A require to replace by the file, which has no place of its own
# in the include list.
SPLICE = {"code": ("./zero.fs", ["arch", "6502", "zero.fs"])}
# The two cells at the start of the image that mach.fs's >boot
# (tboot in meta.fs) fills in after the last file, for c64-cold.
# The range is from the first one to the end of the second.
BOOT_CELLS = (0x80D, 0x811)
# Pieces with CODE words, which need the assembler and metaasm.fs.
CODE = {"code", "code2", "softuart", "c64file"}
# Pieces that need prim.fs's host definitions, which in a whole
# build are left over from piece "code".
HOST_DEFS = {"code2", "softuart", "c64file"}
# Cells inside a piece whose final value a LATER kernel file stores.
# User variables: stored by pass.fs, the last; zero until then.
LATER = {"vars": ["normal-dp", "Last"]}
# Deferred words c64io.fs points elsewhere: until then, the action
# the piece itself gave them.
RESET = {"int": {"(unclosed)": "(paren-eol)", "(refill-file)": "noop"}}
# Target words meta.fs itself compiles.
OWN = [":docol", ":dovar", ":docon", ":doacon", ":douser", ":dodefer",
       "noop", '(s")', '(.")', '(abort")', "lit", ";s", "branch", "?branch", "(do)",
       "(?do)", "(loop)", "(+loop)", "unloop",
       ":dodoes", "!does", "compile,", "!"]


def squeeze(line):
    return line if '"' in line else re.sub(r"[ \t]{2,}", " ", line)


def read(*path):
    """A source file for the RAM disk, which is small: without its
    full-line comments, indentation, stack comments and most
    end-of-line ones (a backslash, a space and a letter), and
    trailing blanks. Blank
    lines matter, but one does for several. A run of blanks (the
    assembler's columns) becomes one space, except on a line with
    a string."""
    with open(os.path.join(host.ROOT, *path), encoding="latin-1") as f:
        text = "".join(squeeze(re.sub(r"(?<!:)\s\( [^)]*\)|(?<![: \t])(?<!postpone)[ \t]+\\ [A-Za-z].*", "",
                              line.lstrip(" \t") or "\n")).rstrip() + "\n"
                       for line in f
                       if not re.match(r"\s*\\([gG]?\s|$)", line))
    return re.sub(r"\n{3,}", "\n\n", text)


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
            '  cr ." FWD " tforwards @ .',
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
    near = max(((a, n) for a, k, n in syms if k != "doer" and a <= addr),
               default=(0, "the start"))[1]
    return (f"DIFFER at ${addr:04x} (in or after {near}): "
            f"want {want[at:at + 8].hex(' ')}, got {got[at:at + 8].hex(' ')};"
            f" {len(want)} bytes wanted, {len(got)} built")


def host_definitions(image, syms):
    """prim.fs's start-macros blocks and its UNLOCK line, and the
    address of its label "Next", which next, jumps to. That label is
    not in the symbol list; noop is just a JMP to it."""
    noop = next(a for a, _, n in syms if n == "noop")
    nxt = int.from_bytes(image[noop + 3 - host.BASE:][:2], "little")
    blocks = re.findall(r"^(?:start-macros|UNLOCK)\b.*?^(?:end-macros|LOCK)$",
                        read("arch", "6502", "prim.fs"), re.M | re.S)
    assert len(blocks) == 3, "prim.fs's host definitions have changed"
    return "\n".join(["hex", f'start-macros {nxt:x} constant "Next" end-macros',
                      *blocks]) + "\n"


def symbol_source(image, syms, used=None, own=(0, 0)):
    """The host's symbol list as Forth source for meta.fs, and its
    lines. used: take only these names (lower case). Immediate words
    are left out: calling one instead of running it would compile
    wrong code silently. own: the range being compiled, whose
    constants the compiler has to define for itself."""
    def wanted(name):
        return used is None or name.lower() in used

    def cell(addr):
        return int.from_bytes(image[addr - host.BASE:addr - host.BASE + 2],
                              "little")

    table = [f"{a:x} =: {n}\n" for a, k, n in syms
             if k != "immediate" and wanted(n)]
    immediates = [f"{a:x} =: {n}\n" for a, k, n in syms
                  if k == "immediate" and wanted(n)]
    # Constants' values, which the compiler needs (their code field
    # is :docon or :doacon, the value follows).
    docons = [a for a, _, n in syms if n in (":docon", ":doacon")]
    consts = [f"{cell(a + 2):x} =: {n}\n" for a, k, n in syms
              if k == "word" and wanted(n) and cell(a) in docons
              and not own[0] <= a < own[1]]
    # =: is a shorter CONSTANT, again for the RAM disk.
    return table, (": =: constant ;\n"
                   "get-current tsyms set-current hex\n" + "".join(table)
                   + "tconsts set-current\n" + "".join(consts)
                   + "timmed set-current\n" + "".join(immediates)
                   + "decimal set-current\n")


def piece_range(image, syms, name):
    """Where a piece sits in the host image: (start, end)."""
    _, first, last = PIECES[name]
    start, end = host.word_range(image, syms, first, last)
    if name == "code":
        start = host.BASE
    if name == "prim":
        # The data of "newline follows its header: a count and
        # that many characters.
        at = next(a for a, _, n in syms if n == last)
        end = at + 3 + image[at + 2 - host.BASE]
    if name == "softuart":
        # It begins with labelled subroutines, which have no header:
        # they start where kernel/prim.fs ends.
        start = piece_range(image, syms, "prim")[1]
    return start, end


def user_cells(image, syms):
    """Where the two user variables pass.fs stores keep their values:
    in main-task's area, at the offset each one holds."""
    find = {n: a for a, _, n in syms}
    return {n: find["main-task"] + 2 + int.from_bytes(
        image[find[n] + 2 - host.BASE:][:2], "little")
        for n in ("normal-dp", "Last")}


def unfinished_int(syms, start, want):
    """Change want (bytes from start, int.fs included) to what a
    build holds before the files after int.fs."""
    for name, action in RESET["int"].items():
        word, xt = (next(a for a, _, n in syms if n == w)
                    for w in (name, action))
        want[word + 2 - start:word + 4 - start] = xt.to_bytes(2, "little")
    no_chain_heads(syms, start, want)


def no_chain_heads(syms, start, want):
    """Zero in want what only the end of a build can fill in."""
    # The 16 chain heads of forth-wordlist describe the finished
    # dictionary; cross.fs fills them in when the build is done.
    at = next(a for a, _, n in syms if n == "forth-wordlist") + 2 - start
    want[at:at + 32] = bytes(32)


def expected(image, syms, name):
    """(start, end, bytes) a piece should compile to."""
    start, end = piece_range(image, syms, name)
    want = bytearray(image[start - host.BASE:end - host.BASE])
    for late in LATER.get(name, []):
        # A user word's data is its offset in main-task's area.
        area, user = (next(a for a, _, n in syms if n == w)
                      for w in ("main-task", late))
        offset = int.from_bytes(image[user + 2 - host.BASE:][:2], "little")
        at = area + 2 + offset - start
        want[at:at + 2] = bytes(2)
    if name == "code":
        a, b = (at - start for at in BOOT_CELLS)
        want[a:b] = bytes(b - a)
    if name == "int":
        unfinished_int(syms, start, want)
    if "--break" in sys.argv:
        want[len(want) // 2] ^= 1
    return start, end, bytes(want)


def piece_source(image, syms, name):
    source = "".join(read(path) for path in PIECES[name][0])
    if name in CUT:
        first, after = (source.index("\n" + line) + 1 for line in CUT[name])
        source = source[first:after]
    if name in SPLICE:
        required, path = SPLICE[name]
        line = f"require {required}\n"
        assert line in source, "nothing to splice"
        source = source.replace(line, read(*path))
    if name in STARTS_HEX:
        source = "hex\n" + source
    if name in HOST_DEFS:
        source = host_definitions(image, syms) + source
    return source


def check(image, syms, name):
    start, end, want = expected(image, syms, name)
    source = piece_source(image, syms, name)

    # Only the symbols this source can name, to fit the RAM disk.
    used = {w.lower() for w in source.split()} | set(OWN)
    used |= {w.lower() for w in RESET.get(name, {}).values()}
    stored = set()              # cells tfinish has to store
    if name == "pass":
        assert end == host.BASE + len(image), "c64dos.fs is no longer last"
        used |= {"forth-wordlist", "boot", "main-task"}
    listed = syms
    if name in RECORDS:
        listed = [s for s in syms
                  if s[1] == "doer" or not start <= s[0] < end]
    table, symbols = symbol_source(image, listed, used, (start, end))
    if name == "pass":
        # What compiling vars.fs would have left for tfinish.
        cells = user_cells(image, syms)
        symbols += ("get-current thost set-current hex\n"
                    + "".join(f"{a:x} =: {n}\n"
                              for n, a in cells.items())
                    + "decimal set-current\n")
        wordlist = next(a for a, _, n in syms if n == "forth-wordlist")
        stored = set(cells.values()) | {wordlist + 2 + 2 * i
                                        for i in range(16)}
        stored |= {BOOT_CELLS[0], BOOT_CELLS[0] + 2}    # tboot
    case = case_source(image, syms, start)
    assembler = {}
    if name in CODE:
        assembler = {"opcodes": read("kernel-ec", "opcodes.fs"),
                     "asm": read("kernel-ec", "asm.fs"),
                     "metaasm": read("selfhost", "metaasm.fs")}
    files = {name: text.encode("latin-1") for name, text in {
        **assembler,
        "order": read("kernel-ec", "order.fs"),
        "tram": read("selfhost", "tram.fs"),
        "meta": read("selfhost", "meta.fs"),
        "syms": symbols,
        "case": case,
        "src": source,
    }.items()}
    steps = ["include order", "unused .( U0 ) u.", "include tram",
             "include meta",
             "unused .( U1 ) u.", "include syms", "unused .( U2 ) u.",
             "include case", 's" src" compile-file' + {"pass": " tfinish tboot",
                                     # The next header would do this.
                                     "code": " talign", "c64file": " talign"}.get(name, "") + ("" if name == "pass" else " tcheck"),
             "dump"]
    if name in CODE:
        steps[5:5] = ["include asm", "include metaasm", "unused .( UA ) u."]
    typed = lambda n: "".join(s + "\n" for s in steps[:n])

    _, ready = run(files, typed(len(steps) - 2))
    _, built = run(files, typed(len(steps) - 1))
    text, _ = run(files, typed(len(steps)))

    lines = re.findall(r"HEX ([0-9A-Fa-f ]+)", text)
    got = bytes(int(b, 16) for line in lines for b in line.split())
    count = re.search(r"COUNT (\d+)", text)
    if not count or "error" in text or "<<<" in text:
        at = max(text.find("error"), text.find("<<<"))
        sys.exit(text[max(at - 600, 0):at + 600] if at >= 0 else text[-1500:])
    differ = compare(syms, start, want, got)
    fwd = int(re.search(r"FWD (\d+)", text).group(1))
    patches = [(int(a, 16), int(x, 16)) for a, x in
               re.findall(r"P ([0-9A-Fa-f]+) ([0-9A-Fa-f]+) ", text)]
    missing = stored - {addr for addr, _ in patches}
    if missing:
        differ = differ or f"DIFFER: no store at ${min(missing):04x}"
    for addr, x in patches:
        cell = image[addr - host.BASE:addr - host.BASE + 2]
        if int.from_bytes(cell, "little") != x:
            differ = differ or f"DIFFER: stored ${x:04x} at ${addr:04x}"
    print(f"{name} ${start:04x}-${end - 1:04x}, "
          f"{count.group(1)} colon definitions: "
          + (differ or f"SAME {len(want)} bytes")
          + (f", {len(patches)} stores outside it" if patches else "")
          + (f", {fwd} forward references" if fwd else ""))
    free = [int(x) for x in re.findall(r"U[012A] (\d+)", text)]
    # U0, U1, (UA after the assembler,) U2
    asm = f"assembler {free[1] - free[2]} bytes, " if name in CODE else ""
    print(f"  dictionary: compiler {free[0] - free[1]} bytes, {asm}"
          f"{len(table)} symbols {free[-2] - free[-1]} bytes; compile "
          f"{(built - ready) / CPU_HZ:.1f} s at 1 MHz, no disk time")
    return bool(differ)


def main():
    image, syms = host.build()
    names = [a for a in sys.argv[1:] if a != "--break"] or list(PIECES)
    return 1 if sum(check(image, syms, n) for n in names) else 0


if __name__ == "__main__":
    sys.exit(main())
