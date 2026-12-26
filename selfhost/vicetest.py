#!/usr/bin/env python3
"""Self-hosting on an emulated C64 (headless VICE, 1581, REU).

    ./c64.sh && python3 selfhost/vicetest.py [image | kernel | disk | piece ...]

"kernel" compiles the kernel in one session, from the sources as
they are, with load.fs: as far as that file's list goes.
"image" loads the host's image into the REU and saves it to disk
again. A piece (a name from test.py) is compiled into the REU
with the whole symbol table and saved to disk. Either way the
file c1541 reads back must be the host's bytes. The default is
image, kernel, code (machine code) and prim (colon words).

What it adds to test.py (simulator): the real KERNAL and disk,
and the REU as target memory (treu.fs). Times are C64 cycles,
disk included. --break spoils one expected byte.

"kernel" also keeps the file the C64 built, as selfhost/out/self.prg,
boots it and prints its screen.

"disk" runs nothing: it writes selfhost/out/self.d81, the disk
"kernel" builds from, to do that build by hand in VICE:

    x64sc -drive8type 1581 -reu -reusize 512 -autostart selfhost/out/self.d81

    include setup        setup.fs: loads the compiler
    build
    torg @ tp @ torg @ - s" out" tsave

readme.txt, on the disk as "readme", says the same: to read it
on the C64, type dos, then t:readme.

The disk holds copies: run it again after editing a source. That
replaces the disk; an "out" saved on it is first copied to
selfhost/out/saved.prg.
"""
import os
import re
import shutil
import subprocess
import sys
import tempfile

import host
import test

os.chdir(host.ROOT)  # loadtest.py reads files relative to the root
sys.path.insert(0, os.path.join(host.ROOT, "test", "c64"))
import loadtest as vice  # noqa: E402

REU_KB = 512

# Cycle counter on CIA 2: timer A counts cycles, timer B counts A's
# underflows. The jiffy clock would lose time during disk transfers.
TIMER = """hex
: t0 0 dd0e c! 0 dd0f c! ffff dd04 ! ffff dd06 !
  51 dd0f c! 11 dd0e c! ;
: t. 0 dd0e c! ." T " ffff dd06 @ - u. ffff dd04 @ - u. ;
decimal
"""


# Puts the host image ("host" on the disk) into the REU.
TLOAD = """create lbuf 256 allot
variable lfile
: tload ( taddr -- end )
  s" host" r/o open-file throw lfile !
  begin lbuf 256 lfile @ read-file throw ?dup while
    >r  lbuf over >reu r@ reu-stash  r> +
  repeat
  lfile @ close-file throw ;
"""


def source(*path):
    with open(os.path.join(host.ROOT, *path), encoding="latin-1") as f:
        return f.read()


def make_disk(work, files, prg=None):
    disk = os.path.join(work, "self.d81")
    args = ["c1541", "-format", "self,01", "d81", disk,
            "-write", "gforth-c64.prg", "gforth"]
    if prg:
        args += ["-write", prg, "host,p"]
    for name, text in files.items():
        path = os.path.join(work, name + ".fs")
        with open(path, "w", encoding="latin-1", newline="") as f:
            f.write(text)
        args += ["-write", path, name + ",s"]
    subprocess.run(args, check=True, capture_output=True)
    return disk


def command(sock, cmd):
    """Type cmd on the C64 and return what it printed."""
    vice.mon(sock, "f 0400 07e7 20")
    vice.mon(sock, f"keybuf {cmd}\\x0d")
    text = vice.wait_screen(sock, lambda t: vice.finished(cmd, t), 900)
    got = " ".join(text.partition(cmd)[2].split())
    if not got.endswith("ok") or "<<<" in got:
        sys.exit(f"{cmd}: {' '.join(text.split())}")
    return got


def seconds(out):
    high, low = re.search(r"t (\d+) (\d+)", out).groups()
    return (int(high) * 65536 + int(low)) / test.CPU_HZ


def free(out):
    return int(re.search(r"u (\d+)", out).group(1))


UNUSED = '." u " unused u.'


def on_c64(work, disk, steps):
    """Boot, type the steps (name, command), then return the file
    "out" from the disk and each step's output by name."""
    sock = os.path.join(work, "vice.sock")
    vice.tmux(sock, "new", "-d", "-s", "v", "-x", "100", "-y", "500",
              f"{vice.X64SC} -config {work}/vicerc +sound -warp "
              f"-drive8type 1581 -reu -reusize {REU_KB} -autostart {disk}")
    try:
        vice.time.sleep(3)
        boot = vice.wait_screen(sock, lambda t: "warranty" in t, 90)
        if "warranty" not in boot:
            sys.exit("boot failed")
        said = {name: command(sock, cmd) for name, cmd in steps}
        vice.mon(sock, "detach 8")  # so that the image is complete
        saved = os.path.join(work, "out")
        subprocess.run(["c1541", disk, "-read", "out", saved],
                       check=True, capture_output=True)
        with open(saved, "rb") as f:
            return f.read(), said
    finally:
        subprocess.run(["tmux", "-S", sock, "kill-server"])


