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
2026-12-22). File is done except the positioning group below.

The structure words are done (`include structure`, 2026-12-22), the
last of the small Medium words chosen then; `AT-XY KEY? MS` (`include
facility`) and `2VALUE DU<` (`include double`) too.

The small Tools words are done too (2026-12-22): `SYNONYM
TRAVERSE-WORDLIST NAME>INTERPRET NAME>COMPILE` (`include nametools`)
and `N>R NR> CS-PICK CS-ROLL` (`include stacktools`).

`SUBSTITUTE REPLACES UNESCAPE` are done (`include substitute`,
2026-12-22).

File words write `SEQ` files; only `BSAVE` makes `PRG` (2026-12-22).

**Next session: the kernel size pass** (chosen 2026-12-22; section at
the end). Start with measurement only.

After that, not yet ordered: the assembler (below), file positioning,
`FORGET`, `TIME&DATE`. Backburner until text editing is optimized:
`EKEY` and the `K-` constants, `EMIT?` (now Low).

### Assembler words: state at 2026-12-22

None of `CODE ;CODE ASSEMBLER` is on the C64 (`EDITOR` is rated with
them but needs an editor). Suggested order, not yet agreed:

1. `CODE END-CODE`, loaded from disk, instructions entered with `c,`.
   Tried by hand in the sim and it works: `header x reveal here 2 + ,`
   then the machine code, ending in a `JMP` to `Next` ($0834 in that
   build; take it from the kernel, do not hard-code it).
2. An assembler cut down from `arch/6502/asm.fs`, same postfix syntax,
   no disassembler or word lists. `asm.fs` as it stands needs
   `asm/numref.fs` and `asm/basic.fs`, `also assembler`, the cross
   forms `X c,` `X c@`, and about 1 KB or more of tables.
3. `;CODE`.
4. `ASSEMBLER`, only with Search-Order.

### File: state at 2026-12-22

Done (`include file`): `BIN READ-FILE FILE-STATUS DELETE-FILE
RENAME-FILE`. `CREATE-FILE` replaces an existing file (fixed).

  `INCLUDE-FILE` is built in: `INCLUDED` now opens and calls it.
- `REQUIRE REQUIRED`: deferred, Low (2026-12-22). Only `see-flow`
  depends on another library today. Revisit if several share one.
  If done: load from disk, with a `defer` hook in `included`, so no
  buffer is reserved unless used (a kernel buffer was rejected: RAM
  is precious). Files included before loading it would not be known;
  `marker` must forget the names.
- Not yet, not impossible (user, 2026-12-22): `R/W RESIZE-FILE
  FLUSH-FILE FILE-POSITION FILE-SIZE REPOSITION-FILE`. No read-only
  version of the position words. `SAVE-INPUT` waits on them. Sequential
  files cannot do them. The 1541's relative (`REL`) files can be read,
  written and positioned, so `R/W` and positioning might be done with
  them, but it is substantial work. From memory, untested: writing
  partway into a record wipes the rest of it, and zero bytes are
  padding (trailing zeros lost). `RESIZE-FILE FLUSH-FILE` on `REL` are
  unexamined. An REU file system could also support `R/W` later.
- No Forth convention names devices or file systems (Forth 2012 leaves
  filenames to the system); choose one when the REU work starts. An
  access mode a device cannot do returns an `ior` from `OPEN-FILE`.

### Search-Order: deferred to the self-hosting work (2026-12-22)

Deferred, not rejected. The belief that self-hosting needs it is
unchecked. When done: a small refactor adding kernel hooks, with the
words in a new `kernel-ec/` file loaded by `include` (not a build
option; root `search.fs` needs full GForth). 7 words, plus the
extensions `ALSO ONLY FORTH PREVIOUS ORDER`. Kernel changes needed:

- `find-name` (`kernel-ec/int.fs`) only searches `forth-wordlist`
- `reveal` (`kernel-ec/comp.fs`) only adds to `forth-wordlist`
- `marker` (`kernel-ec/comp.fs`) restores only that list
- `WORDS` and `SEE` assume one list

`(f83find)` takes the list as an input, so it can likely stay.

### Release conformance notes (suggested, not yet agreed)

A short `README.md` section using the Forth 2012 labels (section 5) and
documentation requirements (section 4), listing the `include` for each
disk word, caveats, rejected words and unverified (inherited) words.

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

## Kernel size pass (next session)

First chunk changes no kernel code: list each built-in word's size in
bytes (header included), check which ones the system itself uses, and
report candidates, largest first, for the user to choose. Then move one
group at a time, testing each (`loadtest.py --sim`; full VICE at the
end). Baseline: `kernl-6502.fi` is 21425 bytes; `here` after boot is
$5BB0.

Move words the system does not
use itself out of the built-in image, to load from disk. Double-Number
candidates, about 176 bytes with headers: `d- d2* d2/ m+` and `2rot`
(`kernel/prim.fs`), `2constant 2variable` (`kernel-ec/comp.fs`; these
need the most testing). Look for bigger savings across the whole kernel
at the same time. `d+ dnegate dabs d. d.r 2literal` are used by the
system and stay.
