# Self-hosting plan (started 2026-12-25, branch `self-hosting`)

**Self-hosting** here means: the C64 builds `kernl-6502.fi` from the
kernel sources, and the result can boot and do it again.

The host does this with a **metacompiler** (`cross.fs`): a Forth that
compiles into a separate memory image (the **target**) instead of its
own dictionary. We need a small one that runs on the C64.

The finished build assumes an REU and a second disk or larger drive.
The kernel itself must still boot on a stock C64 + 1541.

## Approach: test one piece at a time

The host build supplies both the inputs and the expected output of each
piece (**sub-artifacts**). The C64 code for a piece can then be tested in
the simulator without the pieces before it being finished.

```
host build (cross.fs)
   |-- symbol list: name, address, kind ----> input  --+
   |                                                   |
   |                        piece of source ---------> C64 compiler
   |                                                   (in mos-sim)
   |                                                   |
   +-- bytes for one range -----------------> compare <+
                                              (first differing address)
```

```mermaid
flowchart LR
  H[Host build] -->|symbol list| C[C64 compiler in mos-sim]
  S[Piece of source] --> C
  H -->|expected bytes| X{Compare}
  C -->|compiled bytes| X
  X --> R[First differing address]
```

**The yardstick is byte identity** with the host image. It holds the
compiler to account, not the kernel: to improve the kernel, change it
on the host and the expected bytes change with it. The C64 compiler may
be much simpler inside than `cross.fs`. Where `cross.fs` does something
odd, fix it on the host; do not copy it, and never fake bytes.

## What has to be processed (measured 2026-12-25)

| Item | Size |
|---|---|
| Target sources (`cross.fs` not counted) | 24 files, 6000 lines, 156 KB |
| Same, without comments and blank lines | about 100 KB |
| Definitions in them (rough count) | about 630 |
| Built image | 21599 bytes |
| `cross.fs` itself (not to be ported whole) | 4667 lines, 120 KB |

- The sources need about 620 of a 1541 disk's 664 blocks, so they fit
  on a disk of their own, comments included.
- `include` compiles about 1.8 KB in 6.5 s, so just compiling 156 KB is
  about 9 minutes. A metacompiler does more per word, so expect longer.
  This is an extrapolation.

## Simulator limits

- No REU and no file writing: a piece is compiled into ordinary RAM and
  compared there.
- Its RAM disk holds about 26 KB for the source, symbol list and
  expected bytes together, so pieces stay small.
- So words that read and write the target must be `Defer`red: a RAM
  buffer in the simulator, the REU in the real build.

## Stages

Each stage ends in something tested. Stop or change course after any.

### 1. Host outputs (done 2026-12-25)

- Two builds give identical images (21599 bytes).
- `python3 selfhost/host.py` writes `selfhost/out/symbols.txt`
  ("address kind name", 615 symbols: 548 words, 56 immediate words, 11
  doer routines). It rebuilds and stops if the image differs from
  `kernl-6502.fi`.
- `python3 selfhost/host.py range FIRST LAST` also writes the bytes of
  those definitions, header to header (`range.bin`, `range.txt`).
- Neither `cross.fs` nor `main.fs` changed: `selfhost/symbols.fs` reads
  the symbol list after the build, and ranges are cut from the image by
  address.
- Not in the list: host-only words such as `[IF]`, and *how* an
  immediate word behaves while compiling. The C64 compiler has to
  supply that itself.
- Some names share an address (second names, such as `ENDIF`).

### 2. MVP: ten colon definitions (done 2026-12-25)

`python3 selfhost/test.py [FIRST LAST]` compiles those definitions
from `kernel/prim.fs` with `selfhost/meta.fs` in the simulator and
compares with the host's bytes. `--break` spoils an expected byte.

Byte-identical: `negate` to `*/` (the ten, 174 bytes), `/s` to `2*`,
`(for)` to `j`, `bounds` to `delta-i`, `safe/string`. Not run in VICE.

Supported: headers, calls, numbers, `IF ELSE THEN`, comments. `ELSE`
is written but no matching range has used it. Anything else stops the
build.

