# GForth 1.0.0 on the Commodore 64

Porting GForth to the C64 (NMOS 6510): `arch/6502/` with the `kernel-ec/`
embedded kernel. The upstream `kernel-ec` had not fully kept up with the rest
of the 1.0.0 source; that is resolved for this project's goals.

## Conserve usage

The user is on a limited plan.

- **Never read or search `reference/`** unless the user names a file in it.
  It is the user's own material, not project input, and would cost and
  dilute context. Exclude it from repository-wide searches.
- Start from "Key files" below. Do not survey or re-scan the repository.
- Search within `arch/6502/`, `kernel-ec/` and `kernel/` first. Look elsewhere
  only when an include or an error leads there.
- The many `.fs` files in the root are mostly host GForth. Open one only when
  needed.
- Read the parts of a file you need, and trim long command output.
- Don't use subagents unless asked.
- When you learn where something lives, add one line to this file.

## Working rules

- Do not commit unless asked: the user is learning Forth and reads
  the code first. Explain what was written.
- After each chunk, update `inventory/words.tsv` (the only copy):
  `in_build`, `source_files`, `percent_complete` and `notes` for the
  words touched. Keep other
  rows as they are. Do not touch the published viewer except in batches
  or when asked.
- No placeholder or partial implementations to tick off a todo. If a
  word cannot do its job on this system, it is not implemented: leave
  it out, record why in `notes`, and lower its priority if the user
  agrees.

## Build

- **Do not optimize or rework the build.** `c64.sh` only has to keep working.
  A slower build is fine. Change it only to fix a breakage or when asked.

- `./c64.sh` builds `kernl-6502.fi`, `gforth-c64.prg` and `gforth-c64.d64`.
- Tools: `x64sc` (VICE) and `c1541`, both in `~/bin`.

## Key files

- `arch/6502/prim.fs`: primitives, `c64-cold` entry, `ip`/`W`/`N`
- `kernl-6502.fi` is itself a `.prg` (header in `prim.fs`, start `$07FF` in
  `arch/6502/mach.fs`).
- `arch/6502/zero.fs`: more zero page variables, `tib0`
- `arch/6502/softuart.fs`: console I/O through the KERNAL, PETSCII mapping; `emit`/`key` are `defer`s (`ascii-mode`, `petscii-mode`)
- `arch/6502/c64file.fs`: KERNAL file primitives
- `kernel-ec/c64io.fs`: ANS-style file words, `bload`, `bsave`, `include`
- `kernel-ec/c64dos.fs`: `dos` shell (drive status, directory, commands, `t:` viewer). `CHKIN` hangs on an absent device; probe with `CHKOUT`
- Fed line editor port: `../Fed/fed64.fs`
- Line limits: `/line` in `kernel-ec/vars.fs` (keyboard), `included` in `c64io.fs` (files)
- Word set: `arch/6502/manifest.fs` is the one list of kernel files (image order) and disk libraries; feature flags in `arch/6502/mach.fs`; `/ mod */` are colon words in `kernel/prim.fs`
- `Alias` in kernel source makes a **deferred** word (`cross.fs`), unlike `Alias` on the C64
- In this build `kernel/aliases.fs` is skipped (`prims` off), and `kernel/doers.fs` and `kernel-ec/doers.fs` compile nothing (compiler on)
- `has? os` is off: `basics.fs` compiles the plain `catch`/`throw`; uncaught errors are reported by `quit` in `int.fs`. Check `[IF]` branches before tracing dependencies
- Embedded-kernel trap: in kernel source `Value` and `field` work (`cross.fs` fixed 2026-12-25), but cross cannot run your own `Create ... DOES>` defining word at build time
- Number base leaks between cross-compiled files and is mostly hex (`vars.fs`); write decimal literals as `#255`
- `DOES>` on C64: one cell code field, `JSR :dodoes` stub (`:dodoes` in `arch/6502/prim.fs`, feature `does-jsr`)

## Zero page

The authoritative map, with the risks (data stack vs BASIC floating point,
the shared hardware stack), is the comment at the top of
`arch/6502/zero.fs`. Read it before touching any address below `$100`, and
update it there, not here. KERNAL zero page (`$90`-`$FF`) is off limits;
BASIC's other zero page use is ignored.

## Text and characters

- Forth source files loaded by `include` are ASCII with LF line ends
  (`read-line` splits on 10; `write-line` writes 10).
