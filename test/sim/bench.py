#!/usr/bin/env python3
"""Time how long the Forth takes to load source, on mos-sim.

    python3 test/sim/bench.py [label=image ...]

With no arguments, times kernl-6502.fi. Give several images to compare
builds. Times are 6510 cycles shown as seconds on a PAL C64, with the
cost of boot and of an empty include taken off. Disk time is not
modelled: the files come from the stand-in KERNAL's RAM disk.
"""
import os
import re
import subprocess
import sys
import tempfile

import sim

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
HZ = 985248


def library(name):
    with open(os.path.join(ROOT, "kernel-ec", name + ".fs"), "rb") as f:
        return f.read()


WORKLOADS = {
    "string": library("string"),
    "double": library("double"),
    "structure": library("structure"),
    # every number is looked up in the whole dictionary first
    "numbers": b"1 2 3 4 5 drop drop drop drop drop\n" * 20,
}


def cycles(name, source):
    with tempfile.TemporaryDirectory() as work:
        image = sim.build(work, {name: source})
        run = subprocess.run(
            [os.path.join(sim.BIN, "mos-sim"), "--cycles", image],
            input=f"include {name}\nhere u.\n", capture_output=True,
            text=True, errors="replace", timeout=300)
    out = run.stdout + run.stderr
    # "here u." answering proves the include did not abort
    if not re.search(r"here u\. \d+ +ok", out):
        sys.exit(f"{name} failed to load:\n{out[-600:]}")
    return int(re.search(r"(\d+) cycles", out)[1])


def main():
    builds = [a.split("=", 1) for a in sys.argv[1:]] or [["now", sim.IMAGE]]
    print(f"{'build':10}{'bytes':>7}" + "".join(f"{n:>11}" for n in WORKLOADS))
    for label, image in builds:
        sim.IMAGE = os.path.abspath(image)
        empty = cycles("empty", b"\n")
        row = f"{label:10}{os.path.getsize(image):7}"
        for name, source in WORKLOADS.items():
            row += f"{(cycles(name, source) - empty) / HZ:9.2f} s"
        print(row, flush=True)


if __name__ == "__main__":
    main()
