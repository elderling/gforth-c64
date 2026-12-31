# Floating point plan

**Status (2026-12-31): backlog, lowest priority.** The ROM plan below
is one option, not a decision (see "Analysis").

Forth 2012 Floating-Point word set on the C64, using the BASIC V2 ROM
routines, loaded with `include float`. Nothing is added to the kernel.
Planned 2026-12-30; no code written yet.

## Zero page

Measured by running the ROM routines in a throwaway 6502 interpreter
and logging every zero page write (ten sample values, and all pairs of
them for two-operand routines), checked against a static trace.

| Bytes     | Ours                              | Written by                  |
|-----------|-----------------------------------|-----------------------------|
| $02-$06   | ip, JMP opcode, W low             | nothing: safe               |
| $07       | W high                            | INT, powers, trig: harmless |
| $08-$11   | N, wpshd, up low                  | nothing: safe               |
| **$12**   | **up high**                       | **SIN COS TAN**             |
| $1B-$8E   | data stack                        | see below                   |
| $22-$2A   | stack, deeper than 50 cells       | most routines               |
| $47-$72   | stack, deeper than 13 cells       | most routines               |

$49-$4A appears only in the static trace; it is saved anyway.
RND also writes $8B-$8F (the first two stack cells). It is not a
standard word and is left out.

FIN (ROM text to number) calls CHRGET at $73, which the data stack has
overwritten. Do not use it.

So the port and the ROM do conflict, but only while a ROM routine is
running. Nothing needs to move. Each call does:

1. save $12, and whatever live stack lies in $22-$2A and $47-$72
   (from the stack pointer X upward; nothing if the stack is shallow);
2. load the operands into FAC ($61) and ARG ($69);
3. switch BASIC ROM in, call, switch it out;
4. copy the result out of FAC, restore the saved bytes.

The data stack cannot be used between 1 and 4: it overlaps FAC.

## Memory and banking

```
$02A7-$02FF  trampoline (unused by KERNAL and by us), copied at load
$A000-$BFFF  our dictionary (RAM) <-> BASIC ROM (during a call only)
dictionary   library code, FP stack, 54 byte save buffer
```

The library may sit above $A000, where the ROM hides it during a call.
So the only code that runs with the ROM in is the trampoline (about 40
bytes) at $02A7, and all copying to and from FAC/ARG happens with the
ROM out. That is why the ROM's MOVFM/MOVMF are not used.

ROM errors go through the vector at $0300. Point it into the
trampoline: restore the hardware stack pointer, switch the ROM out,
return a code. The caller restores zero page, then throws:

| ROM error        | Forth throw |
|------------------|-------------|
| division by zero | -42         |
| overflow         | -43         |
| illegal quantity | -46         |

Underflow gives 0 silently.

## Design

- Format: the ROM's own, 5 bytes (8 bit exponent, 32 bit mantissa),
  about 9 digits, range about 1.7E38.
- Separate FP stack, 16 deep (standard minimum 6), with a `DefaultValue`
  style override. Underflow is checked in the library (-45), since the
  kernel's `?stack` cannot see it.
- Number input: hook `interpreter-notfound1` and `compiler-notfound1`
  (already deferred). Recognized only when BASE is 10, with an `E`, as
  the standard says. `(forget)` must undo the hooks (see `ramfs.fs`).
- Two files, so trig is paid for only if used: `kernel-ec/float.fs`
  and `kernel-ec/floatext.fs`, each a `library-file` in `manifest.fs`.
- Written with `include asm`, which is itself a load-time and
  dictionary cost. Measure it in stage 1.

## Stages

Each is one chunk: test, update `inventory/words.tsv`, report.

1. **ROM call layer.** Trampoline, zero page save/restore, error
   vector, `F+ F- F* F/`. Test with the stack at 1, 20 and 57 cells,
   check `up` after a SIN, force each error. Update the KNOWN RISK
   note in `zero.fs`. Settle testing: can `sim.py` load the real ROMs
   (BASIC at $A000, KERNAL $E000-$E4FF collides with the stand-in)?
   If not, FP cases are VICE only.
