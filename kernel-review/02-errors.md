# Area 3: errors (2026-12-25)

Files: `catch throw abort ?stack` in `kernel-ec/basics.fs`, `DoError` and
`quit` in `kernel-ec/int.fs`, `kernel-ec/errore.fs`, `abort"` in
`kernel-ec/quotes.fs`. This is area 3 of `../KERNEL-MAP.md`; it follows
`01-startup-interpreter.md`.

## 1. What it does

### The idea

`CATCH` puts a bookmark on the return stack. `THROW` jumps back to the
newest bookmark, however deeply the program has gone since. It is what
other languages call try and throw, except that what is thrown is only a
number.

    ' risky CATCH     ( -- 0 )      risky finished normally
                      ( -- code )   something did code THROW

    0 THROW does nothing.

### The whole path of an error

```mermaid
flowchart TD
    E["a word finds a problem"] --> T["code THROW"]
    T --> H{"newest CATCH"}
    H -->|"your program's"| P["your code gets the number"]
    H -->|"evaluate or include"| R["restore the input source, close the file, THROW again"]
    R --> H
    H -->|"quit, the last one"| D["DoError: show the line, then the message"]
    D --> C["empty the data stack, interpret state, next line"]
```

### How the bookmark works

`handler` is a variable holding the position of the newest bookmark.

    return stack after CATCH            handler
    +---------------------------+          |
    | where CATCH returns to    |          |
    | previous handler          |          |
    | data stack depth          | <--------+
    +---------------------------+
    | the word being caught,    |
    | and everything it calls   |
    +---------------------------+

`THROW` cuts the return stack back to `handler`, restores the old
`handler` and the data stack depth, and leaves the code on top. Cutting
the return stack is the whole jump: the calls above the bookmark are
simply forgotten.

```mermaid
flowchart LR
    subgraph CATCH
        A["save handler"] --> B["save data stack depth"] --> C["handler = here"] --> D["run the word"] --> F["no error: drop both, leave 0"]
    end
    subgraph THROW
        G["return stack = handler"] --> I["restore handler"] --> J["restore depth"] --> K["leave the code"]
    end
```

Only the **depth** of the data stack is restored, not its contents. After
a catch, cells below the code may hold anything the word left there.

One `CATCH` costs 6 bytes of return stack while it is active.

### Who raises what

| Code | Meaning | Raised by |
|---|---|---|
| -1 | `abort` | `basics` |
| -2 | `abort"` | `basics`, message kept in `"error` |
| -4 | stack underflow | `?stack`, run between words by `interpret` |
| -8 | dictionary full | `allot` |
| -13 | undefined word | `int` |
| -14 | compile-only word typed at the prompt | `int` |
| -16, -19 | empty name, name too long | `int` |
| -18 | string too long | `int`, `quotes` |
| -37, -38 | file error, no such file | `c64io` |
| -56 | `quit` from inside `include` or `evaluate` | `quit` |
| -49, -50 | search order | `order.fs` (disk) |
| -24, -59 | region allocator | `alloc.fs` (disk) |
| -79 | `substitute` | `substitute.fs` (disk) |
| -2048 | `'` on a compile-only word | `int` (a Gforth code, not Forth 2012) |

`unstructured` (an `if` without `then`, and so on) is `abort"`, so it is
a -2.

### What you see

    1 2 nosuch<<< error #-13

`DoError` prints the line up to where reading stopped, `<<<`, then the
message. For -1 (`abort`) it prints nothing at all. For -2 the message is
your `abort"` text, or nothing if none was given. For anything else it
is `error #n`: `errore.fs` can hold a list of texts, but the list is
empty in this build. An error inside an included file first prints
`line N:` and that line, once for each level of nesting.

## 2. Why it is like this

