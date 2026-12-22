#!/usr/bin/env python3
"""Run the C64 Forth image on llvm-mos's mos-sim.

    printf '2 3 + .\\n' | python3 test/sim/sim.py

Run ./c64.sh first. stdin is the keyboard, stdout the screen; the
simulator exits at end of input. Options after the script name are
passed to mos-sim (--cycles, --trace, --profile).
MOS_BIN overrides where the llvm-mos tools are.
"""
import os
import struct
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
IMAGE = os.path.join(HERE, "..", "..", "kernl-6502.fi")
BIN = os.environ.get("MOS_BIN", os.path.expanduser("~/bin/llvm-mos/bin"))

# Where each section of kernal.s goes. The image ends below $A000
# (arch/6502/mach.fs), so $C000 does not collide with it.
SECTIONS = {".text": 0xC000, ".kernal": 0xFFB7, ".vectors": 0xFFFC}
LINK = """SECTIONS {
  .text 0xC000 : { *(.text) }
  .bss : { *(.bss) }
  .kernal 0xFFB7 : { *(.kernal) }
  .vectors 0xFFFC : { *(.vectors) }
}"""


def tool(name, *args):
    subprocess.run([os.path.join(BIN, name), *args], check=True)


def block(addr, data):
    """mos-sim image block: address, size (little-endian), bytes."""
    return struct.pack("<HH", addr, len(data)) + data


def build(work):
    obj, elf, script, out = (os.path.join(work, n) for n in
                             ("kernal.o", "kernal.elf", "link.ld", "image"))
    with open(script, "w") as f:
        f.write(LINK)
    tool("llvm-mc", "-triple", "mos", "-filetype=obj",
         os.path.join(HERE, "kernal.s"), "-o", obj)
    tool("ld.lld", "-T", script, "-e", "reset", obj, "-o", elf)
    # The .fi is a .prg: two bytes of load address, then memory.
    with open(IMAGE, "rb") as f:
        prg = f.read()
    image = block(struct.unpack("<H", prg[:2])[0], prg[2:])
    for section, addr in SECTIONS.items():
        raw = os.path.join(work, section[1:] + ".bin")
        tool("llvm-objcopy", "-O", "binary", "--only-section=" + section,
             elf, raw)
        with open(raw, "rb") as f:
            image += block(addr, f.read())
    with open(out, "wb") as f:
        f.write(image)
    return out


def main():
    with tempfile.TemporaryDirectory() as work:
        return subprocess.run([os.path.join(BIN, "mos-sim"),
                               *sys.argv[1:], build(work)]).returncode


if __name__ == "__main__":
    sys.exit(main())