2. **Stack and memory words.** `FDUP FDROP FSWAP FOVER FROT FDEPTH F@
   F! FVARIABLE FCONSTANT FLITERAL FLOATS FLOAT+ FALIGN FALIGNED
   FNEGATE FABS`. These need no ROM.
3. **Compare and convert.** `F0< F0= F< FMIN FMAX D>F F>D S>F F>S FLOOR
   FROUND FTRUNC`. `FROUND` rounds halves to even.
4. **Text.** `>FLOAT` (collect an integer mantissa, then one multiply or
   divide by a power of ten, so rounding happens once), number
   recognition, `REPRESENT` (from the ROM's FOUT, which writes at
   $0100, the far end of the return stack), `F. FS. FE. PRECISION
   SET-PRECISION`.
5. **floatext.** `FSQRT F** FEXP FLN FLOG FALOG FSIN FCOS FTAN FATAN
   FSINCOS`, then in Forth on top of these `FATAN2 FASIN FACOS`, the
   hyperbolics, `FEXPM1 FLNP1 F~ FVALUE FFIELD:`.

## Left out

`SF!`, `DF!` and relatives store IEEE formats. They could be converted,
but are not planned; record that in `words.tsv`.

## Costs and limits

Approximate ROM cycles, without our overhead (about 1 MHz clock):

| F+ F- | F*   | F/   | FEXP FLN | FSIN FCOS | FTAN FATAN | FSQRT |
|-------|------|------|----------|-----------|------------|-------|
| 200   | 2300 | 2500 | 22000-26000 | 27000  | 40000-48000| 52000 |

`F+ F* F/ FSQRT FEXP FLN FSIN` were re-measured with random inputs
(round numbers made `F*` look twice as fast); the rest were not.

- A shallow stack makes the save cost only a few dozen cycles. A deep
  one can cost more than an `F+` itself.
- `FSQRT` is slow because the ROM computes x^0.5. A Newton iteration
  is a later option.
- ROM multiply bug, reproduced 2026-12-30: if the FAC operand has
  mantissa bytes 2 and 3 zero and byte 4 nonzero, the product is off
  by up to about 230 units in the last place. The same value in ARG is
  fine, so `F*` can swap the operands (both affected stays wrong).
- Measured otherwise: `+ - * /` within half a unit (5000 random pairs
  each); SIN worst 6, EXP 2, LOG 1, SQR 27 units (400 inputs each).
- `FEXPM1` and `FLNP1` built from `FEXP` and `FLN` lose precision near
  zero, which is what they exist to avoid. Do them properly or leave
  them out.

## Open

- Does an error or `ABORT` need to empty the FP stack here, and what
  hook would do it? The kernel is built without `has? floating`.
- `ENVIRONMENT?` queries (`FLOATING-STACK`, `MAX-FLOAT`): `environ` is
  built in.

## Analysis (discussion of 2026-12-31, nothing decided)

Each claim is tagged with where it comes from:
**[M]** measured, **[C]** calculated, **[E]** estimate or guess,
**[R]** recalled from memory, not checked,
**[J]** judgment.

### What we are weighing

Small RAM cost, little code to write, reasonable calculate time,
portability to other 6502 machines, and behavior that users of modern
spreadsheets find unsurprising. No format wins all of them [J].

The user dislikes the ROM route's zero page cost: save and restore,
a 54 byte buffer, a trampoline, an error vector, none of it portable.
Nothing moves permanently, and with a shallow stack the save costs
only a few dozen cycles [E]. Not every 6502 machine of the period has
Commodore's BASIC floats [R].

### Options

