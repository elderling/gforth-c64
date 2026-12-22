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

The missing High words are all in (2026-12-21). Now: the Medium word
sets, loaded from disk, not built in (decided 2026-12-22). Tools went
first: `.S ? DUMP WORDS` (`include tools`), `[IF] [ELSE] [THEN]
[DEFINED] [UNDEFINED]` (`include toolsext`), `SEE` (`include see`, plus
`include see-flow` for structures, 2026-12-22). String is done
(`include string`), and so is Double-Number (`include double`,
2026-12-22). Ask what comes next: File (9) or Search-Order (7).

Process (agreed 2026-12-21): add words one source file at a time, most
useful file first. After each chunk: build, run only the existing
tests that cover the added words (`loadtest.py --sim`; VICE before
trusting the build), fix failures at once (stop
and ask if a fix spreads over more than one other file), then report.
Do not commit unless asked: the user reads the code first.
Test only what we add or change; do not test upstream words just to
prove them. Assess every test for CPU, memory and storage cost and
report if unreasonable. Keep commits to one chunk each. Ask rather than
assume; add no unrequested features.

Tests: `test/int-tester.fs` (integer `{ -> }` harness, CORE words only)
plus cases in `test/c64/loadtest.py`. `int-tester.fs` replaces
`ttester.fs` on this port (`ttester.fs` needs floating point support
and more, so loading it is not a goal). `coretest.fs` slices are built by
`coretest_slice()` in `loadtest.py`; add a case per section.
The same cases run on `mos-sim` (`test/sim/`). A word that writes files
needs `CHKOUT` added to the shim first, or testing in VICE only.

`SAVE-INPUT RESTORE-INPUT` are Low: a one-line version was rejected as
not useful. A real one needs saved file positions (`REPOSITION-FILE`,
a Medium File word); `REFILL` and `SOURCE-ID` are now in place.

Other flag primitives (`<`, `u<`, ...) were not checked after the `=`
bug; worth a look when their tests come up.

Later: REU words, overlay design. `history` waits for REU.

Parked items, not goals: `DEFERRED.md` (read only if asked).

## Kernel size pass (last; after the word sets are in)

Wanted, not yet scheduled (2026-12-22). Move words the system does not
use itself out of the built-in image, to load from disk. Double-Number
candidates, about 176 bytes with headers: `d- d2* d2/ m+` and `2rot`
(`kernel/prim.fs`), `2constant 2variable` (`kernel-ec/comp.fs`; these
need the most testing). Look for bigger savings across the whole kernel
at the same time. `d+ dnegate dabs d. d.r 2literal` are used by the
system and stay.
