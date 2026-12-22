# Long-term goals

Not current work. See CLAUDE.md for project rules.

## Self-hosting (rebuild the kernel on the C64)

Assumes optional hardware: REU, large drive (SD2IEC-class), fast IEC.
The base kernel must still boot on a stock C64 + 1541.

- Source files optional, loaded from disk with `include`.
- `arch/6502/asm.fs` (17 KB, host-style) exists; needs a
  C64-loadable version (`require`, wordlists, `X c@`).
- REU driver: detect, `stash`, `fetch`, `swap`. Build space,
  source cache, overlays live in the REU.
- Small on-target metacompiler for this one target. Avoid cross
  `interpret/compile:` and `field` (broken here); use `:`.
  Emit image to REU, then `bsave` as `.prg` ($07FF header).
- Proof: C64-built image == host-built `kernl-6502.fi`.
- Fast IEC: JiffyDOS protocol is open in practice (clean-room
  drive side in sd2iec firmware, believed GPL v2). Write the C64
  client from the protocol, not by copying code (GForth is
  GPLv3). Probe, fall back to plain KERNAL. Cycle-timed (badlines,
  blank screen). Needs real hardware to test. Do last.

## Overlays for large Forth programs (idea)

REU-backed overlays/paging for any big program, not only the
compiler.

## Known deviations from Forth 2012

- Include nesting is 3, not the standard's 8 (drive limit). Reasons
  and the reopen alternative are in the comment at `file-depth`,
  `arch/6502/mach.fs`. Line limits are documented there too.

## Next step

Process (agreed 2026-12-21): add the missing High words one source
file at a time, most useful file first. After each chunk: build, run
only the existing tests that cover the added words (in VICE), fix
failures at once (stop and ask if a fix spreads over more than one
other file), then report. Test only what we add or change; do not test
upstream words just to prove them. Assess every test for CPU, memory
and storage cost and report if unreasonable. Commit one chunk at a
time. Ask rather than assume; add no unrequested features.

Tests: `test/int-tester.fs` (integer `{ -> }` harness, CORE words only)
plus cases in `test/c64/loadtest.py`. `int-tester.fs` replaces
`ttester.fs` on this port (`ttester.fs` needs floating point support
and more, so loading it is not a goal). `coretest.fs` slices are built by
`coretest_slice()` in `loadtest.py`; add a case per section.

Chunks of the missing High words (SAVE-INPUT and RESTORE-INPUT are now Low), in order:

1. DONE `kernel-ec/main.fs`: `/ MOD /MOD */ */MOD` (floored aliases).
   Tested with coretest DIVIDE. Found and fixed `=` returning 257.
2. DONE `kernel-ec/quotes.fs`: `.( C" [COMPILE]` (colon defs; extend.fs is not in the build). Tested: loadtest cases dotparen, cquote, cquote100, bcompile.
3. DONE `kernel-ec/int.fs`: `WORD` and `SWORD`, copied from unused.fs minus new-input. Tested: loadtest cases word, wordq.
4. DONE `kernel-ec/basics.fs`: `ERASE` (`0 fill`, from hash.fs). Tested: loadtest cases erase, erase0.
5. DROPPED (now Low): `SAVE-INPUT RESTORE-INPUT`. A one-line version worked but was rejected as not useful; a real one needs file REFILL, SOURCE-ID and saved file positions. Revisit with chunk 9.
6. DONE `kernel-ec/comp.fs`: `MARKER` (own version, not marker.fs). Needed
   a `DOES>` fix first (JSR stub; prim.fs, int.fs, getdoers.fs, cross.fs).
   Tested: loadtest cases does*, value, marker*.
   Then removed `def#tib`, `body>`, `interpret/compile:` (broken cross-built
   `DOES>` children) and added `test/c64/check_image.py`.
7. DONE `kernel-ec/comp.fs`: `ACTION-OF`. Tested: loadtest case actionof.
8. DONE `kernel-ec/environ.fs`: `ENVIRONMENT?` (Forth 2012 queries only). Tested: loadtest case envq.
9. DONE `SOURCE-ID` (int.fs, c64io.fs) and `S\"` (quotes.fs). Tested: loadtest cases source*, esc*.

Other flag primitives (`<`, `u<`, ...) were not checked after the `=`
bug; worth a look when their tests come up.

Then: Medium word sets (space is tight, so likely loaded from
disk), REU words, overlay design. `history` waits for REU.

Parked items, not goals: `DEFERRED.md` (read only if asked).