| Choice | Reason | How known |
|---|---|---|
| `CATCH THROW` as two short colon words | The `has? os` off branch; the full version is deferred and has hooks for an operating system | the branch is visible in `basics.fs`; intent inferred |
| Errors are numbers | Forth 2012 defines the codes | standard |
| `THROW` drops one cell after restoring the depth | `CATCH` saves it with the word to run still on the stack; we fixed this | stated, commit 6ff71ee |
| No message texts | The texts cost RAM, and upstream's kernel also starts with an empty list | inferred |
| `-56` for nested `quit` | So files get closed (area 1) | stated, `int.fs` |
| Underflow checked only between words | A check in every primitive would slow all code | inferred |

## 3. What it supports later

- Self-hosting and overlays need `CATCH` and `THROW` unchanged.
- REU and disk code can clean up after itself by the same pattern as
  `include`: catch, release, throw again.
- Message texts could be added later, in the image or from disk, without
  changing anything that throws. Estimate: about 450 bytes for twenty
  texts. A disk library would cost nothing until loaded.

## 4. Bugs and oddities

Found in the simulator. 1 and 2 are fixed (2026-12-25, 36 bytes, checked
in the simulator and VICE); the rest are unchanged.

| # | Input | What happens | Forth 2012 | Fix cost |
|---|---|---|---|---|
| 1 | `-2 throw` with no `abort"` before it | **fixed**: typed an old message or garbage; now no text | shows no particular text | done |
| 2 | `abort` | **fixed**: printed `error #-1`; now silent, also from a file | prints nothing | done |
| 3 | a definition that fails to compile | its bytes stay used (22 for `: y 1 2 3 4 nosuch`); the name stays hidden | not specified | small to medium |
| 4 | more than about 57 cells on the data stack | crash | -3 is defined, checking is optional | a check costs speed |
| 5 | recursion deeper than about 120 (`: r dup if 1- recurse then ;`: 120 works, 126 crashes) | crash | -5 is defined, checking is optional | a check costs speed |
| 6 | `: z drop drop drop 5 . ; z` | runs, and reports -4 only afterwards | same | see below |
| 7 | `1 0 / .` | prints -1 | left open | small, slows division |

About 6, confirmed in VICE (2026-12-25). The data stack starts at `$8E`
and grows down, so `drop` on an empty stack moves the pointer up, and the
next push writes into the KERNAL's zero page from `$90`. `?stack` reports
the -4 only after the damage is done.

| Typed, on an empty stack | Result |
|---|---|
| `: a drop drop drop 1234 ;` then `a` | -4; 1234 is now in `$92/$93`; no visible harm |
| `: b` with seven `drop`s, then `4 ;`, then `b` | 4 lands in `$9A`, the KERNAL's current output device (printer): the screen goes silent for good, reset needed |

One `drop` too many is harmless (`$8E/$8F` is ours); two or more, followed
by a push, are not.

An endless loop cannot be interrupted: no key raises an error, and
RUN/STOP-RESTORE leaves Forth (`prim.fs`).

The variable `errorhandler` (`vars.fs`) has no user in the C64 build.

## 5. Decisions and open concerns

Decided (2026-12-25): 1 and 2 fixed. 3 left as it is; the reasons are at
`:` in `kernel-ec/comp.fs`. To get the memory back, start a file with
`marker -work` and type `-work` before loading it again.

Decided (2026-12-25): 4 to 7 are intentional tradeoffs and stay as they
are. Each has its reason written at the code.

| # | Behaviour kept | Why | Reason is at |
|---|---|---|---|
| 4 | data stack overflow is not checked | a check costs speed on every push; optional in Forth 2012 | `arch/6502/zero.fs` |
| 5 | return stack overflow is not checked | a check slows every colon word call; optional | `c64-cold`, `arch/6502/prim.fs` |
| 6 | underflow in a definition can write to KERNAL zero page | a full check slows every `drop`; a gap costs 8 cells and is partial | `arch/6502/zero.fs` |
| 7 | `1 0 / .` prints -1 | left open by Forth 2012; a test costs every signed division | `/modf`, `kernel/prim.fs` |

Also noted: an endless loop cannot be interrupted, message texts could be
added later (section 3), and `errorhandler` in `vars.fs` is unused.
