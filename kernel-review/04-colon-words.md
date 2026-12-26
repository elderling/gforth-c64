# Area 4: standard words written in Forth (2026-12-25)

A **colon word** is defined in Forth (`: name ... ;`): running it steps
through a list of other words. A **code word** (primitive) is machine
code.

Of the 219 standard words `inventory/words.tsv` lists as built, 157 are
colon words (asked of the image in the simulator: does the word's code
field match that of a known colon word?). Most belong to areas 1 to 3
(interpreter, compiler, errors) or to the C64 layer (area 5). This file
covers the ones from `kernel/prim.fs`, about 44.

## 1. What it does

`kernel/prim.fs` has a Forth definition for nearly every primitive. A
port writes some of them in assembler; the build compiles only the rest.

```mermaid
flowchart LR
    A["arch/6502/prim.fs: code words"] --> U{"undef-words: already defined?"}
    B["kernel/prim.fs: colon words"] --> U
    U -->|"yes"| S["skip the colon word"]
    U -->|"no"| C["compile it"]
```

    code  (fast)        1+  swap  +  -  cmove  (loop)  um*  um/mod
    colon (Forth)       nip tuck negate max < * cells fill cmove> (+loop)

The colon words build on each other, so one call can be several levels:

    max -> 2dup, <, if, swap, drop
    <   -> xor, xor, u<
    negate -> invert -> xor, then 1+

## 2. Why it is like this

| Choice | Reason | How known |
|---|---|---|
| Colon versions of primitives | A new port needs only a small set of assembler words to start | inferred |
| Compile only the missing ones | `undef-words` in `kernel-ec/main.fs` | stated, comment there |
| Which words got assembler here | Not found | unknown |

## 3. What it supports later

Any colon word can be replaced by a code word of the same name in
`arch/6502/prim.fs`; nothing else changes. So speed can be bought one
word at a time, and undone the same way.

## 4. Speed

The slowest by far is `+loop` (about 4000 cycles a step against 290
for `loop`), which also makes `cmove>`, and so an upward `move`, very
slow. The measurements and candidates are in `../GOALS.md`,
"Potential 6502 machine code optimizations".

## 5. Bugs and oddities

| Input | Before | Now |
|---|---|---|
| `-32768 0> .` | `-1` (true) | `0` |
| `-32768 0<= .` | `0` (false) | `-1` |

`0>` was upstream's `negate 0<`, and -32768 is its own negation. It is now
`0 >`. `0<=` is `0> 0=`, so it is fixed with it. `0>=` was
`negate 0<=`, right at -32768 only because two errors cancelled; it is
now `0< 0=`. Test: `zerocmp` in `loadtest.py`.

Also tried, correct: `abs max <` at -32768, floored `/ mod /mod */`,
`d2/` of negatives, `pick`, `within`, `compare`, `1 16 lshift`.

Oddities, both dealt with on 2026-12-25:

- `/ mod /mod */ */mod` and `r@` were **deferred** words. The cause is
  that `Alias` in `cross.fs` makes a deferred word, while `Alias` typed
  on the C64 makes a true second name. The division words are now
  defined under their own names, and `r@` is a primitive that jumps to
  the code of `i`. Each call saves about 35 cycles (`r@ drop` went from
  about 166 to 130).
- `faligned` was built in although there is no floating point. It is
  removed.

The image is 84 bytes smaller.

Other aliases in the kernel source are still deferred: `A!`,
`cfaligned`, `cfalign`, `A,`, `const`, `TO`, `parse-name` and others
(search `alias` in `kernel-ec/`).

## 6. Left for later

Code versions of slow words: a later phase (list in `../GOALS.md`).
