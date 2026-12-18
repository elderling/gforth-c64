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

python3 -c '
payload = open("kernl-6502.fi", "rb").read()
basic_stub = b"\x0b\x08\x0a\x00\x9e2065\x00\x00\x00"
with open("gforth-c64.prg", "wb") as out:
    out.write(b"\x01\x08" + basic_stub + payload)
print(f"Built gforth-c64.prg ({2 + 12 + len(payload)} bytes)")
'

if command -v c1541 >/dev/null 2>&1; then
    c1541 -format "gforth,01" d64 gforth-c64.d64 -write gforth-c64.prg gforth
    echo "Built gforth-c64.d64"
else
    echo "c1541 not found; skipped .d64 creation"
fi

