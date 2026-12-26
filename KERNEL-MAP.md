# Kernel map (2026-12-25)

First step of the kernel review (`GOALS.md`). It says what each file in the
base image is for and what leans on what.

How it was made: by matching names in the source text. `[IF]` branches were
not evaluated, so treat single links as leads to check, not as proof. The
built image was not examined, so there are no byte sizes. "Lines" counts
source lines, comments included.

## Build order

`kernel-ec/main.fs` loads, in this order:

    cross.fs                    the cross-compiler (runs on the PC only)
    arch/6502/prim.fs           which itself loads:
        zero.fs, kernel/prim.fs, kernel/doers.fs, softuart.fs, c64file.fs
    kernel-ec/kernel.fs         which loads:
        int.fs (first vars, basics, io, nio, errore, kernel/version.fs),
        comp.fs, saccept.fs
    doers.fs cond.fs (cbr, cloop) quotes.fs environ.fs getdoers.fs
    c64io.fs c64dos.fs pass.fs

## Files by layer

### 1. Machine (assembler)

| File | Lines | Job |
|---|---|---|
| `arch/6502/prim.fs` | 1199 | Power-on entry (`c64-cold`), `Next` (the inner interpreter, which steps from one word to the next), and the machine-code primitives |
| `arch/6502/zero.fs` | 83 | Zero page map, input buffer variables |
| `arch/6502/softuart.fs` | 175 | `emit`, `key`, `page` through the KERNAL; ASCII/PETSCII |
| `arch/6502/c64file.fs` | 310 | Thin wrappers for KERNAL file calls, line buffers |

### 2. Basic Forth, written in Forth

| File | Lines | Job |
|---|---|---|
| `kernel/prim.fs` | 1022 | Colon versions of standard words. Only the ones with no machine-code version are compiled |
| `kernel-ec/vars.fs` | 171 | Constants and system variables (`base`, `bl`, `/line`, ...) |
| `kernel-ec/basics.fs` | 305 | `here`, `unused`, `scan`/`skip`, number conversion, `catch`/`throw`, `abort`, stack checks |

### 3. Text in and out

| File | Lines | Job |
|---|---|---|
| `kernel-ec/io.fs` | 62 | `type cr space(s) bell`, `."` run time |
| `kernel-ec/nio.fs` | 112 | Printing numbers: `<# # #>`, `.`, `u.`, `d.` |
| `kernel-ec/errore.fs` | 54 | `.error`; the list of message texts is empty |
| `kernel/version.fs` | | The version string |

### 4. Interpreter

| File | Lines | Job |
|---|---|---|
| `kernel-ec/int.fs` | 676 | Parsing, dictionary search, number recognition, `interpret`, `quit`, `boot` |
| `kernel-ec/saccept.fs` | 47 | `accept`: reads a typed line |

### 5. Compiler

| File | Lines | Job |
|---|---|---|
| `kernel-ec/comp.fs` | 629 | `, allot header : ;`, defining words, `postpone`, `does>`, `defer`, `marker`, list of included files |
| `kernel-ec/cbr.fs` | 62 | `if else then begin while until` |
| `kernel-ec/cloop.fs` | 51 | `do loop for next leave exit` |
| `kernel-ec/cond.fs` | 22 | Only loads `cbr.fs` and `cloop.fs` |
| `kernel-ec/quotes.fs` | 113 | `s" ." [char]` and string escapes |
| `kernel-ec/getdoers.fs` | 85 | Addresses of the run-time handlers (`docol:`, `docon:`, ...), needed to tell what kind of word something is and to make new ones |

### 6. C64 system

| File | Lines | Job |
|---|---|---|
| `kernel-ec/c64io.fs` | 378 | File words, `include`, `require`, `bload`/`bsave` |
| `kernel-ec/c64dos.fs` | 149 | The `dos` shell |

### 7. Other

| File | Lines | Job |
|---|---|---|
| `kernel-ec/environ.fs` | 30 | `environment?` |
| `kernel-ec/pass.fs` | 61 | Runs at build time only: fills in start-up values and splits the dictionary into its search chains |
| `kernel-ec/doers.fs`, `kernel/doers.fs` | | Compile nothing in this build |

## Start-up path

    c64-cold  (prim.fs: stacks, BASIC ROM off, charset)
     -> boot  (int.fs: reset both stacks and the input buffer)
      -> cold -> bootmessage -> quit
       -> (quit): refill, interpret, print " ok", repeat

`quit` runs that loop inside `catch`, which is why an error prints a
message and returns to the prompt.

## Dependencies

The layers are not a strict stack. The cross-compiler lets a word use
another that is defined later (a forward reference), so build order says
little about who depends on whom.

- **`int` and `comp` need each other.** The interpreter calls the compiler
  to compile, and the compiler uses the interpreter's parsing and search.
- **`basics` reaches up** into `int` and `comp` (`quit`, `[char]`,
  `:noname`), mainly for error handling.
- **Almost everything** uses `prim.fs`, `kernel/prim.fs` and the control
  structures (`cbr`, `cloop`, which only run while compiling, but stay in
  the image so you can compile on the C64).

**Leaves** (no other file in the image uses their words): `c64dos.fs` and
`environ.fs`. These are the easiest to consider moving to disk.

**Near-leaf:** `c64io.fs`. Little else calls it directly, but it is how
anything gets loaded from disk, so it has to stay.

## Hooks

A deferred word is a name whose action is filled in later. These are the
places where a lower file calls a higher one without naming it.

| Hook | Declared in | Filled by |
|---|---|---|
| `source` | `int` | `int` |
| `(forget)` | `comp` | `ramfs.fs` (run by `marker`) |
| `find-name` | `int` | `int`; later `order.fs` |
| `(unclosed)` | `int` | `int`, then `c64io` |
| `(refill-file)` | `int` | `c64io` |
| `'quit`, `bootmessage` | `int` | `int` |
| `emit`, `key` | `softuart` | `softuart` |
| `open-file close-file read-line` | `c64io` | `c64io`; later `ramfs.fs` |

## Noticed on the way (not yet checked further)

- Words with no caller were removed from `int.fs`, `saccept.fs` and
  `io.fs` (`kernel-review/01-startup-interpreter.md`, section 5).
- `cond.fs` and `kernel.fs` are little more than lists of includes.

## Areas to choose from

1. Start-up and the outer interpreter (`int`, `saccept`)
2. Compiler and defining words (`comp`, `getdoers`, control structures)
3. Errors (`catch`/`throw` in `basics`, `errore`, `DoError`)
4. Colon fallbacks (`kernel/prim.fs`): which are used, which are slow
5. C64 layer (`c64io`, `c64dos`, `softuart`, `c64file`): checked off
   2026-12-25 without a written review; the user learned it while we
   built it
6. The leaves (`c64dos`, `environ`): base image or disk. Closed
   2026-12-25: `environ` stays built in; `c64dos` not revisited
