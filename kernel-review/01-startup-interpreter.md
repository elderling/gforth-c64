# Area 1: start-up and the outer interpreter (2026-12-25)

Files: `kernel-ec/int.fs`, `kernel-ec/saccept.fs`, `c64-cold` in
`arch/6502/prim.fs`. Some words used here live in `comp.fs`, `basics.fs`
and `c64io.fs`. Map of all files: `../KERNEL-MAP.md`.

The **outer interpreter** is the loop that reads text and acts on each
word. (The **inner interpreter**, `Next`, runs compiled words.)

## 1. What it does

### The whole thing on one page

    power on
       |
    c64-cold        machine code: stacks, BASIC ROM off, charset
       |
    boot            reset the stacks and the input buffer
       |
    cold            print the banner
       |
    quit <------------------------------------+
       |  CATCH                               |
    (quit)     read a line, interpret, "ok"   |
       |                                      |
       +---- error (THROW) ---> DoError ------+

### Start-up

```mermaid
flowchart TD
    A["c64-cold (prim.fs, assembler)"] -->|"sets the instruction pointer to boot"| B["boot"]
    B --> C["sp0 = data stack base"]
    C --> D["clear-tibstack: input buffer = tib0, empty"]
    D --> E["rp0 = return stack base"]
    E --> F["cold"]
    F --> G["bootmessage (deferred, normally prints the banner)"]
    G --> H["quit (never meant to return)"]
```

Nothing called `boot`, so there is nowhere to return to. That matters in
section 4.

### The top loop: `quit` and `(quit)`

```mermaid
flowchart TD
    Q["quit: empty return stack, clear input buffer"] --> L["[ : go to interpret state"]
    L --> C{"CATCH 'quit"}
    C --> R["(quit): print newline, REFILL"]
    R -->|"got a line"| I["interpret"]
    I --> P["print ok, or compiled"]
    P --> R
    I -.->|"THROW -56: nested quit"| S2["clear input buffer, keep quiet"]
    S2 --> L
    I -.->|"any other THROW"| E["DoError: show the line and the message"]
    E --> S["empty the data stack, clear input buffer"]
    S --> L
```

`CATCH` marks a place to come back to. `THROW` jumps back to the nearest
mark. `quit` sets the outermost one.

### Reading: what the "input source" is

The interpreter never looks at the keyboard or a file directly. It looks
at three things: where the text is, how long it is, and how far it has got.

    >tib ----> : sq dup * ;  7 sq .
               ^          ^
               |          |
               |          +-- >in   offset of the next unread character
               +------------- SOURCE = address >tib, length #tib

`(source-id)` says where more text comes from:

| `source-id` | Source | What `REFILL` does |
|---|---|---|
| 0 | keyboard | `accept` a line into the buffer |
| -1 | `evaluate` string | returns false |
| file number | `include` | reads the next line (`c64io.fs`) |

### `interpret`: one word at a time

```mermaid
flowchart TD
    A["?stack: check for underflow"] --> B["parse-name: take the next word"]
    B -->|"nothing left"| Z["return"]
    B --> P["parser1 (deferred)"]
    P --> A
```

