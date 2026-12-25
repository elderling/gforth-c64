#!/usr/bin/env bash
set -euo pipefail

if [ ! -f Makefile ]; then
    [ -f configure ] || ./autogen.sh
    ./configure
fi

rm -f kernl-6502.fi* gforth-c64.prg gforth-c64.d64

# Build the local host engine (./gforth) so ./preforth uses ./kernl64l.fi
# instead of falling back to the installed system gforth.fi.
make gforth kernl-6502.fi

cp kernl-6502.fi gforth-c64.prg

if command -v c1541 >/dev/null 2>&1; then
    c1541 -format "gforth,01" d64 gforth-c64.d64 -write gforth-c64.prg gforth \
        -write kernel-ec/tools.fs tools,s \
        -write kernel-ec/order.fs order,s \
        -write kernel-ec/toolsext.fs toolsext,s \
        -write kernel-ec/asm.fs asm,s \
        -write kernel-ec/opcodes.fs opcodes,s \
        -write kernel-ec/disasm.fs disasm,s \
        -write kernel-ec/string.fs string,s \
        -write kernel-ec/substitute.fs substitute,s \
        -write kernel-ec/double.fs double,s \
        -write kernel-ec/file.fs file,s \
        -write kernel-ec/facility.fs facility,s \
        -write kernel-ec/structure.fs structure,s \
        -write kernel-ec/nametools.fs nametools,s \
        -write kernel-ec/stacktools.fs stacktools,s \
        -write kernel-ec/see.fs see,s \
        -write kernel-ec/see-flow.fs see-flow,s \
        -write kernel-ec/reu.fs reu,s \
        -write kernel-ec/alloc.fs alloc,s \
        -write kernel-ec/reualloc.fs reualloc,s \
        -write kernel-ec/ramfs.fs ramfs,s \
        -write kernel-ec/ramdisk.fs ramdisk,s
    echo "Built gforth-c64.d64"
else
    echo "c1541 not found; skipped .d64 creation"
fi

