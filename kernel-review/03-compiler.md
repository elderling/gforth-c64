# Area 2: the compiler and defining words (2026-12-25)

Files: `kernel-ec/comp.fs`, `getdoers.fs`, `cbr.fs`, `cloop.fs`, and the
`Code: :do...` handlers in `arch/6502/prim.fs`. The loop that feeds the
compiler is in area 1 (`01-startup-interpreter.md`).

## 1. What it does

**Compiling** is adding bytes to the end of the dictionary. `here` is the
end; `,` and `c,` add a cell or a byte and move it on. There is no
separate compiler output and no optimiser.

### A word in memory

    : sq  dup * ;

    link | count+flags | name | code field | body ...
    2    | 1           | "sq" | 2          | xt of dup, xt of *, xt of ;s
                              ^
                              xt = address of the code field

- An **xt** (execution token) is the address of a word's code field.
- The **code field** holds the address of the machine code that runs this
  kind of word (its **handler**, Forth's word is "doer").
- The body of a colon word is a list of xts, the **thread**.
- Flags share the count byte: `$80` not an alias, `$40` immediate, `$20`
  compile-only. So a name has at most 31 characters.
- `header,` starts on an even address. `Next` relies on even threads.

### `:` to `;`

```mermaid
flowchart TD
    A[": name"] --> B["header, : link = -1 (hidden), flags, name"]
    B --> C["cfa, : code field = :docol"]
    C --> D["] : parser1 = compiler1, state = -1; leave 0 on the stack"]
    D --> E["each word: append its xt, or run it if immediate"]
    E --> F["; : check the 0 is on top, append ;s"]
    F --> G["reveal: link the name into one of 16 chains"]
    G --> H["[ : back to interpreting"]
```

Until `reveal`, searching does not find the new word, so a new `foo` can
call the old `foo`. `recurse` compiles the word being defined.

The `0` left by `:` is the whole syntax check. `if`, `begin` and `do`
leave an address, never 0. If one is not closed, `;` finds its address on
top instead of the 0 and says `unstructured`.

### Immediate words: the compiler is in the dictionary

`compiler1` knows no syntax. It appends every word it finds, except
**immediate** ones, which it runs. `if`, `do`, `."`, `;` are ordinary
immediate words. You can write your own.

`postpone x` means "do later what the compiler would do with `x` now":
for a normal word, compile it when my word runs; for an immediate word,
compile it into my word.

### Control structures: leave a hole, fill it later

    : t  if ." y" then ;

    ?branch | hole | (.") 1 y | ...
              ^                ^
              |                +-- then: here
              +-- if leaves this address on the stack

`then` writes the distance into the hole. `begin ... until` is the other
way round: `begin` remembers an address and `until` writes a distance
back to it. The data stack holds these addresses while compiling, which
is why structures nest without any extra table.

`leave` cannot use the stack (there can be many, inside `if`s). It
compiles `branch -1`. At `loop`, `done` reads through the loop body for
`branch` followed by `-1` and fills each one.

### Defining words

Each kind of word is a header, a handler in the code field, and data.

| Defining word | Handler | Running the word |
|---|---|---|
| `:` `:noname` | `:docol` | runs the thread |
| `constant` | `:docon` | pushes the stored value |
| `value` | `:dovalue` | pushes the stored value; `to` changes it |
| `create` `variable` | `:dovar` | pushes the address of the data |
| `defer` | `:dodefer` | runs the word whose xt is stored |
| (field) | `:dofield` | adds the stored offset |
| `does>` child | a stub | pushes the data address, runs the `does>` part |

`getdoers.fs` finds each handler's address by reading the code field of a
word already known to be of that kind (`bl` is a constant, so its handler
is `:docon`).

`alias` is different: no code field, the header holds another word's xt.

### `does>`

    : const  create , does> @ ;
    7 const seven

    const:  ... create , (;code) | JSR :dodoes, 0 | @ ;s
                                 ^ stub            ^ thread
    seven:  header | code field --+ | 7

```mermaid
flowchart LR
    S["seven's code field"] --> J["stub in const: JSR :dodoes"]
    J --> P["push the address of the 7"]
    P --> T["run the thread after the stub: @"]
```

`does>` changes the latest word's code field, so it is meant to follow
`create`.

### `marker`

`marker m` remembers `here`, `udp`, the search order and the `find-name`
hook. Running `m` puts them back and cuts every word list and the list of
included files back to the old `here`. It then runs `(forget)`, a hook
where a library undoes what it changed outside the forgotten code.

## 2. Why it is like this

| Choice | Reason | How known |
|---|---|---|
| Immediate words instead of a parser | Traditional Forth; the user can extend the language | inferred |
| New headers and `leave` holes hold -1 | Flash memory: erased cells read all ones and are written once | inferred; `cloop.fs` says "this works with flash" |
| `done` searches the loop instead of chaining the holes | Same: nothing is rewritten | inferred |
| JSR stub for `does>` | Keeps the code field one cell | stated, `:dodoes` comment |
| A failed definition keeps its bytes | Rolling back costs more than it gives | stated, `comp.fs` |
| State-smart `is`, `action-of` | `interpret/compile:` is not Forth 2012 | stated, `comp.fs` |
| `marker` restores only the `find-name` hook | The only one a marker could break when it was written | stated, `comp.fs` |
| Many `has? flash` / `has? rom` branches | One source for several targets; all off here | stated, `mach.fs` flags |

## 3. What it supports later

- Self-hosting: everything here is what compiles Forth on the C64.
- Overlays: `marker` is the existing way to drop code. An overlay must
  also undo any hook it set (see the bug below).
- `compile,` is deferred, so another code generator could be put there.

## 4. Bugs and oddities (tried in the simulator)

| Input | What happens | Kind |
|---|---|---|
| `marker m  include ramfs  m`, define more, then `open-file` | **crash** | bug in our library |
| `: x leave ;  x` (no loop) | **crash** | standard calls it undefined; no error message |
| `: x if leave then ;  x` | **crash** | same |
| `marker m  : u ... ;  ' u is emit  m` | **crash** | expected: Gforth does not restore deferred words either |
| `: x case ;` | accepted, leaves a number on the stack | the `0` check cannot see `case`, which also leaves 0 |
| `: x if case ;` | accepted, an unfinished `if` inside | same cause |

**`marker` and `ramfs` (fixed).** `ramfs.fs` points `open-file`,
`close-file` and `read-line` at its own words. `m` removed those words
but left the three pointing at them; it seemed to work until new
definitions overwrote the old code. Now `ramfs.fs` adds itself to
`(forget)` and puts the three back (tests `rfforget`, `rfkeep`).

**`leave` outside a loop.** The `-1` is never filled, so `branch` jumps
by -1 into the middle of itself.

Also possible, not tried: `done` could mistake text inside a loop (a
string holding the same four bytes) for a `leave` hole. It would take a
deliberate string.

Not problems: `if` typed at the prompt, `:` with no name, a 32-character
name, unclosed `if` or `do`, `immediate` after `:noname`, `recurse` in
`:noname`, `leave` after a string of odd length. All behaved.

## 5. Words with no caller

Found by searching `kernel-ec/` and `arch/6502/` by name. Bytes were
measured by building without each one.

| Word | Bytes | Done | Note |
|---|---|---|---|
| `(compile)` | 68 | removed | only printed "use POSTPONE instead" |
| `ctoggle` | 24 | removed | flag helper; `cset` and `creset` are used |
| `,"` | 18 | removed | helper: store a string up to `"` |
| `warnings` | 16 | removed | a switch nothing read |
| `defers` | 20 | kept | user word: compile what a deferred word does now |
| `[(')]` | 16 | kept | like `[']`, giving the name token |
| `const` | 12 | kept | kernel source writes it as a label (`int.fs`) |

`' , is compile,` is also written twice. That costs no bytes (the line
runs on the PC while building).

## 6. Decisions (2026-12-25)

1. **`leave` outside a loop: intentional.** Not checked, like the missing
   stack checks (`02-errors.md`). Commented in `cloop.fs`.
2. **`ramfs` and `marker`: fixed with a `(forget)` hook** (about 20
   bytes). A `marker` inside `ramfs.fs` would not have worked: the one
   that crashed was made before `ramfs` was loaded. Saving the three
   hooks in every marker would have cost 78 bytes.
3. **Four unused words removed** (126 bytes).

The image went from 21789 to 21681 bytes.
