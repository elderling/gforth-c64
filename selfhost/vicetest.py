#!/usr/bin/env python3
"""Compile kernel/prim.fs on an emulated C64 (headless VICE, 1581,
REU) and compare with the host's bytes.

    ./c64.sh && python3 selfhost/vicetest.py

What it adds to test.py (simulator): the real KERNAL and disk, the
source with its comments and indentation, and the whole symbol
table. Times are C64 cycles, disk included. --break spoils one
expected byte. The compiler does not use the REU yet.
"""
import os
import re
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


def make_disk(work, files):
    disk = os.path.join(work, "self.d81")
    args = ["c1541", "-format", "self,01", "d81", disk,
            "-write", "gforth-c64.prg", "gforth"]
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


def build_on_c64(work, disk):
    """Returns the compiled bytes and the measurements."""
    sock = os.path.join(work, "vice.sock")
    vice.tmux(sock, "new", "-d", "-s", "v", "-x", "100", "-y", "500",
              f"{vice.X64SC} -config {work}/vicerc +sound -warp "
              f"-drive8type 1581 -reu -reusize {REU_KB} -autostart {disk}")
    try:
        vice.time.sleep(3)
        boot = vice.wait_screen(sock, lambda t: "warranty" in t, 90)
        if "warranty" not in boot:
            sys.exit("boot failed")
        command(sock, "include timer")
        command(sock, "include order")
        before = free(command(sock, UNUSED))
        m = {}
        m["load compiler"] = seconds(command(sock, "t0 include meta t."))
        loaded = free(command(sock, UNUSED))
        m["load symbols"] = seconds(command(sock, "t0 include syms t."))
        left = free(command(sock, UNUSED))
        command(sock, "include case")
        m["compile"] = seconds(
            command(sock, 't0 s" prim" compile-file t.'))
        out = command(sock, '." n " tcount @ u. tbuf u. tp @ torg @ - u.')
        count, addr, size = map(int, re.search(
            r"n (\d+) (\d+) (\d+)", out).groups())
        saved = os.path.join(work, "built.bin")
        vice.mon(sock, f'bsave "{saved}" 0 {addr:04x} {addr + size - 1:04x}')
        with open(saved, "rb") as f:
            got = f.read()
    finally:
        subprocess.run(["tmux", "-S", sock, "kill-server"])
    m.update(count=count, compiler=before - loaded, table=loaded - left,
             left=left)
    return got, m


def main():
    image, syms = host.build()
    start, end = test.piece_range(image, syms, "prim")
    want = bytearray(image[start - host.BASE:end - host.BASE])
    if "--break" in sys.argv:
        want[len(want) // 2] ^= 1

    def source(*path):
        with open(os.path.join(host.ROOT, *path), encoding="latin-1") as f:
            return f.read()

    table, symbols = test.symbol_source(image, syms)
    files = {
        "order": source("kernel-ec", "order.fs"),
        "meta": source("selfhost", "meta.fs"),
        "syms": symbols,
        "case": test.case_source(image, syms, start),
        "timer": TIMER,
        "prim": source("kernel", "prim.fs"),
    }
    with tempfile.TemporaryDirectory() as work:
        disk = make_disk(work, files)
        got, m = build_on_c64(work, disk)

    differ = test.compare(syms, start, bytes(want), got)
    print(f"kernel/prim.fs ${start:04x}-${end - 1:04x}, "
          f"{m['count']} colon definitions: "
          + (differ or f"SAME {len(want)} bytes"))
    print(f"dictionary: compiler {m['compiler']} bytes, {len(table)} "
          f"symbols {m['table']} bytes, {m['left']} left")
    print("seconds, disk included: " + ", ".join(
        f"{k} {m[k]:.0f}"
        for k in ("load compiler", "load symbols", "compile")))
    return 1 if differ else 0


if __name__ == "__main__":
    sys.exit(main())