`parser1` holds one of two routines. Which one is what "interpret state"
and "compile state" mean here.

                  ]  (also :)
    interpreter1 ------------> compiler1
    state = 0    <------------ state = -1
                  [  (also ;)

```mermaid
flowchart TD
    W["a word"] --> F{"in the dictionary?"}
    F -->|"yes, interpreting"| X["get its xt, execute it"]
    F -->|"yes, compiling"| M{"immediate?"}
    M -->|"yes"| X
    M -->|"no"| C["append it to the definition"]
    F -->|"no"| N{"a number?"}
    N -->|"yes, interpreting"| S["leave it on the stack"]
    N -->|"yes, compiling"| L["compile it as a literal"]
    N -->|"no"| E["THROW -13: undefined word"]
```

An **xt** (execution token) is the handle used to run a word.

- Dictionary lookup: `find-name` (deferred) picks one of 16 chains by
  hashing the name, then walks it (`(f83find)`, machine code). The
  dictionary is tried before the number.
- Numbers (`s>number?`): prefixes `#` `&` decimal, `$` hex, `%` binary,
  `'c'` a character; a `.` makes a double-cell number.

### Nesting: `evaluate` and `include`

Both switch the input source, run `interpret`, and switch back.

```mermaid
sequenceDiagram
    participant K as keyboard line
    participant E as evaluate / include
    participant I as interpret
    K->>E: s" 1 2 +" evaluate
    Note over E: push-file saves source-id, buffer, length and >in
    E->>I: CATCH interpret (new source)
    I-->>E: done, or THROW code
    Note over E: pop-file restores the saved source
    E-->>K: THROW the code again (0 does nothing)
```

The saved values go on the return stack, so nesting needs no extra table.
`include` adds its own layer (line buffer, open file, "line N:" report).

### The line editor: `accept`

Reads keys until Return. Delete erases one character, a full buffer beeps,
and other control codes, Ctrl-D among them, are dropped.

## 2. Why it is like this

| Choice | Reason | How known |
|---|---|---|
| One deferred `parser1` swapped by `[` `]` | No `state` test for every word, one `interpret` for both states | inferred |
| `quit` wraps the loop in `CATCH` | One place reports every uncaught error | inferred |
| `word` copies to `here` with a trailing blank | Standard `word` must return a counted string | stated in a comment |
| Simple input variables, not Gforth's input objects | `new-input` is off: "disables object oriented input" | stated, `mach.fs` |
| 16 dictionary chains | Faster loading | stated, commit 7ef01e5 |
| Fixed input buffer `tib0` | Not found | unknown |

`source-id` and file `REFILL` are ours (commit d3fce83); upstream's
embedded `refill` only read the keyboard.

## 3. What it supports later

- Self-hosting and overlays need this loop as it is.
- A saved dictionary would hook in at `boot`, before `cold`.
- `bootmessage` and `'quit` are ready-made hooks for a program that starts
  itself.

## 4. Bugs found, and what was done (2026-12-25)

| Input | Before | Now |
|---|---|---|
| `s" quit" evaluate` | crash | back to the prompt |
| `quit` in an included file | crash | files closed, back to the prompt |
| Ctrl-D at the prompt | crash | ignored |
| `bye` | did nothing | resets the machine (ends in BASIC) |

The crashes had one shape: the top loop ended, and on the C64 there is
nothing to return to.

### How `quit` works now

```mermaid
flowchart TD
    Q["quit"] --> S{"source-id = 0?"}
    S -->|"yes: keyboard"| R["empty return stack, restart the loop"]
    S -->|"no: nested"| T["THROW -56"]
    T --> U["each include or evaluate restores its source, closes its file"]
    U --> V["top loop: no message"]
    V --> R
```

Two limits of the nested case, both short of Forth 2012:

- A program's own `catch` receives the -56 and can stop the `quit`.
- The data stack is not kept: it goes back to the depth the top loop
  started with, normally empty.

The banner no longer says to type `license`: that word is not in the
build (it is in `kernel-ec/license.fs`).

## 5. Unused words (removed 2026-12-25)

None had a caller in the C64 image. Removing them and `#eof` (the code for
Ctrl-D) took 226 bytes off the image. Upstream's versions are still in git
history; `kernel/int.fs` has `number`, `(number?)`, `do-execute` and
`do-find`.

| Word | File | Likely made for | How known |
|---|---|---|---|
| `do-execute` | `int.fs` | Lets a C program run a Forth word, then leave | stated: "C calling us"; `kernel/main.fs` stores its address in the image header for the C engine |
| `do-find` | `int.fs` | The same, for looking a word up by name | as above |
| `refill-loop` | `saccept.fs` | Loading source typed by a PC over a serial line: it sends code 3 to ask for the next line | inferred from "simple include for terminal.fs" and the commented-out `included` below it |
| `number` | `int.fs` | The old way to convert text: counted string in, stops with `?` on failure | inferred (pre-standard Forth had `NUMBER`) |
| `(number?)` | `int.fs` | The same conversion, returning a flag; only `number` calls it | inferred |
| `s>number` | `int.fs` | Conversion with no success flag | stated: "don't use this" |
| `dec.` | `int.fs` | For typing: print in decimal whatever `base` is | inferred |