| Measured (simulator, 1 MHz, no disk time) | |
|---|---|
| Compiler and `order` library | 1632 bytes |
| Symbol table, 559 symbols | 7796 bytes (14 each) |
| Free dictionary with both loaded | 19204 bytes |
| Load the compiler | 18 s |
| Load the symbol table | 74 s |
| Compile the ten definitions | 2.0 s (0.2 s each) |

What this says about the two risks:

- **Size:** the symbol table is the big item, about as estimated. It
  and today's compiler fit with 19 KB over; the full compiler will use
  part of that.
- **Time:** compiling looks affordable (about 2 minutes for 630
  definitions this short; most are longer, so expect several times
  that). Loading the symbol table is slow and would be paid on every
  build until there is a saved dictionary.

### 3. The rest of the compiler

One feature group at a time, each tested on a piece that uses it:

- ~~all of `kernel/prim.fs`~~ (done 2026-12-25, below)
- ~~strings~~ (`s" ." abort"` done 2026-12-25; `C"` not yet) and the
  other immediate words
- defining words (below; `DOES>` done with `comp.fs`; `Value` and
  `field` only if a later file needs them). The list: `Variable Constant Value Defer User Alias Create`,
  the `A...` forms, `field`, `DOES>`, `interpret/compile:`
- `[IF]` and `has?` with the flags from `mach.fs`
- forward references, with our own symbol table instead of the host's
  list

Known traps: `Alias` means a deferred word in `cross.fs` (`GOALS.md`),
and cross cannot run its own `Create ... DOES>` words at build time.

#### `kernel/prim.fs` (done 2026-12-25)

`python3 selfhost/test.py` now compiles the whole file (it no longer
takes a range): 100 colon definitions, `$115E`-`$1AA7`, 2378 bytes,
identical. Not run in VICE. `ELSE` is now covered.

Added: `EXIT`, `BEGIN WHILE REPEAT`, `DO ?DO LOOP +LOOP` (no
`LEAVE`), `[ ]` with `Literal`, `[IF] [IFUNDEF] [ELSE] [THEN]
[ENDIF]`, `has?`, `variable`, `create` with `c,`.

Rules of `cross.fs` that the compiler has to copy:

- A colon definition the image already has as a primitive is skipped
  **up to the next blank line**, not to its `;`.
- A constant is compiled as a literal only once it is defined; an
  earlier use is a call.
- A loop is one item on the control stack, so `WHILE` can be used
  inside `?DO` (`-text` does).

Still standing in for self-hosting: the symbol list and constant values
come from the host, and the three true `has?` flags are listed in
`meta.fs` rather than read from `mach.fs`.

Compile time: 36 s for the file (0.36 s a definition), which suggests
about 4 minutes for 630. Compiler: 5018 bytes without the `order`
library, of which 2560 are the output buffer.

The test is close to the RAM disk limit (26 KB): it strips comment
lines and indentation, and loads only the symbols the source names. A
larger kernel file will need the source in pieces or a bigger
simulated disk.

#### In VICE (done 2026-12-25)

`python3 selfhost/vicetest.py` compiles `kernel/prim.fs` on an
emulated C64: source unstripped, from a 1581 image, REU attached (not
yet used), with the whole symbol table. **Same 2378 bytes.** The 1581
works with this Forth for what the test does (boot and read files).

| C64 time, disk included | |
|---|---|
| Load the compiler | 35 s |
| Load the symbol table (559 symbols and constant values) | 113 s |
| Compile `kernel/prim.fs` (20 KB, 100 definitions) | 94 s |
| Symbol table and constants in RAM | 8236 bytes |
| Free dictionary with compiler and table loaded | 15236 bytes |

By size, 156 KB of sources would take about 12 minutes (an
extrapolation; the 36 s above is without disk or comments).

#### Defining words and strings (done 2026-12-25)

`python3 selfhost/test.py [piece ...]` now compiles four pieces, all
byte-identical. Only `prim` has been run in VICE.

| Piece | Files | Bytes |
|---|---|---|
| `prim` | `kernel/prim.fs` | 2378 |
| `vars` | `vars.fs`, `basics.fs` | 1544 |
| `environ` | `environ.fs` | 492 |
| `c64io` | `c64io.fs` | 2710 |

Added: `Constant AConstant Variable Create User AUser Defer Alias
immediate`, `, c, allot !` between definitions, user area initial
values, `' ['] [char] recurse is`, `s" ." abort"`, `UNTIL`, values
read with `has?` (`ds-top`), and a padded header after an odd `allot`.

