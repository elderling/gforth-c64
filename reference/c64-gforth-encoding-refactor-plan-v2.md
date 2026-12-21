# Plan v2: raw file I/O, ASCII console

Supersedes `c64-gforth-encoding-refactor-plan.md` (kept for reference).
Authority: Forth 2012, unless unreasonable for a 1 MHz 6510.
Rule: Forth conventions first; where Forth is silent,
Linux conventions. Files: lines end with LF ($0A);
CRLF is not specially handled (CR is plain data).
`write-line` appends LF. Console newline: `emit` still
maps LF to the PETSCII CR the screen needs.

## Findings in current code

- `read-line` (`kernel-ec/c64io.fs`) translates: folds
  $41-$5A to lowercase, and at EOF drops bytes outside
  32-126. Nonstandard.
- `write-file` maps 10 -> 13. Nonstandard.
- `emit`/`key` are plain colon words over `(emit)`/
  `(key)` (`arch/6502/softuart.fs`); not vectored.
  `a-out`/`a-in` do the ASCII<->PETSCII mapping.
- `defer`/`is` work in `kernel-ec` (used for `catch`,
  `throw` in `basics.fs`). Only the `interpret/compile:`
  and `field` words are the broken ones; we use neither.
- `type` is in `kernel-ec/io.fs`, built on `emit`.
- Lowercase mode is not set on boot.
- `key?` is a stub returning true.

## KERNAL routines involved

| Routine | Addr | Use here |
|---|---|---|
| CHROUT | $FFD2 | One byte to the current output device: screen by default, a file after CHKOUT. |
| CHRIN | $FFCF | One byte from the current input device. From the keyboard it waits for RETURN (screen editor). From a file it gives the next byte. Used for `read-file`/`read-line`. |
| GETIN | $FFE4 | One byte from the keyboard, no wait: 0 if none. Used for `key`. |
| READST | $FFB7 | Status; bit 6 ($40) is EOF. |
| SETNAM | $FFBD | Filename; needs PETSCII. |
| CHKIN/CHKOUT/CLRCHN | $FFC6/$FFC9/$FFCC | Select/deselect file channel. |

The KERNAL itself never translates; PETSCII is what
the screen, keyboard and DOS speak.

## Phase 1: raw files

1. `read-line`: store every byte from CHRIN unchanged.
   Terminator is LF only, not stored. No dropping, no
   case folding. EOF with 0 bytes: `0 false 0`. EOF
   after bytes: `u2 true 0`, then `0 false 0`.
2. `write-file`: write bytes unchanged (remove 10->13).
   `write-line`: `write-file`, then one LF.
3. `read-file`/`write-file`: verify no translation.
4. `include-file`: STATE kept across lines; saves and
   restores source-id, buffer and `>in` on normal exit
   and on `throw`. Check first; fix only if broken.

## Phase 2: console

1. Primitives (no mapping): `raw-emit` (CHROUT),
   `raw-key` (GETIN, waits until nonzero).
2. `ascii-emit`, `ascii-key`: the mapping now in
   `a-out`/`a-in`, extended per Phase 3.
3. `emit`, `key` become `defer`. `type` and `accept`
   already call them. Check the include order so the
   defers exist before `io.fs`/`saccept.fs`.
4. `ascii-mode` and `petscii-mode` set both vectors.
   Boot in ascii mode.
5. Boot: select lowercase charset (emit $0E, or set
   `$D018` bit 1). Not yet implemented.

## Phase 3: mapping tables

Console only. Files never use these.

Decisions: only ASCII and its substitutes are mapped.
Bytes >= $80 pass through both ways. Directly typed
$5C, $5E, $5F keep working; chords are aliases.
Verify by KERNAL/CHROUT bytes, never screen RAM
(screen codes differ from PETSCII).

ASCII -> PETSCII (`ascii-emit`), shifted (upper/lower) set:
- a-z $61-$7A -> $41-$5A
- A-Z $41-$5A -> $C1-$DA
- 8 (BS) -> $9D (cursor left); keep current behavior
- { $7B -> $B3, } $7D -> $AB, ~ $7E -> $B1,
  ` $60 -> $AD, | $7C -> $A5
- \ $5C, ^ $5E, _ $5F unchanged (show as pound,
  up arrow, left arrow on stock font)
- everything else unchanged

PETSCII -> ASCII (`ascii-key`):
- $41-$5A -> $61-$7A, $C1-$DA -> $41-$5A
- $14 (DEL) -> 8; keep current behavior
- GEOS 2.0 chords (aliases; codes to be read off VICE):
  C= + - _ ; C= + up-arrow-key |; C= + * ~;
  C= + [ {; C= + ] }; C= + / \; C= + @ `
  (up-arrow key alone gives ^ as before)
- others unchanged

Helpers:
- `>petscii ( c-addr u -- )` and `>ascii ( c-addr u -- )`
  translate in place. `>petscii` for filenames and
  DOS commands; `>ascii` for DOS status/directory text.
- Use a 256-byte table only if range code is too slow.

## Phase 4: filenames and DOS

- `>petscii-name` copies into `fname-buf` (caller's
  string untouched) and translates. Make it share the
  Phase 3 mapping (it handles a-z only today).
- Review `c64dos.fs` for the same.

## Verification (VICE, memory dumps)

1. Write bytes $00-$FF and `\ _ ^`, read back with
   `read-line`/`read-file`; compare byte for byte.
2. `include` a file with `\` comments, `( )` across
   lines, `test_word_1`, multi-line `:`.
3. `S" test_file.fs" included`: file found; literal
   unchanged.
4. `ascii-mode`: `Hello_World \ test` readable.
   `petscii-mode`: `147 emit` clears, `5 emit` white.

## Open questions

(resolved, see Phase 3) 1. `{ } | ~` and backtick have no glyph in the stock
   font. Pass them through (they show as graphics), or
   map to a visible stand-in? Pass-through keeps
   ascii-emit lossless. (Recommended.)
2. Keep `ekey`? It is a Forth 2012 facility word: like
   `key` but may return non-character events (function
   keys, cursors). On the C64 GETIN already returns
   those as codes ($85 = F1, $11 = cursor down), so
   `ekey` would be raw-key. Optional; skipped unless
   you want it.
3. `P"` / `SCR"` and lookup tables were in v1 but are
   not needed for the goals above. Drop? Note `SCR"`
   would be screen codes, which differ from PETSCII.
4. `key?` stays a stub (GETIN cannot peek). Leave?
