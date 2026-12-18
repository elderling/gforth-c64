#!/usr/bin/env sh

rm -f kernl-6502.fi* gforth-c64.prg gforth-c64.d64
make kernl-6502.fi

python3 -c '
payload = open("kernl-6502.fi", "rb").read()
basic_stub = b"\x0b\x08\x0a\x00\x9e2065\x00\x00\x00"
with open("gforth-c64.prg", "wb") as out:
    out.write(b"\x01\x08" + basic_stub + payload)
print(f"Built gforth-c64.prg ({2 + 12 + len(payload)} bytes)")
'

c1541 -format "gforth,01" d64 gforth-c64.d64 -write gforth-c64.prg gforth