- The compiler now defines constant values and variable addresses
  itself for the piece it compiles. The symbol list is still needed for
  forward references and for other pieces.
- `normal-dp` and `Last` start as zero: `pass.fs` stores them. The test
  expects zero there until `pass.fs` is compiled.
- A store outside the piece (`IS` on an earlier deferred word) is
  printed and checked against the host image.
- Compiler: 7954 bytes without `order` (4096 of them the output
  buffer). In VICE it loads in 57 s, and 12300 bytes stay free with the
  whole symbol table.
- Interpreting between definitions was still the C64's own (closed
  below).

#### Strict interpreting and `strio` (done 2026-12-25)

- Between definitions only the compiler's words, the target's
  constants and a short list of the C64's own (end of the `ttop` list
  in `meta.fs`) are found. Anything else stops the build.
- Constants from earlier pieces now have the target's values there;
  before, the C64's own copy was silently used.
- New piece `strio` (`compat/strcomp.fs`, `io.fs`, `nio.fs`,
  `errore.fs`, `version.fs`): 32 colon definitions, `$2914`-`$2CA9`,
  918 bytes, identical. Not run in VICE.
- `strio` relies on the base `vars.fs` leaves (hex); the test sets it.
- `AVariable` added; `aconstant` values are now passed in.
- `prim` rerun in VICE: same bytes; compiler 8268 bytes, 11940 left
  with the whole symbol table.

#### `int.fs` (done 2026-12-25)

New piece `int` (`int.fs`, `tib` to `boot`): 65 colon definitions,
`$2CAA`-`$3973`, 3274 bytes, identical. Not run in VICE.

- Added: `ENDIF [IFDEF] A! OR`, double literals (`0.`), `const` (does
  nothing: no ROM), `bits/char`, the `word-threads` and `tib0` flags.
