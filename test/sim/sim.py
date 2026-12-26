#!/usr/bin/env python3
"""Run the C64 Forth image on llvm-mos's mos-sim.

    printf '2 3 + .\\n' | python3 test/sim/sim.py

    python3 test/sim/sim.py -f kernel-ec/tools.fs

Run ./c64.sh first. -f puts a host file on the read-only RAM disk,
under its name without ".fs". stdin is the keyboard, stdout the screen; the
simulator exits at end of input. Other options are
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

# Where each section of kernal.s goes. The dictionary may grow to
# $CFFF (arch/6502/mach.fs), so the shim sits at the top. The RAM
# disk ends where the shim starts and begins as high as its size
# allows: above $D000 if it fits (mos-sim is flat RAM, no I/O
# there). A big one reaches down into the dictionary's range. Its
# directory is at the top, out of reach, and the data below it is
# in the order given, so a test that grows that far overwrites the
# files it listed first: harmless once they have been loaded.
SECTIONS = {".text": 0xF800, ".kernal": 0xFFB7, ".vectors": 0xFFFC}
DISK_END = SECTIONS[".text"]
DISK_MIN = 0x9000   # a bigger disk than this leaves is an error
LINK = """SECTIONS {
  .text 0xF800 : { *(.text) }
  .bss : { *(.bss) }
  .kernal 0xFFB7 : { *(.kernal) }
  .vectors 0xFFFC : { *(.vectors) }
}"""


def tool(name, *args):
    subprocess.run([os.path.join(BIN, name), *args], check=True)


def block(addr, data):
    """mos-sim image block: address, size (little-endian), bytes."""
    return struct.pack("<HH", addr, len(data)) + data


def petscii(name):
    """A filename as the Forth passes it to SETNAM."""
    return bytes(c - 32 if 97 <= c <= 122 else c + 128 if 65 <= c <= 90
                 else c for c in name.encode("ascii"))


def ram_disk(files):
    """{name: bytes} in the layout described in kernal.s:
    (start address, directory address, bytes)."""
    data = b"".join(files.values())
    size = len(data) + sum(len(n) + 5 for n in files) + 1
    if size > DISK_END - DISK_MIN:
        raise ValueError(f"RAM disk too big: {size} bytes")
    start = at = DISK_END - size
    directory = b""
    for name, contents in files.items():
        directory += (bytes([len(name)]) + petscii(name)
                      + struct.pack("<HH", at, len(contents)))
        at += len(contents)
    return start, at, data + directory + b"\0"


def build(work, files=None):
    start, directory, disk = ram_disk(files or {})
    obj, elf, script, out = (os.path.join(work, n) for n in
                             ("kernal.o", "kernal.elf", "link.ld", "image"))
    with open(script, "w") as f:
        f.write(LINK)
    tool("llvm-mc", "-triple", "mos", "-filetype=obj",
         "--defsym", f"DISK={directory}",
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
        if addr == SECTIONS[".text"]:
            assert os.path.getsize(raw) < 0xFFB7 - addr - 256, "shim too big"
    image += block(start, disk)
    with open(out, "wb") as f:
        f.write(image)
    return out


def main():
    args, files = sys.argv[1:], {}
    while "-f" in args:
        i = args.index("-f")
        with open(args[i + 1], "rb") as f:
            name = os.path.basename(args[i + 1]).removesuffix(".fs")
            files[name] = f.read()
        del args[i:i + 2]
    with tempfile.TemporaryDirectory() as work:
        return subprocess.run([os.path.join(BIN, "mos-sim"),
                               *args, build(work, files)]).returncode


if __name__ == "__main__":
    sys.exit(main())
