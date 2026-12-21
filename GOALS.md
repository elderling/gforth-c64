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

Inventory done 2026-12-21 (tables in `inventory/`). Not tested
in VICE; `in_build` means only that the name is in the image.

1. Test some words marked present, in VICE.
2. Add the 17 missing High words: `/ MOD /MOD */ */MOD .(`
   `ACTION-OF C" ENVIRONMENT? ERASE MARKER RESTORE-INPUT`
   `SAVE-INPUT SOURCE-ID S\" WORD [COMPILE]`.
3. Review `test/` for coverage of the words we choose.

Then: Medium word sets (space is tight, so likely loaded from
disk), REU words, overlay design. `history` waits for REU.

Parked items, not goals: `DEFERRED.md` (read only if asked).