def common_files():
    return {"order": source("kernel-ec", "order.fs"),
            "reu": source("kernel-ec", "reu.fs"),
            "treu": source("selfhost", "treu.fs"),
            "timer": TIMER}


def round_trip(image, syms):
    """Host image -> REU -> disk."""
    files = common_files()
    files["file"] = source("kernel-ec", "file.fs")
    files["tload"] = TLOAD
    steps = [(c, "include " + c)
             for c in ("timer", "file", "treu", "tload")]
    steps.append(("save", f't0 {host.BASE} dup tload over - s" out" tsave t.'))
    with tempfile.TemporaryDirectory() as work:
        disk = make_disk(work, files, "kernl-6502.fi")
        got, said = on_c64(work, disk, steps)
    differ = test.compare(syms, host.BASE, spoil(image), got)
    print(f"image into the REU and out to disk: "
          + (differ or f"SAME {len(image)} bytes")
          + f"; {seconds(said['save']):.0f} s")
    return bool(differ)


def spoil(want):
    want = bytearray(want)
    if "--break" in sys.argv:
        want[len(want) // 2] ^= 1
    return bytes(want)


# The sources "kernel" reads, under their names on the disk
# (disk-name in load.fs).
KERNEL = {"prim.fs": "arch/6502/prim.fs",
          "zero.fs": "arch/6502/zero.fs",
          "kernel-prim.fs": "kernel/prim.fs",
          "kernel-doers.fs": "kernel/doers.fs",
          "softuart.fs": "arch/6502/softuart.fs",
          "c64file.fs": "arch/6502/c64file.fs",
          "basics.fs": "kernel-ec/basics.fs",
          "vars.fs": "kernel-ec/vars.fs",
          "io.fs": "kernel-ec/io.fs",
          "strcomp.fs": "compat/strcomp.fs",
          "nio.fs": "kernel-ec/nio.fs",
          "errore.fs": "kernel-ec/errore.fs",
          "version.fs": "kernel/version.fs",
          "int.fs": "kernel-ec/int.fs",
          "comp.fs": "kernel-ec/comp.fs",
          "saccept.fs": "kernel-ec/saccept.fs",
          "doers.fs": "kernel-ec/doers.fs",
          "cbr.fs": "kernel-ec/cbr.fs",
          "cloop.fs": "kernel-ec/cloop.fs",
          "quotes.fs": "kernel-ec/quotes.fs",
          "environ.fs": "kernel-ec/environ.fs",
          "getdoers.fs": "kernel-ec/getdoers.fs",
          "c64io.fs": "kernel-ec/c64io.fs",
          "c64dos.fs": "kernel-ec/c64dos.fs"}


BUILT = os.path.join(host.OUT, "self.prg")


def boot_built():
    """Boot the C64-built file, then compile, run and include on it.
    Print its screen; return nonzero if any of that fails."""
    with tempfile.TemporaryDirectory() as work:
        disk = os.path.join(work, "boot.d64")
        subprocess.run(
            ["c1541", "-format", "boot,01", "d64", disk,
             "-write", BUILT, "gforth",
             "-write", os.path.join(host.ROOT, "kernel-ec", "tools.fs"),
             "tools,s"], check=True, capture_output=True)
        sock = os.path.join(work, "vice.sock")
        vice.tmux(sock, "new", "-d", "-s", "v", "-x", "100", "-y", "500",
                  f"{vice.X64SC} -config {work}/vicerc +sound -warp "
                  f"-autostart {disk}")
        try:
            vice.time.sleep(3)
            text = vice.wait_screen(sock, lambda t: "warranty" in t, 90)
            print("booting the C64-built file:")
            for row in range(0, len(text), 40):
                if text[row:row + 40].strip():
                    print("  | " + text[row:row + 40].rstrip())
            if "warranty" not in text:
                print("boot failed")
                return 1
            for cmd in (': t 6 7 * . ; t', "include tools", "1 2 .s"):
                said = command(sock, cmd)
                print(f"  {cmd} -> {said}")
        finally:
            subprocess.run(["tmux", "-S", sock, "kill-server"])
    return 0


def kernel_files(image, syms):
    """What "kernel" needs on its disk: name -> text."""
    # An empty symbol list: the word lists load.fs expects, with
    # nothing in them.
    _, symbols = test.symbol_source(image, syms, used=set())
    files = common_files()
    for disk_name, path in KERNEL.items():
        files[disk_name] = source(*path.split("/"))
    for name, path in (("meta", "selfhost"), ("opcodes", "kernel-ec"),
                       ("asm", "kernel-ec"), ("metaasm", "selfhost"),
                       ("load", "selfhost")):
        files[name] = source(path, name + ".fs")
    files["syms"] = symbols
    files["setup"] = source("selfhost", "setup.fs")
    files["readme"] = source("selfhost", "readme.txt")
    return files


def write_disk(image, syms):
    """Keep the disk of "kernel", for a build by hand."""
    kept = os.path.join(host.OUT, "self.d81")
    if os.path.exists(kept):
        saved = os.path.join(host.OUT, "saved.prg")
        read = subprocess.run(["c1541", kept, "-read", "out", saved],
                              capture_output=True)
        if not read.returncode:
            print("kept the old disk's \"out\" as selfhost/out/saved.prg")
    with tempfile.TemporaryDirectory() as work:
        shutil.copy(make_disk(work, kernel_files(image, syms)), kept)
    print("wrote " + os.path.relpath(kept, host.ROOT))
    return False


def build_kernel(image, syms):
    """The kernel in one session (load.fs): so far the pieces code,
    code2, prim, softuart, c64file, vars, strio, int, comp,
    saccept, cond, quotes, environ, getdoers, c64io and c64dos
    of test.py, with nothing carried over by hand, then tfinish and
    tboot. The compiler gets no names or values from the host: it
    records each word itself. The whole image is compared, with
    nothing zeroed."""
    start, end = host.BASE, test.piece_range(image, syms, "c64dos")[1]
    want = bytearray(image[:end - start])
    files = kernel_files(image, syms)  # syms: to name a difference
    steps = [(c, "include " + c) for c in ("timer", "setup")]
    steps += [("u2", UNUSED), ("compile", "t0 build t."), ("u3", UNUSED),
              ("count", '." n " tcount @ u.'),
              ("save", f't0 torg @ tp @ torg @ - s" out" tsave t.')]
    with tempfile.TemporaryDirectory() as work:
        disk = make_disk(work, files)
        got, said = on_c64(work, disk, steps)
    with open(BUILT, "wb") as f:
        f.write(got)

    differ = test.compare(syms, start, spoil(want), got)
    count = re.search(r"n (\d+)", said["count"]).group(1)
    print(f"kernel ${start:04x}-${end - 1:04x}, {count} colon definitions: "
          + (differ or f"SAME {len(want)} bytes"))
    print(f"  dictionary: {free(said['u2'])} free before compiling, "
          f"{free(said['u3'])} after")
    print("  seconds, disk included: " + ", ".join(
        f"{label} {seconds(said[label2]):.0f}" for label, label2 in (
            ("compile", "compile"),
            ("save", "save"))))
    return bool(boot_built() or differ)


def build_piece(image, syms, name):
    start, end, want = test.expected(image, syms, name)
    table, symbols = test.symbol_source(image, syms, own=(start, end))
    files = common_files()
    files["meta"] = source("selfhost", "meta.fs")
    files["syms"] = symbols
    files["case"] = test.case_source(image, syms, start)
    # A piece that is part of a file is cut out as test.py does.
    files["src"] = (source("kernel", "prim.fs") if name == "prim"
                    else test.piece_source(image, syms, name))
    asm = name in test.CODE
    if asm:
        files["opcodes"] = source("kernel-ec", "opcodes.fs")
        files["asm"] = source("kernel-ec", "asm.fs")
        files["metaasm"] = source("selfhost", "metaasm.fs")
    steps = [(c, "include " + c) for c in ("timer", "order", "treu")]
    steps += [("u0", UNUSED), ("compiler", "t0 include meta t."),
              ("u1", UNUSED)]
    if asm:
        steps += [(c, "include " + c) for c in ("asm", "metaasm")]
    steps += [("symbols", "t0 include syms t."), ("u2", UNUSED),
              ("case", "include case"),
              # talign: the next header would do this.
              ("compile", 't0 s" src" compile-file '
               + ("talign " if name == "code" else "") + "tcheck t."),
              ("count", '." n " tcount @ u.'),
              ("save", f't0 torg @ tp @ torg @ - s" out" tsave t.')]
    with tempfile.TemporaryDirectory() as work:
        disk = make_disk(work, files)
        got, said = on_c64(work, disk, steps)

    differ = test.compare(syms, start, want, got)
    count = re.search(r"n (\d+)", said["count"]).group(1)
    print(f"{name} ${start:04x}-${end - 1:04x}, {count} colon definitions: "
          + (differ or f"SAME {len(want)} bytes"))
    print(f"  dictionary: compiler {free(said['u0']) - free(said['u1'])} "
          f"bytes, {len(table)} symbols, {free(said['u2'])} left")
    print("  seconds, disk included: " + ", ".join(
        f"{label} {seconds(said[k]):.0f}" for label, k in (
            ("load compiler", "compiler"), ("load symbols", "symbols"),
            ("compile", "compile"), ("save", "save"))))
    return bool(differ)


def main():
    image, syms = host.build()
    names = [a for a in sys.argv[1:] if not a.startswith("-")]
    failed = 0
    whole = {"image": round_trip, "kernel": build_kernel,
             "disk": write_disk}
    for name in names or ["image", "kernel", "code", "prim"]:
        failed += (whole[name](image, syms) if name in whole
                   else build_piece(image, syms, name))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
