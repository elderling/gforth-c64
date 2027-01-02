# Long-term goals

Not current work. See CLAUDE.md for project rules.

## Backlog order (set by the user 2026-12-31)

1. **Source editing** (next section). Next up: discussing tradeoffs.
2. Everything else, unordered: self-hosting stages 8 and 9
   (`SELF-HOSTING.md`), REU blocks and overlays, saved dictionary,
   speed candidates, conformance notes.
3. **Floating point: lowest priority.**

## Source editing (goal, noted 2026-12-26)

Acquire a standard, flexible mechanism for manipulating Forth
source files. Nothing is chosen yet: porting an editor or writing
our own are both open.

Looked at, nothing decided (2026-12-26):

- Candidates: durexForth `v` (vi keys, C64, MIT,
  `../durexforth/forth/v.fs`; assumes lines of 39 columns or less
  and one continuous buffer); Fed (ported, untested).
- Rejected (2026-12-31): `benhoyt/fe`. Too big, uncomfortable
  key bindings, depends on host shared libraries.
- Fed hazard (from reading the code, not run): `rr-file` reads 80
  characters a line, so a longer line is split in two. Deleted
  lines are not reclaimed.
- User's storage idea: length-prefixed lines in one reserved
  block, a pointer array, compaction when full. Proposed changes:
  text and index grow toward each other; 16-bit line numbers;
  blank line = pointer 0; never rewrite a line in place; compact in
  one pass by swapping each record's first two bytes with its index
  entry (top bit marks live, lengths under 128).
- Any buffer editor needs code `cmove>` (the colon one takes about
  4200 cycles a byte).
- Large files: split them and `include` the parts. Editing a window
  of a file was rejected (no seek). REU storage could come later.
- Blocks: not for these sources (about 436 blocks, 389 lines over
  64 columns, and the build reads text files).

### Editor design so far (discussed 2026-12-31, no code yet)

`cmove>` is a code word (2026-12-31), which the editor needs to
insert (line buffer, line array).

Decided:

- Write our own editor. Borrow sections of durexForth `v` as
  needed, keeping its MIT copyright and permission notice
  (`../durexforth/LICENSE.txt`) with the borrowed code.
- Model Vim: commands and default behaviour for whatever we
  implement. Record each exception and its reason.
- Long lines: wrap first. Keep text-position-to-screen mapping in
  one place so `nowrap` can be added.
- Several files open at once.
- Undo reverses the last action, whatever it was.
- Two use cases, which may get different designs. Kernel work may
  require an REU; ordinary Forth use may not. Whether that means
  one editor or two is open.

`Esc` (compromise needed, the C64 has no such key):

- Vim also accepts `CTRL-C` (and `CTRL-[`) to leave insert mode.
  The KERNAL key tables give code 3 for both `CTRL-C` and RUN/STOP,
  and `ascii-key` passes it through (read, not run in an editor).
  RUN/STOP also stops KERNAL disk transfers; `CTRL-C` does not.
- durexForth `v` uses the left-arrow key, but `ascii-key` gives `_`
  for it, the same as `C= -`.