- `POSTPONE` and `[COMPILE]` work on immediate words only (their
  addresses come from the host's list, word list `timmed`). Anything
  else stops the build.
- A `drop drop` left after `>BODY` was removed from `int.fs`: the
  host image is identical without it.
- Some cells are given their final value later, so the test expects
  the earlier one: `(unclosed)` and `(refill-file)` (`c64io.fs`), and
  the chain heads of `forth-wordlist` (end of the build).
- Compile time 35 s (0.53 s a definition). Compiler: 8548 bytes;
  10984 left in VICE with the whole symbol table.

#### `comp.fs` (done 2026-12-25)

New piece `comp` (`comp.fs`, `allot` to `marker`): 71 colon
definitions, `$3974`-`$42BB`, 2376 bytes, identical. Not run in VICE.

- Added: `DOES>`, `:noname`, `POSTPONE` of ordinary words, `restrict`
  and `compile-only`, compiled `IS`, `doer?`, `[ELSE] [THEN] [ENDIF]`
  inside a definition, and `[']` of an immediate word.
- `DOES>` compiles `lit <stub> !does ;s`, then the stub
  (`JSR :dodoes`, a pad byte); the words for the defined word follow.
- `doer? :dovalue` is false when asked: that routine is made later, by
  a `DOES>`. `dovar:`, `dodoes:` and the like need nothing special:
  they are kernel words from `getdoers.fs`.
- Not needed after all: `Value`, `2Variable`, `interpret/compile:`
  (their branches are off or gone in this build).
- Compiler: 8992 bytes; 10540 left in VICE with the whole symbol
  table (`prim`, rerun: same bytes).
- `prim` no longer fitted the simulator's RAM disk, so `test.py` now
  strips end-of-line comments too. The disk cannot grow: the
  dictionary reaches up to where it begins. The next growth of the
  compiler may need another saving.

#### `cond.fs` (done 2026-12-25)

New piece `cond` (`cbr.fs`, `cloop.fs`; `cond.fs` itself only includes
them): 32 colon definitions, `?struc` to `?EXIT`, `$439C`-`$46A5`,
778 bytes, identical. Not run in VICE. Compile time 7.3 s.

`meta.fs` needed no change: `POSTPONE`, `' ... Alias` of an immediate
word (a deferred word holding its address, as in the image) and
`[ ... [IF] ... ]` inside a definition already worked. These files
define `LEAVE` but do not use it, so the compiler still has no `LEAVE`.

#### `saccept.fs` and `quotes.fs` (done 2026-12-25)

| Piece | Words | Bytes |
|---|---|---|
| `saccept` | `echo`, `accept`, `$42BC`-`$439B` | 224, identical |
| `quotes` | `CLiteral` to `S\"`, `$46A6`-`$4A6B`, 14 colon definitions | 966, identical |

Not run in VICE. The only addition to `meta.fs` was `AGAIN` (compiler
9026 bytes; 10506 left in VICE with the whole symbol table, and `prim`
rerun there gives the same bytes). `quotes` relies on the base being hex, like `strio` and
`comp`. Its own `S" ." abort"` are compiled like any other definition
and do not replace the compiler's.

#### `getdoers.fs` (done 2026-12-25)

New piece `getdoers` (`docon:` to `dodoes:`): 5 colon definitions,
`$4C58`-`$4CDD`, 134 bytes, identical. All other pieces still
identical, and `vicetest.py` (`prim`) too.

- Added to `meta.fs`, both for use between definitions:
  `>code-address` (reads a code field back from the buffer) and
  `does>-dummy` (a header whose code field is `:dodoes`; that address
  becomes `dodoes:`).
- `doer?` was wrong for `:dovalue` and `:dofield`. They have addresses,
  but are `DOES>` parts in `comp.fs`, and `cross.fs` answers false for
  them. `meta.fs` now names these two and does the same.
- Compiler: 9162 bytes; 10370 left in VICE with the whole symbol
  table.

#### `c64dos.fs` (done 2026-12-25)

New piece `c64dos` (`dos-buf` to `dos`): 16 colon definitions,
`$5774`-`$5C5D`, 1258 bytes, identical. Not run in VICE. Compile time
10.8 s. `meta.fs` needed no change.

#### `pass.fs` (done 2026-12-25)

`pass.fs` is not compiled: it runs host code (`UNLOCK`,
`split-threads`) that stores into the finished image. The word
`tfinish` in `meta.fs` makes the same stores, from what the compiler
already knows.

| Cell | Value | From |
|---|---|---|
| `normal-dp` | end of the image | "here" |
| `Last` | link field of the newest header | newest header |
| 16 chain heads of `forth-wordlist` | newest word in each chain | `theads`, kept by `theader` |
| `udp` | bytes of user area | already kept by `tuser` |

Test piece `pass`: compile `c64dos.fs`, the last file before
`pass.fs`, then `tfinish`. All 18 stores match the host image. The
test gives it what the earlier files would have left: the older chain
heads and the addresses of the two user variables. Not run in VICE.

Compiler: 9362 bytes; 10170 left in VICE with the whole symbol table
(`prim`, rerun: same bytes).

#### Next step

**Stage 7, fixed point** (below). Its first part is to stop taking the
symbol list and constant values from the host: the compiler needs its
own symbol table and forward references. Until it is done, a changed
kernel source cannot be built on the C64, because the addresses in the
list would be wrong.

**Design agreed (2026-12-26).** The table stays in the C64
dictionary (`tsyms`, `timmed`); the compiler records each word itself.
A name not yet known compiles 0 and notes (cell, name) as a fixup,
patched when the header appears; a fixup left at the end is an error.
Small pieces in `test.py` keep using the host list. Held in reserve if
RAM runs out: no name list, search the image's headers in the REU
(likely slower; labels still need a list).

1. **Done:** `trecord` in `meta.fs` records every header's name; a name
   already listed must have the same address, or the build stops
   (`host X here Y name : address differs`). Piece `cond` leaves its
   own words out of the list (`RECORDS` in `test.py`), which tests
   recording. Whole image SAME; 6650 bytes free after compiling (was
   4348, as `thead` no longer adds a second entry), compile 807 s.
2. **Done:** fixups (`tforward`, `tfixup`, `tcheck` in `meta.fs`,
   which explains the scheme). A plain use, `[']`, `POSTPONE` and `IS`
   may name a word still to come; `'` between definitions and `tsym`
   stay strict. A name never defined, or one that turns out to be
   immediate, stops the build. `tfinish` runs `tcheck`; so does every
   piece in `test.py` and `vicetest.py`. Because of this a misspelled
   name now stops the build at its end, not on its line.
   `RECORDS` is now `cond prim vars int comp`: their own words are
   left out of the list, 66 forward references, all SAME. Compiler:
   10690 bytes (was 9990).
   VICE: whole image SAME; 5950 bytes free after compiling (was
   6650), compile 811 s.
3. **Next:** drop the host list from the full build.

**Starting step 3**:

- The change is in `build_kernel` (`vicetest.py`): give the build a
  `syms` file with no entries, for example
  `test.symbol_source(image, syms, used=set())`. The file still
  defines what it did, only empty. Keep the full `syms` for the final
  `compare`, and leave `test.py`'s pieces on the host list.
- Expected to work, from reading the code, not yet run:
  - Constants: already all compiled by the build itself (`own` covers
    the whole range).
  - Doer labels: `code:` records each in `tsyms` (`metaasm.fs`).
    `:dovalue` and `:dofield` are `doer?` false whatever the list says.
  - Assembler code: its search order (`asm-on`, `host-on`) has no
    `tsyms`, so it never read the list.
  - `tdefined?` needs no change: without the list, a name is in
    `tsyms` only once defined.
- Watch: RAM (5950 bytes free now; each forward name costs an entry,
  about 39 of them), and a forward name that reads as a hex number
  would compile as the number (DIFFER shows it).
- A full run takes about 16 minutes and there is no faster one: the
  simulator cannot hold the whole kernel.

What the host list supplies (before step 1; `symbol_source` in
`test.py`), and where `meta.fs` stood (`symbol_source` in `test.py`), and where
`meta.fs` stands:

| From the host | Used by | The compiler records it now? |
|---|---|---|
| address of every word (`tsyms`) | `compile-one`, `tsym` | only `thead` words, `code:` doers and aliases; **not colon definitions** (`tcolon` calls `theader`); since step 1, all headers |
| addresses of immediate words (`timmed`) | `postpone`, `[compile]`, `[']` | no (`immediate` only sets the header flag) |
| constant values (`tconsts`) | literals | yes, for constants it compiles itself |

- `tdefined?` means "in the list, below `here`". With no host list it
  becomes "in the list"; `skip-def`, `[ifdef]`, `[ifundef]` and `\-`
  depend on it.
- Forward references: a name not yet defined needs its cells patched
  when it appears (`t!` can store anywhere in the REU image).
- A possible first step, keeping the host list: record colon
  definitions and immediates too, and have the build check each
  against the host's value. That leaves only forward references to
  find, and counts them.
- Measure RAM before choosing a table layout: 4348 bytes are free.

**Stage 6 is done (2026-12-26):** `python3 selfhost/vicetest.py kernel`
(the test formerly named `primfs`) compiles `arch/6502/prim.fs` with all
it includes, then `vars`, `basics`, `strcomp`, `io`, `nio`, `errore`,
`version`, `int`, `comp`, `saccept`, `doers`, `cbr`, `cloop`,
`quotes`, `environ`, `getdoers`, `c64io` and `c64dos`, in one VICE
session, into the REU: `$07FF`-`$5A65`, 413 colon definitions, 21095
bytes, identical to the whole host image, with nothing zeroed.

After the last file, `load.fs` runs two words from `meta.fs`:

- `tfinish` (for `pass.fs`) stores `normal-dp`, `Last` and the 16
  chain heads.
- `tboot` (for `>boot` in `mach.fs`) stores `boot`'s body at `$080D`
  and `main-task`'s body at `$080F`, which `c64-cold` reads. The two
  addresses are written out, since `IP-R` and `MAIN-R` are labels
  known only to the assembler. Test piece `pass` checks both stores.

- `load.fs` adds `include`, `require`, `undef-words` and `all-words`
  for use between definitions. The sources are read unchanged, so
  nothing is spliced or carried over by hand.
- `load.fs` runs the file list itself, not `compile-file` per file, so
  the number base carries from file to file.
- `load.fs` also defines `cell`: `kernel/prim.fs` uses `[ cell ]`
  before `vars.fs` defines it.
- `kernel/doers.fs` and `kernel-ec/doers.fs` never closed their
  `has? compiler 0=` blocks. The host stops quietly at the end of the
  file; `meta.fs` does not. The `[THEN]`s were added (same host
  image). `doers.fs` adds no bytes.
- `require` in `load.fs` shortens the two names too long for the disk
  (`disk-name`): `../compat/strcomp.fs` and `kernel/version.fs`.
- 9472 bytes free before compiling, 4348 after.
- Compile 786 s, disk included; symbol table 113 s.

`cond.fs`, `kernel.fs` and `main.fs` themselves are not compiled.
`require` skips a file only if it was loaded under that same name.
No file from `saccept.fs` on needed anything of its own, except the
`[THEN]`s in `doers.fs`.

To add a file: a line in `kernel-files` (`load.fs`), under the name
the sources `require` it by; a line in `KERNEL` (`vicetest.py`) and
the piece that gives `end` in `build_kernel`; then `./c64.sh &&
python3 selfhost/vicetest.py kernel`, in the background (about 16
minutes).

- A file name on disk is at most 16 characters; a longer `require`d
  name needs a line in `disk-name`.
- Only 3 source files can be open at once.
- A constant defined inside the range being built is left out of the
  host's symbol list. A source that uses one inside `[ ]` before
  defining it fails with error -13; give it a stand-in in `load.fs`,
  as for `cell`.
- On DIFFER, or to read an error: `vicetest.py kernel` prints the
  failing line of each open file.

Memory: **do not optimize it yet** (user, 2026-12-26). If it runs
short, the choices discussed were: load only the symbols the sources
name (as `test.py` does); a tighter symbol record than a constant;
keeping the assembler where it can be dropped after the `code` words;
the unused RAM under I/O and the KERNAL (`$D000`-`$FFFF`); the REU;
overlays.

What stage 6 has to carry over from the test:

- `prim.fs`'s host definitions stay defined for `softuart.fs` and
  `c64file.fs` (`test.py` repeats them for each piece), and the label
  `"Next"` must be known to them.
- `zero.fs` is `require`d by `prim.fs`; `test.py` splices it in.
- `mach.fs` values go in `meta.fs`'s `tflags`.
- Source lines must be 128 characters or less (`file-line`); a longer
  one is split, even inside a comment.
- In assembler mode `CC` is the condition code, so the address is
  written `$CC` in `softuart.fs`.
- After `pass.fs` (`tfinish`), `main.fs` runs `>boot` (`mach.fs`);
  `tboot` does that. Piece `code` expects zero in those two cells.

Not settled by stage 6's "done when": the symbol list and constant
values still come from the host. Stage 7 needs the compiler's own
symbol table and forward references.

C64 RAM, measured with `treu.fs` and the whole symbol table: 13316
bytes free, 9892 with the assembler. If short: symbol table in the
REU, or the unused RAM at `$D000`-`$FFFF` (needs banking).

### 4. Primitives (`arch/6502/prim.fs`)

Three files; `prim.fs` includes the other two at its end.

| File | Lines | `code` words | local labels `N $:` | `label` |
|---|---|---|---|---|
| `prim.fs` | 1212 | 64 | 57 | 10 |
| `softuart.fs` | 175 | 4 | 20 | 4 |
| `c64file.fs` | 317 | 15 | 10 | 0 |

(Counted by pattern, so treat as close, not exact.)

- Point the assembler (`include asm`) at the target.
- Supply what these files use and `asm` lacks: **labels** (`1 $`,
  `label`), `EQU` and macros (`start-macros`). Either add them as a
  build-only file, or rewrite the sources on the host with
  `IF,`/`UNTIL,`.
- `prim.fs` also lays down the PRG header and BASIC stub, and has
  `UNDEF-WORDS` around `include kernel/prim.fs`.
- Independent of stage 3 because of the sub-artifacts, so it can be
  taken earlier.
- **First chunk to try:** a short run of `code` words without labels,
  as a new piece in `test.py`. That shows what it takes to assemble
  into the buffer, and how much dictionary `asm` costs, before
  labels have to be decided.

**First chunk, done:** piece `code`, the nine words `>r` to `C!`, SAME
180 bytes. `selfhost/metaasm.fs` adds `Code` and `end-code` over the
unchanged `kernel-ec/asm.fs`: the code is assembled at the C64's own
`here`, moved to the buffer, and the space given back. The assembler
costs 2378 bytes, the compiler being 9362. This showed that `allot`
refused negative counts; fixed in `kernel-ec/comp.fs`.

**Labels, done:** code is now assembled straight into the buffer (the
dictionary pointer points there between `Code` and `end-code`).
`asm.fs` has one new variable, `asm-shift`, added where `ELSE,` and
`AGAIN,` store an address. `metaasm.fs` has local labels (`1 $`,
`1 $:`), `label`, and the branch mnemonics (`bne,` and so on). Piece
`code` is now `execute` to `C!`: SAME 506 bytes, assembler and
`metaasm.fs` together 3240 bytes.

**Start of `prim.fs`, done:** the host definitions (`start-macros`,
`EQU`, the `UNLOCK` line) are compiled by the C64 itself into the
assembler's list, so nothing is supplied by hand any more. `LABEL`,
`Code:` and `code` share one assembler mode. `test.py` splices
`zero.fs` in where it is `require`d; the C64 load file (stage 6) has
to deal with that too. Assembler and `metaasm.fs` together are 3462
bytes.

### 5. Target memory and disk (done 2026-12-26)

The compiler reaches the target only through a few words (`tc@ tc!
tcell@ tcell!` and others, listed in `selfhost/tram.fs`). Two files
define them; one is loaded before `meta.fs`:

| File | Target | Used by |
|---|---|---|
| `tram.fs` | 4 KB buffer in C64 RAM, one piece | `test.py` (simulator) |
| `treu.fs` | REU bank 1, the whole image | `vicetest.py` |

These are two files rather than `Defer`red words, so neither build
pays for the other's buffer. `treu.fs` has a 512-byte buffer, where
machine code is assembled (the assembler cannot write to the REU) and
through which `tsave` writes the image to disk as a `.prg`.

`python3 selfhost/vicetest.py` (VICE, 1581, REU), all identical:

| Run | Bytes | Seconds, disk included |
|---|---|---|
| `image`: host image into the REU, out to disk | 21095 | 154 (read and write) |
| `code`: machine code pieces into the REU | 997 | compile 50 |
| `prim`: colon words into the REU | 2378 | compile 97 |

- Loading takes 80 s for the compiler and 118 s for the symbol table.
- With the whole symbol table, 13316 bytes stay free (`prim`). With
  the assembler loaded too, 9892 (`code`).
- The simulator's RAM disk overflowed by a few bytes with the extra
  file. `test.py` now writes `=:` for `constant` in the symbol file.

### 6. The whole kernel

- A C64 load file replaces `main.fs`. It is a flat list, because
  `include` nests only 3 deep.
- File by file in include order: `vars`, `basics`, `int`, `comp`, and
  so on.
- **Done when:** the whole image is identical.

### 7. Fixed point

- Boot the C64-built image, rebuild from it, and get the same bytes.
- Change a kernel source on the C64 (edit with Fed), rebuild and boot.

### 8. Speed (only as measured)

Saved compiler dictionary (`GOALS.md`), code versions of the hottest
words, then fast IEC, which needs real hardware.

### 9. Build clock time (last of all)

How long a full rebuild takes on a stock C64. Expected to be very
long; that is accepted, and it blocks none of the stages above.

## Main risks

| Risk | Found in | If it happens |
|---|---|---|
| Compiler and symbol table do not fit | 2, 3 | symbol table in the REU (slower), or overlays |
| Build takes too long | 2 | speed work moves earlier |
| `prim.fs` assembly syntax is costly to support | 4 | simplify `prim.fs` on the host |
| Image depends on host behaviour that is hard to copy | 2-6 | change the source or `cross.fs` so both agree |

The symbol table is likely the largest RAM cost: perhaps 8 KB for 630
names (an estimate).

## Open question

May the kernel sources be simplified for the C64's sake, for example by
removing `[IF]` branches this build never takes (about 150 `[IF]`
uses)? The host image must not change, so each change is easy to check.
It shrinks the compiler and the source disk, but moves further from
upstream.

## Not being pursued: `savesystem`

`savesystem` is Gforth's word for saving the running system as a new
bootable image. It would let words added on the C64 become part of the
kernel, for far less work than a metacompiler, but it cannot change
words that are already there, so it is not self-hosting.

**Do not explore it further unless it becomes a definite need**
(user, 2026-12-25).
