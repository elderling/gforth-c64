# Someday-maybe

**Read this file only when the user asks for it.** Do not plan or
work on anything here otherwise. Not scheduled; re-assess before
doing or dropping.

### File positioning (moved here 2026-12-25)

`FILE-POSITION FILE-SIZE REPOSITION-FILE RESIZE-FILE FLUSH-FILE R/W`
are really inconvenient on Commodore drives. Sequential files cannot
do them; what was considered (`REL` files, an REU file system) is in
"File: state at 2026-12-22" below.

### More than 3 nested or open files (added 2026-12-25)

A 1541 holds 3 sequential files open. That limits `include` nesting
and, with it, the files a program holds open with `OPEN-FILE`. The
idea: at the limit, close the outermost file, and later reopen it by
name and skip the lines already read. Judged not worth about 1.6 KB
when evaluated (comment at `file-depth`, 2026-12-21).

**Re-assess against what has been added since**, as some of the cost
may now be paid for, or be paid for by later work (possible, not
shown; none of this is measured):

- `REQUIRE` keeps the name of every file loaded (`included-names`,
  `comp.fs`), so per-level name buffers may be unnecessary. Check:
  names are as typed, with no record of the device, and
  `INCLUDE-FILE` gets no name at all.
- The `include` line reader and end-of-file handling were reworked
  (`c64io.fs`), so the per-level state is not what was costed.
- RAM disk (`r:`) files use no drive channel, and `OPEN-FILE
  CLOSE-FILE READ-LINE` are deferred for it: a possible place to hook
  this as a loadable library, costing RAM only when wanted.
- File positioning, if done, might replace skipping lines
  (sequential files cannot seek).
- Libraries now `require` others (`disasm` loads `opcodes`, so it
  uses 2 of the 3 levels), which makes the limit easier to hit.

### Naming a device in a file name (parked 2026-12-25)

All disk names use the current device (`9 drive !`, `#9` in `dos`),
so `copy-file` cannot go from one device to another. Saving the RAM
disk to any one device works without it.

If needed: an optional suffix, `s" x.fs,9"`, the "default device
override" of the JiffyDOS interface (user manual v6.01). Digits
cannot be confused with the `,s,w` letters. Raw `dos` commands would
pass unchanged. Needed with it: a command channel per device (closing
channel 15 closes a 1541's files), and `copy-file` treating `x` and
`x,8` as the same file when 8 is current. Forth 2012 has no
convention. Parked because the user does not want names other Forths
would not understand, and nothing needs two devices yet.

### Search for number base bugs (added 2026-12-26)

`BASE` is global and mostly hex in kernel sources, so a number meant
as decimal can be read as hex without any error. One was found:
`128 DefaultValue file-line` in `arch/6502/mach.fs` built as 296
(fixed with `#128`). Search the kernel sources for other bare numbers
that were meant as decimal. No search has been done.

### Spreadsheet (added 2026-12-31)

A spreadsheet in Forth for the C64, perhaps shared with others.
Brainstorming only; the user is not yet sure of the user experience.

- Formulas are Forth, compiled once; keep the text for editing.
  Recompile all after `marker` when a formula changes.
- Restrict formulas with their own word list (`include order`);
  `catch` around compiling; check stack depth per cell. This isolates
  names, not memory.
- Optional: translate `=(A1+B1)*1.0825` to postfix. Recognize cell
  names by the not-found hook, not one dictionary word per cell.
- Manual calculate first (marker for stale results, a key to
  interrupt); automatic later.
- A one-byte type tag per cell (empty, number, text, formula, error),
  display format separate.
- Open: budgets (decimal) or science (trig, logs)? Which to give up
  last, portability or free math functions?
- Number format analysis: `FLOATING-POINT.md`.

## Editor text boxes (set aside 2027-01-01)

- Boxes drawn over the editor text (popups, menus). Not needed by the
  editor's first versions.
- Open then: may a box be erased by redrawing what was under it?