Other likely exceptions: `u` as a single-level toggle (classic vi)
rather than Vim's many levels; a small set of `:` commands; a
compile command that saves first (`include` reads the disk, not the
editor's memory). `{ } | ~` and backquote are typed with `C=`
chords (`arch/6502/softuart.fs`).

Leaning, not decided:

- Edit the current line in a line buffer, so typing speed does not
  depend on the storage scheme.
- Store text as a **line array** (array of pointers to lines) with
  append-only records and compaction. An undo record is then "at
  line n, k new lines replaced these old pointers".
- A line-level storage interface (get, replace, insert, delete,
  load, save), one library per scheme, so REU and non-REU versions
  can share the editor.

Storage schemes considered:

| Scheme | For | Against |
|---|---|---|
| Flat buffer | smallest, simplest; fast with REU copies | insert shifts the rest |
| Gap buffer | cheap edits in one place | long jumps move much text |
| Line array | instant line jump, cheap undo | 2-3 bytes a line, compaction |
| Linked lines | cheap insert and delete | walking to line n |
| Fixed-width lines | trivial arithmetic | wasted RAM, capped length |
| Paged chunks | edit disturbs one page; suits REU | split and merge code |
| Piece table | deep undo, original untouched | line lookup, table grows |

Open:

- How several files share memory without an REU: all in memory, one
  at a time, or a hybrid.
- Whether an REU version keeps its text across kernel builds (it
  needs its own REU region).
- Largest file to edit, against dictionary RAM left after loading.
- Built as a disk library that can be forgotten, or a separate
  program like Fed?
- What the edit, `include`, fix loop should feel like.

### Pick up here (discussed 2026-12-31, after `cmove>`)

**Decided (2027-01-01): current buffer**, not a buffer argument on
every word. Only the top level ("go to file") switches it for good;
other code borrows it through a word that restores it even on error
(sketch, not tested):

```forth
variable tx-current
: with-buffer ( i*x xt buf -- j*x )
   tx-current @ >r  tx-current !  catch  r> tx-current !  throw ;
\ use:  ['] tx-lines  b with-buffer
```

Also decided (2027-01-01):

- Look-alike graphics are enough for `{ | } ~`.
- Syntax highlighting is probably wanted eventually. Leaning: a
  separate "colour n cells" driver word added then, so nothing is paid
  now.
- Tabs must be handled well. Proposed: keep the tab byte in the text;
  only the view expands it, to multiples of 8 (Vim's default); the
  driver never receives one. The interpreter already treats a tab as
  white space (`(parse-white)`).
- Text boxes are on the someday list (`SOMEDAY.md`).

### User extension in Forth (wanted 2027-01-01, assessed, no code)

The user extends the editor with their own Forth words, for macros and
labour-intensive edits. Speed is not a goal for it.

- A `:` line is run by `evaluate` inside `catch`; editor commands are
  ordinary words. Words can also be defined in a file and `include`d.
- Commands and macros use the same text and cursor words, so those are
  a public interface.
- One typed command is one undo step, however many edits it makes:
  undo records are grouped, and compaction keeps the lines they hold.
- The screen is redrawn after a command (a macro may print).
- Editor names such as `w` and `q` want their own word list
  (`include order`).
- A bad macro can crash the system and lose unsaved text (stack checks
  are a deliberate omission).

**Priority of the user:** clean abstractions, and *optimizable* more
than optimized. Explain Forth idioms as they come up.

Proposed layers (the user likes the direction):

```
editor core    buffers, commands, undo; knows nothing of screens
view           text position <-> cell; wrap now, nowrap later
windows        rectangles, status line; scroll a rectangle
screen driver  per machine (c64, later 80-column PET); only code that
               knows screen addresses and character codes
```

- Driver, in columns and rows, never addresses: `cols rows`, put n
  ASCII characters (new ML), blank n cells (new ML; `fill` is
  Forth), copy a run (`cmove`, `cmove>`), invert a cell. It can
  point at a RAM buffer for simulator tests. Colour is set once and
  left out of the interface.
- Redraw: the core reports what changed, the view redraws dirty
  rows and moves rows to scroll. Keep the first dirty column per
  screen row, and skip drawing while keys wait. No compare with the
  screen, no shadow copy. No Forth per-character loops (`scan` is
  about 0.9 ms a character).

Text interface sketch, lines numbered from 0, on the current buffer:

```forth
tx-new     ( -- buf )      tx-use ( buf -- )      tx-close ( buf -- )
tx-lines   ( -- n )
tx-get     ( c-addr u1 n -- u2 )    \ copy line n; throws if too long
tx-insert  ( c-addr u n -- )       \ before line n
tx-replace ( c-addr u n -- )
tx-delete  ( n -- )
tx-load    ( c-addr u -- ior )     \ filename
tx-save    ( c-addr u -- ior )
```

- Allocation is hidden: one block claimed with `allot`, managed
  inside. A full block makes `tx-insert` and `tx-replace` `throw`,
  text unchanged.

**Resume here (2027-01-01): waiting for the user's go-ahead to write
the text layer.** Proposed scope: a disk library with `tx-new tx-use
tx-close tx-lines tx-get tx-insert tx-replace tx-delete tx-load
tx-save`, shared pool, compaction included. Later: undo, screen, tabs.
Test in the simulator; `tx-save` needs VICE (the simulator cannot write
files).

Proposed order (not yet confirmed): agree the interface; simplest
version with load and save, tested in the simulator; read-only viewer
(driver, wrap, scroll); editing, then undo. Later: open at the line
where `include` failed.

Also decided (2027-01-01): longest line 255, refuse to load a longer
one; all buffers share one pool.

Compaction (user's approach, 2027-01-01): one-byte length, no live
flag. The live records are those an index entry points to; visit them
in address order, slide each down and repoint its entry. This replaces
the top-bit swap above, which limits lines to 127. The sort must keep
track of which entry owns each address (all buffers and undo), and
needs scratch memory while the pool is full. One option: a small fixed
array holding the entries for the next lowest addresses, refilled in
several passes. Time is not measured.

Scratch area (2027-01-01): the editor reserves one general work area,
which compaction also uses. It is private to the editor, and only for
jobs that start and finish without adding or replacing text, since
`tx-insert` and `tx-replace` may compact and overwrite it. Suits screen
redraw, the status line, saving. Not loading, the line being typed, the
`:` line, or user macros. Size not decided (256 bytes would hold a full
line or 128 compaction entries).

Decided (2027-01-01): the caller supplies the memory for a line, as
with `read-line` (`tx-get`, which replaces `tx-line`). The four layers
are a guide to where code goes; build no generality before something
needs it.

Still unanswered:

- The two ML screen words in the kernel (guess: about 100 bytes;
  Claude leans to this) or in a disk library that needs `asm`.
- Key or command to reach the `:` line, and how far `:` lines follow
  Vim syntax (a range such as `:5,9d` is not Forth).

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
- `Alias` differs: in `cross.fs` it makes a deferred word, on the
  C64 a true second name. Make them match then (change `cross.fs`):
  `A! A, cfalign cfaligned TO AValue compile-only const
  >code-address code-address!` only need a second name. First turn
  the hooks into explicit `Defer` and `IS`: `compiler-notfound1
  interpreter-notfound1`, and probably `parse-name` (inferred).
  Decided 2026-12-25: not worth changing the build before then.
- Fast IEC: JiffyDOS protocol is open in practice (clean-room
  drive side in sd2iec firmware, believed GPL v2). Write the C64
  client from the protocol, not by copying code (GForth is
  GPLv3). Probe, fall back to plain KERNAL. Cycle-timed (badlines,
  blank screen). Needs real hardware to test. Do last.

## Overlays for large Forth programs (idea)

REU-backed overlays/paging for any big program, not only the
compiler.

## Saved dictionary (idea, noted 2026-12-23)

Compile once, save the new part of the dictionary (with the pointers
that describe it) to the REU or disk, and copy it back later instead of
`include`. Gforth's convention is `savesystem`. A save is a cache: it
is only good for the same kernel build at the same address.

Why: a RAM disk does not make loading much faster. Measured in VICE,
`include string` (1.8 KB, 55 lines) takes 6.5 s from drive or RAM disk;
reading its lines from the RAM disk is 2.8 s of that (Forth code in
`ram-read-line`), and the rest is mostly compiling (by subtraction).

Next, if agreed: sketch the design, then try it with `string` and
measure.

## Hidden RAM above `$A000` (done 2026-12-23)

BASIC ROM is switched out at boot, so the dictionary runs to `$CFFF`
(12 KB more). Reasons and limits: `c64-cold` in `arch/6502/prim.fs` and
`kernel-size` in `arch/6502/mach.fs`.
Still unused: the RAM under I/O and the KERNAL (`$D000`-`$FFFF`).

## Floating point (lowest priority, set 2026-12-31)

Not scheduled. Plan and analysis: `FLOATING-POINT.md`. Two routes:

- **BASIC ROM routines:** almost no RAM cost. They continue into the
  KERNAL ROM (about `$E000`-`$E4FF`). Their zero page work area is in
  the data stack's path (`arch/6502/zero.fs`).
- **Forth library:** costs dictionary RAM; loaded from disk it costs
  nothing until included. Algorithms could be borrowed from C (SDCC's
  float routines look closest in size; license travels with a
  translation; not checked).

To follow up:

- https://github.com/lnmaurer/amforth-float (not read; check license)
- https://theforth.net/package/sfp (Hohl; MIT; decimal; no trig; the
  16-bit versions are Forth-83)

## Known deviations from Forth 2012

- Include nesting is 3, not the standard's 8 (drive limit). Reasons
  and the reopen alternative are in the comment at `file-depth`,
  `arch/6502/mach.fs`. Line limits are documented there too.
  Revisit: listed in `SOMEDAY.md`.
- `QUIT` inside `EVALUATE` or `INCLUDE` is `-56 THROW`: a program's
  `CATCH` can stop it and the data stack is not kept (`quit` in
  `kernel-ec/int.fs`).

## Next step

**Queue (set by the user 2026-12-25).** Everything else below stays
unordered.

1. **Kernel review** (section at the end). Done: the map
   (`KERNEL-MAP.md`) and area 1, start-up and the interpreter
   (`kernel-review/`); areas 3 (errors), 2 (compiler) and 4 (colon words).
   Area 4's oddities are settled (2026-12-25). Areas 5 and 6
   closed without a review (2026-12-25): the review is finished.

`ASSEMBLER` is done (2026-12-25): the mnemonics have their own
word list (`asm-list`, `opcodes.fs`), `include asm` loads
`order`, `CODE ;CODE END-CODE` switch the search order, and the
kernel `MARKER` prunes every list. A library still cannot be
loaded while the current list is one that is not searched.

`SEE` shows `code` words as machine code (2026-12-25) and
loads `disasm` itself; how it finds the end is in `see.fs`.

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

REU steps 1 to 3 are done (transfer, allocator, RAM disk). Blocks are
backlog (decided 2026-12-23). The assembler
steps 1 to 4 are done, including `;CODE` ("Assembler words"
below). Also open, unordered: the saved dictionary (section above;
proposed, sketch first) and overlays.

File positioning is someday-maybe (`SOMEDAY.md`).

Left out on purpose (2026-12-25), not waiting:
- `FORGET`: obsolescent in Forth 2012; `MARKER` does the job, and
  self-hosting does not need it.
- `TIME&DATE`: a stock C64's clock keeps no date and loses the time
  at power-off.
- `EDITOR`: only selects a word list of editor commands. Editing is
  done by Fed (`../Fed/fed64.fs`), which is a program. Backburner until text editing is optimized:
`EKEY` and the `K-` constants, `EMIT?` (now Low).

Speed candidates: see "Potential 6502 machine code optimizations".

### Done: two Forth speedups in `include` (2026-12-24)

`eof?` reads one byte per file number, and `inc-buf` reads a kept
address (reasons at the code, `kernel-ec/c64io.fs`). In the simulator
(no disk time) `bench.py` loads are 10-13% faster for `string`,
`double` and `structure`; 36 bytes more image. Next largest costs in
`prof.py`: `disk-read-line`'s own steps and `k-line`.

### REU support (in progress)

Load from disk; the base kernel must still boot and run without an REU.
One chunk at a time, each usable and tested before the next.

1. Transfer and detect (`include reu`): detect the REU and its size;
   `reu-stash reu-fetch reu-swap` between a C64 address and an REU
   address (not bare `swap`, which would hide Forth's). Try
   high-level Forth (`c!` to `$DF00`-`$DF0A`) first; DMA does the
   copying, so assembler should not be needed.
2. Space allocator: who owns which part of the REU, before
   anything else stores there. Design below.
3. RAM disk (done 2026-12-23, `include ramdisk`): names starting
   `r:` work with the File words and `INCLUDED`. Design and limits
   are commented in `kernel-ec/ramfs.fs` and `ramdisk.fs`. Not done:
   file positioning, `R/W`, appending to an older file.
4. Blocks (backlog): historical; files cover the need. Notes below.
5. Overlays (idea below). Last: needs a fixed slot or another answer
   to an overlay replacing its caller.

Part 1 done 2026-12-23 (`kernel-ec/reu.fs`, 422 bytes of dictionary;
VICE runs at 128 KB to 16 MB). As built:

- `( c-addr ud-reu u -- )`: the REU address is a double (bank is the
  high cell). Same stack layout as a separate bank cell, and `d+ m+
  um*` are already in the kernel.
- `reu-banks ( -- n )`: 64 KB banks, 0 = no REU. Size detection
  restores what it overwrites.
- `u` = 0 copies nothing (the hardware would move 64 KB).
- Document the 512 KB wrap, do not split transfers in code.

Hardware facts, from VICE 3.10 `reu.c`:

- The REU address carries across 64 KB banks but wraps within its
  512 KB segment (1700: wraps at 128 KB). Buffers aligned to their own
  size (256 B, 1 KB) never cross it.
- Missing memory ignores writes and reads back the last value
  transferred, so detection must transfer a different value before
  reading back.
- The C64 address wraps at `$FFFF`; `$DF06` reads with the top 5 bits
  set.

Testing: `mos-sim` does not model the REU, so these cases are VICE only
(`VICE_ONLY`), with VICE's REU switched on.

### REU step 2: space allocator (done 2026-12-23)

Three layers. Consumers know nothing about how the REU works.

- Allocator: its own file with no REU words. Numbered 1 KB
  units, 0 up to a limit it is given. One region set at a time.
- REU layer (thin): limit from `reu-banks`; loads the directory
  at startup, stores it after a change; turns a unit number
  into an REU address.
- Consumers: ask for n units, get a starting unit.

Two kinds of region, growing toward each other; a claim that
would run into the other end fails:

- Stable (blocks, RAM disk): claimed by name, from the bottom.
  Name, start and size are kept in a directory in the REU.
  Claiming an existing name returns the same region; with a
  different size it is an error.
- Scratch (overlays, build space): no name, from the top.
  Known only in C64 RAM, so a reset discards them.

The directory is a buffer in C64 RAM to the allocator. It has a
signature and checksum (power-on contents are garbage) and must
avoid the first byte of each bank, which `reu-banks` overwrites
while sizing. To start: format only, no deleting one region;
short fixed-length names. Measure the dictionary cost and report
it.

Recovers from: reset, then `include reu`. Not from: power off,
a half-finished write, data still in a C64 buffer. Another
program's use of the REU is noticed only if it hit the directory.

Testing: the allocator can run in `mos-sim` with a pretend limit
and buffer (clear its variables, keep the buffer, to mimic a
reset). Only the REU layer needs VICE.

Done 2026-12-23 (`kernel-ec/alloc.fs`, `reualloc.fs`;
`include reualloc`, which includes `reu` itself). As built:

- Only one directory entry is held in C64 RAM (chosen for RAM
  over speed). Up to 84 regions, names of 1 to 8 bytes.
- `region ( n c-addr u -- unit )`, `scratch ( n -- unit )`,
  `unit>reu ( unit -- ud-reu )`, `alloc-format`. No Forth
  convention names these.
- A directory that fails its check is formatted silently.
- A reset during a new claim loses only that claim.
- 884 bytes for `alloc`; a whole-directory-in-RAM version was
  968 bytes, limited to 8 regions, about 15% faster at
  finding a region. With 84 regions a lookup takes about 1 s
  and claiming all of them about 47 s.

Notes for blocks (step 4, backlog):

- One unit is one block, with one or two 1 KB buffers in C64 RAM. A number outside the region: throw -35.
- Gforth's `blocks.fs` is file-backed, needs host libraries and
  defaults to 32 buffers (only skimmed). Expect a small version
  with one or two buffers.
- `LOAD`/`THRU` need `BLK` as an input source; `kernel-ec/` has
  none.
- Reach storage through one "read block" and one "write block"
  word, so disk can replace or back up the REU later. Until
  then blocks do not survive power off.

### Assembler words: state at 2026-12-22

None of `CODE ;CODE ASSEMBLER` is on the C64 (`EDITOR` is rated with
them but needs an editor). **Chosen as the next work 2026-12-24**, for
writing and examining `code` words on the C64 (more useful to the user
than speeding up particular kernel words). Order:

1. **Done 2026-12-25** (`include asm`, `kernel-ec/asm.fs`; `next,`
   reads Next's address out of the primitive `noop`). Plan was:
   `CODE END-CODE`, loaded from disk, instructions
   entered with `c,`. Tried by hand in the sim and it works:
   `header x reveal here 2 + ,` then the machine code, ending in a
   `JMP` to `Next` ($0834 in that build; take it from the kernel, do
   not hard-code it; how the kernel hands it over is to be decided).
   Machine code must preserve `X`, the data stack pointer.
2. **Done 2026-12-25.** All NMOS instructions; branches only as
   structured words (user's choice: no branch mnemonics, no labels).
   Its own 3-byte-per-mnemonic encoding, not `ASMTAB`; 1886 bytes of
   dictionary with step 1. Plan was: an assembler cut down from `arch/6502/asm.fs`, same postfix
   syntax, no disassembler or word lists, added to
   `kernel-ec/asm.fs` (`include asm`). Notes for starting
   (2026-12-25):
   - `asm.fs` as it stands needs `asm/numref.fs` and `asm/basic.fs`,
     `also assembler`, and the cross forms `X c,` `X c@`. Its
     assembler part is lines 230-376: one-byte instructions,
     addressing words (`#. ,X ,Y X) )Y ). A.`), branches, `JMP,`
     `JSR,`, and `FOPC` with the 512-byte `ASMTAB` (also used by its
     disassembler). The 6510 needs none of the 65C02 entries, so a
     smaller table may do; compare byte costs.
   - `next,` exists. `BOT-` (offset of the top of stack, 0) does not
     on the C64; the kernel sources write `BOT- ,X`.
   - With no Search-Order, every name goes in the one dictionary:
     check for clashes.
   - To decide with the user: how branches name their target.
     `asm.fs` takes an address; the kernel sources use cross-only
     labels (`1 $`); Forth assemblers usually offer `IF,` `UNTIL,`
     and the like.
   - The sim RAM disk holds ~14 KB, so watch the source size.
3. **Done 2026-12-25.** The disassembler: `include disasm`,
   `disasm ( addr u -- )`. Opcode data shared in
   `kernel-ec/opcodes.fs`. About 2.1 KB with `opcodes`; with `asm`
   as well, 3.4 KB. About 0.2 s an instruction (up to 0.5 s) at
   1 MHz with the plain word list search, so no cache.
   `SEE` of code words: done 2026-12-25 (`see-code` in
   `kernel-ec/see.fs`).
4. **Done 2026-12-25.** `;CODE` in `kernel-ec/asm.fs`, with the
   constant `w` (read out of `docon:`). 62 bytes.
5. **Done 2026-12-25.** `ASSEMBLER` (see "Next step").

### File: state at 2026-12-22

Done (`include file`): `BIN READ-FILE FILE-STATUS DELETE-FILE
RENAME-FILE`. `CREATE-FILE` replaces an existing file (fixed).

  `INCLUDE-FILE` is built in: `INCLUDED` now opens and calls it.
- `REQUIRE REQUIRED INCLUDED?`: done (2026-12-25), built in, 188
  bytes, plus the name of each file loaded. Built in so that no
  library has to be loaded first. Libraries use `require` for what
  they depend on.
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

### Search-Order: done (2026-12-25)

`include order` (`kernel-ec/order.fs`): the Search and Search-Ext
words, and its own `MARKER`. The kernel has the hooks (138 bytes):
`find-name` is deferred, and `current context wordlists` are in
`int.fs`. The library is 882 bytes. Once loaded, a name not found
in the first list costs more: 200 numbers took 4.14 s against
3.37 s with one list, and 0.38 s more for each further list (sim).
The loop in `order-find` has not been tuned.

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

Overlay design follows the REU steps above. `history` waits for REU.

Parked items, not goals: `DEFERRED.md` (read only if asked).

## Potential 6502 machine code optimizations (a later phase)

The one list of candidates; add new ones here. None is chosen. Cycle
counts are from the simulator, for one use with loop overhead removed
(measured 2026-12-25 unless dated otherwise). For scale: `1+` (code)
is 75, `swap` (code) 104, one `loop` step 291. RAM cost of a code
version, and how often programs use each word, are not measured.

A colon word is replaced by putting a code word of the same name in
`arch/6502/prim.fs`; nothing else changes, so it can be undone.

### Kernel words that are colon words now

| Word | Cycles | Why it costs, or what else gains |
|---|---|---|
| `(+loop)` (`+loop`) | 4040 a step | start here: `cmove>` and `move` gain too |
| `cmove>` | about 4200 a byte | uses `-1 +loop`; `cmove` (code) is 23. An upward `move` uses it |
| `lshift`, `rshift` | 5250 to shift 8 bits | one `2*` a bit (`rshift`: not measured) |
| `/`, `mod`, `/mod`, `*/`, `*/mod` | `/` 3345 | several colon levels (`um/mod` is code) |
| `2over` | 2000 | two `pick` |
| `max`, `min` | `max` 1000 | built on `<` |
| `compare` | about 860 a byte | its inner word `-text` is a `?do` loop |
| `pick` | 820 | |
| `*` | 760 | `um* drop` |
| `<`, `>` | `<` 590 | `>` not measured |
| `negate`, `within` | 500 | `negate` is `invert 1+`; `invert` 320 |
| `cells`, `2*` | `cells` 430 | two colon levels to `dup +` |
| `fill` | 360 a byte | |
| `nip`, `tuck`, `?dup` | 210 to 280 | |
| `/string` | not measured | uses `tuck` |
| `scan`, `skip` | `scan` 0.9 to 1.5 ms a character | thought to matter little for loading |

### Longer jobs (where time was seen to go)

- Number conversion (2026-12-24): about 9 ms a number plus 5 ms a
  digit, all colon words (`um*` is code). `1234 .` takes about 41 ms,
  mostly digit extraction.
- `include`, per line: after the 2026-12-24 speedups the largest costs
  in `prof.py` are `disk-read-line`'s own steps and `k-line` (already
  code).
- `ram-read-line` (`kernel-ec/ramfs.fs`): 2.8 s of a 6.5 s
  `include string` in VICE. Its `find-nl` is a Forth loop.
- `order-find` (`kernel-ec/order.fs`): the loop has not been tuned
  (timings under "Search-Order").

## Kernel review (after REU support)

The aim is to understand why the kernel is put together as it is, so as
to decide what belongs in the base image. It is not a byte-shaving pass.
What depends on a word today is one input, not the test: long-term goals,
short-term goals and room to change our minds count too. Something that
looks unused may support what we later want to add back. "Leave it where
it is" is a good outcome, and nothing has to move.

First, a map: what each file in the `kernel-ec/main.fs` include list is
responsible for, and how they depend on each other. The user chooses
where to look first. **Done 2026-12-25:** `KERNEL-MAP.md`.

Then one area at a time:

1. What it does, and the mental model or abstraction behind it.
2. Why the developers likely did it that way (source comments, git
   history, the Gforth manual, `kernel/` against `kernel-ec/`). Mark each
   reason *stated*, *inferred* or *unknown*.
3. What it supports later: self-hosting, REU, overlays, anything we may
   want to add back.
4. Bugs, antipatterns and oddities.
5. Discuss. Decide then, or not yet.

Read the source; do not reverse-engineer the built image. Size matters
only when it affects a decision. If something moves, move one small group
that can be moved back, note why at the code, and test it
(`loadtest.py --sim`; full VICE before trusting the build).

Earlier notes, as examples rather than a to-do list: Double-Number words
`d- d2* d2/ m+ 2rot` (`kernel/prim.fs`) and `2constant 2variable`
(`kernel-ec/comp.fs`) may not be used by the system (about 176 bytes with
headers; `d+ dnegate dabs d. d.r 2literal` are used). Baseline:
`kernl-6502.fi` 21425 bytes, `here` after boot $5BB0.

Duplicate definitions (noted 2026-12-24): `scan` and `skip` were
built twice, from `kernel/prim.fs` and `kernel-ec/basics.fs`, and only
the second pair was called (fixed).

Duplicate-name check run 2026-12-24 found and fixed `bounds`, `up!` and
`up`. `Variable UP` hid the zero page constant `up`, so in typed or
loaded code `up @` gave 0 (test `userptr`). Compiled kernel code already
used the constant. No automatic check for repeats was added.
