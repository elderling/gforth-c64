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
    libs=()
    while read -r word name path; do
        if [ "$word" = library-file ]; then
            libs+=(-write "$path" "$name,s")
        fi
    done < arch/6502/manifest.fs
    c1541 -format "gforth,01" d64 gforth-c64.d64 -write gforth-c64.prg gforth \
        "${libs[@]}"
    echo "Built gforth-c64.d64"
else
    echo "c1541 not found; skipped .d64 creation"
fi