| Option | For | Against |
|--------|-----|---------|
| ROM 5 byte floats, full plan | Already written; trig and logs; about 9 digits | C64/CBM only; zero page juggling; cents need rounding |
| ROM floats, `+ - * /`, compare, I/O only | Less code | Same, without the functions |
| Own decimal float | Portable; 0.1 exact; "works like a calculator" | All ours to write and test; trig is much work |
| Own 4 byte binary (Wozniak-Rankin, 1976) | Small; 6-7 digits [R] | Cents need rounding; license not checked |
| Scaled integers (32 bit cents) | Exact and fast; `M*/` in `double.fs` | About +-21 million [C]; program tracks the point |
| IEEE half | 2 bytes; for bulk data storage only | About 3 digits, maximum 65504 |

Half examples [C]: 1234.56 stores as 1235, 100.10 as 100.125,
2048+1 as 2048.

A decimal float of 10 digits with exponent +-63 fits 6 bytes [C]. It
is still rounded: 1/3*3 gives 0.9999999999.

### Calculate time at 1 MHz

500 formula cells (400 add, 100 multiply), plus 1500 cycles a cell to
fetch operands and store [E]. Totals [C] from these inputs:

| Arithmetic | Add / multiply, cycles | Calculate |
|------------|------------------------|-----------|
| ROM | 200 / 2300 [M] | about 1.1 s (no zero page save) |
| Own decimal, assembler | 1000 / 8000 [E] | about 2 s |
| Own decimal, high-level Forth | 15000 / 100000 [E] | about 17 s |

The user would accept a slower calculate for smaller non-ROM code.
High-level Forth is for prototyping only [J].

### Portable route, if taken

1. Pick the format; write it in high-level Forth and test it.
2. Recode shifting, normalizing and the mantissa multiply in assembler.
3. Keep the standard word names (`F+ F@ FLOATS` ...), so a C64 build
   could still use the ROM. Saved binary values would not carry over.

Suggested first measurement: a small decimal `F+` and `F*`, for real
size and speed, before starting either route [J].

### Swapping formats

The standard words hide the format. Deferred words can switch it at
load time (easy) or during a session (moderate): use a separate number
stack and `/float`, never a fixed size; convert stored values and
recompile constants. Widening adds no precision; recalculate from the
entered text. Mixing formats at once needs type tags (hard) [J].

### Money and binary rounding

Excel and LibreOffice use IEEE double for every number, tagging only
the kind of value (number, text, logical, error) [R]. Cents can still
go wrong at equality tests, half cents and near-zero differences [R].
With the ROM's 9 digits, round money at each step; a sum of a thousand
entries near a million could be off by several cents [E].

### Older approaches (1950s to 1970s) [R]

| Approach | Idea | Appeal here | Drawback |
|----------|------|-------------|----------|
| Decimal (BCD) float: calculators such as the HP-35 | Decimal digits, decimal exponent | Cents exact; 6502 has a decimal mode | Our own code; multiply and divide likely slow |
| Radix 100: TI-99/4A | Each byte holds 00-99; 8 bytes, 13-14 digits | Decimal, and shifts whole bytes | 8 bytes; precision varies by a digit |
| Integers as floats: Burroughs B5000 | Mantissa is an integer; exponent 0 means a plain integer | Whole numbers stay exact with no type tag; with a decimal exponent, cents too | Alignment and normalizing rules are ours to write |
| Wozniak and Rankin, 6502, 1976 | 4 bytes: 8 bit exponent, 24 bit mantissa | Small, published 6502 source | 6-7 digits, binary |
| Hexadecimal float: IBM System/360 | Exponent counts powers of 16 | Shifts by nibbles | Precision wobbles by up to 3 bits |
| Block floating point | One exponent shared by a whole array | A column becomes integer arithmetic | Small values lose digits beside large ones |
| Logarithmic numbers | Store the logarithm | Multiply and divide become add and subtract | Add and subtract need big tables (REU?) |

CORDIC (1959) is not a format but a shift-and-add method for trig,
usable with several of these.

Of these, an integer mantissa with a decimal exponent (B5000's idea)
keeps whole numbers and cents exact and still has range [J].
VisiCalc used its own decimal arithmetic [R].