- File line length and `include` depth limits, and why, are
  commented at `file-line` / `file-depth` in `arch/6502/mach.fs`.
- Put the reasons for decisions in source comments, not here.
- The console is the KERNAL: PETSCII, and RETURN gives CR (13).
- Filenames written with `c1541`: use lowercase.

## Status

**Next step (2026-12-31): the editor, top priority.** Resume with "Pick up
here" under "Source editing" in `GOALS.md`: current buffer is decided;
interface and layering are agreed. No editor code yet; first piece is the
text layer with load and save, tested in the simulator.

**Current work (2026-12-26): self-hosting, on branch `self-hosting`.** Stages
1 to 7 are done: `selfhost/load.fs` builds the whole kernel on the C64 in one
session with no host symbol list, also from a changed source, and the result
boots (`vicetest.py kernel`, about 16 minutes of C64 time, 95 s waiting with
VICE warp, SAME). See "Next step" in
`SELF-HOSTING.md`; stages 8 (speed) and 9 (clock time) are left.
`selfhost/metaasm.fs` is the `Code` layer; load `tram.fs` (sim) or `treu.fs` (REU) before `meta.fs`.
`python3 selfhost/test.py` (simulator, about 25 s) must report SAME for
every piece; name pieces to run fewer (`code code2 softuart c64file prim vars environ strio c64io int comp cond saccept quotes getdoers c64dos pass`).
An unknown word between definitions stops the build: the C64 words allowed
there are listed at the end of `ttop` in `meta.fs`; add only as sources need. After changing `meta.fs`, also run
`vicetest.py` (VICE warp, about 3 minutes of real time; name `image kernel code prim` to run fewer). New piece: add to `PIECES` in `test.py`. On DIFFER, decode that
word's cells in `selfhost/out/kernl.fi` (offset address - `$7FF`) against
`selfhost/out/symbols.txt` (only `python3 selfhost/host.py` rewrites it, so run that first) to see what `cross.fs` compiled, before reading `cross.fs`.
The sim dictionary grows into the RAM disk's data, first-listed files first (`ram_disk` in `sim.py`): list a test's files in load order.

Last work (2026-12-25): kernel review. `KERNEL-MAP.md`, then areas 1
(start-up, interpreter), 3 (errors, `02-errors.md`), 2 (compiler,
`03-compiler.md`) and 4 (colon words, `04-colon-words.md`, oddities
settled) are done and committed; area 5 (C64 layer) is checked off
without a written review. Stack checks, `1 0 /` and `LEAVE` outside a
loop are **intentional tradeoffs**, commented at the code; do not reopen
them. A library that points a built-in deferred word at itself must
undo it in `(forget)` (see the end of `ramfs.fs`).
Area 6 is closed: `environ` stays built in, `c64dos` needs no further
discussion now. The kernel review is finished.
A written review is
`kernel-review/NN-<area>.md` in the shape of
`01-startup-interpreter.md` (the five steps in `GOALS.md`, ASCII plus
Mermaid). No Mermaid renderer: syntax is unchecked. Blocks are backlog.
The user does not read very low-level source yet: finish, test and
explain in plain terms.

Assembler traps: mnemonics are in `asm-list` (`opcodes.fs`), so
outside `code` use `also assembler` (plain `assembler` with Forth
alone in the order is a dead end); inside `code`, `w cc` and the
like beat user names; asm helpers stay in `forth-wordlist` on
purpose. Kernel `marker` prunes every list. Only 3 source files can
be open: `require` dependencies one after another (`see.fs`).

Traps (2026-12-22): colon fallbacks in `kernel/prim.fs` may never have run
upstream (`2R@` was wrong); test one before building on it. The C64 screen
has no `|`, so do not use it in expected test output. The full VICE run takes
about 4.5 minutes (259 s for 161 cases); a typed command that
prints no " ok" goes in `NO_OK` in `loadtest.py`. `fdel` and `fcreate` write to disk, so
they are VICE only (`VICE_ONLY` in `loadtest.py`); `SIM_ONLY` is for keys VICE's monitor cannot type.

Word-level load profile: `python3 test/sim/prof.py kernel-ec/<lib>.fs` (about 1 s; KERNAL time is the stand-in's).
Number conversion: `digit? accumulate >number` in `kernel-ec/basics.fs`, `s>number?` and `snumber?` in `kernel-ec/int.fs`; all colon words (`um*` is code).

Load-time benchmark: `python3 test/sim/bench.py label=image ...` (sim, no disk time). The dictionary has `word-threads` chains (`arch/6502/mach.fs`, max 32); `pass.fs` builds them, `(thread)` in `prim.fs` picks one. Walking `forth-wordlist @` alone sees only one thread. `rm kernl-6502.fi*` before a bare `make` (it can leave a stale image).

Load-time profiling: `sim.py --cycles --profile` gives cycles per address (primitives only). `(hashfind)` is in `arch/6502/prim.fs` but unused (`has? hash` off).

The kernel has no `nextname` (use `header,` `reveal`). A control-flow item
(orig/dest) is one data stack cell.

`>head-noprim` crashes on this build and primitives have alias headers:
to name an xt, search the word list (`see-xt>nt` in `see.fs`). The sim
RAM disk holds ~26 KB; always run `sim.py` with `timeout`.

VICE cases take their libraries from `gforth-c64.d64`: run `./c64.sh` first
after editing a disk library (`--sim` reads the source directly).

Kernel changes (2026-12-31): after any change to a file that goes into the
kernel, also run `python3 selfhost/test.py` (all pieces) with the cross-build
tests. The whole-kernel run (`selfhost/vicetest.py`) is for `meta.fs` changes
or when asked.

Testing (2026-12-24): after each change run
`python3 test/c64/loadtest.py --sim` (under 1 s). Run VICE only (a) for
what the sim cannot capture (`VICE_ONLY` cases, drive, REU, devices,
screen or keyboard), naming just those cases:
`loadtest.py name ...`; and (b) as the full suite (about 4.5 minutes, in
the background) immediately before a commit, if it touches the build or
tests (not for docs or inventory alone). The user wants the C64 layer
separated from generic 6502 code some day; not started.

Disk traps (2026-12-22): one-byte files read back as four (drive
quirk; see `read-line` in `c64io.fs`). VICE writes a track to the `.d64`
only when the head leaves it: do one more disk read before inspecting
the image. Test a KERNAL primitive's effect, not only its `ior`
(`BSAVE` returned 0 while saving no data).

## Old session notes

`gforth-c64-session.md` is a Gemini chat export of about 480 KB. **Do not read
it whole**; search it. Its closing summary (error -14, zero page at `$58` and
up, stack at `$BC`) is out of date.
- `GOALS.md`: long-term goals (self-hosting, REU, fast IEC, overlays)
- `SOMEDAY.md`: the someday-maybe list. **Read it only when the user asks**; to add an entry, append without reading the rest
- `FLOATING-POINT.md`: FP analysis and ROM plan (backlog, lowest priority; not started)
- `SELF-HOSTING.md`: staged self-hosting plan; work is on branch `self-hosting`
- `selfhost/`: `host.py` (symbol list and byte ranges from the host build, into `selfhost/out/`), `symbols.fs` (reads `cross.fs`'s list), `meta.fs` (the metacompiler), `test.py` (compile in sim, compare), `tram.fs`/`treu.fs` (target memory), `vicetest.py` (into the REU from a 1581 in VICE, timed); `vicetest.py disk` writes the source disk for a build by hand
- Never `make -n -B` (or `-n -W`) in the tree: make still remakes its Makefile, rewriting `configure` and `aclocal.m4`, and the build then fails
- `arch/6502/asm.fs`: 17 KB host-style 6502 assembler (disassembler tables only, no disassembler code) (uses `asm/numref.fs`, `require`, `X c@`); included via `asm-include` in `mach.fs`; not yet C64-loadable
- `kernel-ec/asm.fs` (`code end-code next,`, `include asm`), `disasm.fs` (`include disasm`); both `require opcodes`, the shared mnemonic words, which are in their own word list `asm-list`
- Trying a `cross.fs` change on a copy: it also needs `kernl64l.fi`, the untracked build files and an empty `doc/`; run the `./preforth` line shown in `selfhost/host.py`
- `kernel-ec/file.fs` (disk File words, `include file`); kernel file words are in `c64io.fs`
- `kernel-ec/facility.fs` (`AT-XY KEY? MS`, `include facility`; VICE-only tests)
- `kernel-ec/reu.fs` (`reu-stash reu-fetch reu-swap reu-banks`, `include reu`); `REU` in `loadtest.py` gives a case its VICE REU size
- `kernel-ec/order.fs` (Search-Order, `include order`); hooks `find-name` (deferred), `current context wordlists` in `int.fs`
- `(f83find)` hangs on an empty chain on real hardware, not in the sim (address 0 is zero there)
- `kernel-ec/alloc.fs` (region allocator, no REU words), `reualloc.fs` (REU layer, `include reualloc`)
- `kernel-ec/ramfs.fs` (RAM disk file system, no REU words; hooks the File words), `ramdisk.fs` (REU store). `OPEN-FILE CLOSE-FILE READ-LINE` are deferred for it
- `scan` is high-level Forth, about 0.9 ms a character (defined only in `kernel-ec/basics.fs`); `k-line` is the fast code line reader
- `kernel-ec/string.fs` (`-trailing blank search`): on the d64, `include string`. `test/sim` RAM disk is ~26 KB, so `loadtest.py` adds a library only to cases that include it
- `KERNEL-MAP.md`: what each kernel file does and how they depend (kernel review)
- 6502 speed candidates: one list, "Potential 6502 machine code optimizations" in `GOALS.md`
- `kernel-review/`: one file per reviewed area (ASCII and Mermaid diagrams)
- `kernel-ec/main.fs`: host build (includes `manifest.fs`; `kernel.fs`, `cond.fs` unused); `tools.fs` (`.s ? dump words`) is not built in: it goes on the d64, `include tools`; `toolsext.fs` (`[if] [defined]`) likewise, `include toolsext`; `cbr.fs`/`cloop.fs` are in via `cond.fs`. `kernel.fs` includes `int.fs`, `comp.fs`, `saccept.fs`
- `arch/6502/mach.fs`: image and dictionary `$07FF`..`$D000` (`kernel-size`; BASIC ROM off, see `c64-cold`); stack-size constants look like unused cross leftovers
- `inventory/files.tsv`: per-file inventory (master copy); `inventory/index.html` is its viewer, published at https://claude.ai/artifact/1tw9qQyTeYZmf9YFtQDyEa (private; update only in batches or when asked). `inventory/*.tsv` are the only copies (import into Google Sheets as tab-separated if needed)
- `kernel/prim.fs` is included near the end of `arch/6502/prim.fs`. Names ignore case: a later `Variable UP` hid the constant `up`
- `kernel/prim.fs` IS in the C64 build (colon fallbacks for missing primitives, via `undef-words` in `kernel-ec/main.fs`): `compare`, `/string`, `move`, `fill` come from there
- `inventory/variants.tsv`: colon words compared, `kernel-ec/` (stripped) vs `kernel/` (full); check it before porting code that expects full GForth
- `inventory/words.tsv`: Forth 2012 words; `in_build` came from walking the header chain in `kernl-6502.fi` (link(2) LE, count `$80|len`, name). Built by a one-off script, not kept
- "Artifact" from the user means the SE sense (a build product such as `kernl-6502.fi`), not a claude.ai page
- A library loads what it depends on with `require` (built in: `included` in `c64io.fs`, name list by `marker` in `comp.fs`)
- Disk libraries: `kernel-ec/<name>.fs`; add a `library-file` line in `arch/6502/manifest.fs` for a new one
- Next work: see "Next step" in `GOALS.md`. Word set ratings are in `inventory/words.tsv`
- Headless VICE: `~/opt/vice-headless/bin/x64sc`. Drive it with `tmux`; Ctrl-C breaks into the monitor
- VICE source (read only): `~/src/vice-3.10/`; REU emulation in `src/c64/cart/reu.c` (`~/ws/svn-mirror/vice/` is another, differing copy)
- A `loadtest.py` case name must differ from every library file name; `--sim` adds a library only if the case source names it in `include`
- `test/c64/loadtest.py`: source-loading checks in headless VICE (parallel, `-j N`; run in the background).
- `test/sim/sim.py`: runs `kernl-6502.fi` on llvm-mos `mos-sim` with a stand-in KERNAL (`test/sim/kernal.s`, which lists what is not modelled: file writing, `LOAD`/`SAVE`, drive commands). If sim and VICE disagree, VICE is right
- `test/int-tester.fs`: portable integer `{ -> }` harness; `test/c64/loadtest.py` case `divide` runs a coretest slice (slow in VICE, so it is polled)
- Fork policy is in `README.md`: C64-only testing, no host regression checks, no upstream tracking
- durexForth editor (port evaluated, not started): `../durexforth/forth/v.fs`, MIT. `cmove` and `cmove>` are code
