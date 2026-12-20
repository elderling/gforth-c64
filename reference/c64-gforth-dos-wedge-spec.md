# Clean-Room Commodore 64 IEC DOS Wedge Specification for GForth (`gforth-c64`)

## 1. Purpose & Design Goals

This document specifies **v0.1** of a clean-room, open-source IEC DOS Wedge implemented in Forth (and minimal 6502 `CODE` primitives where required) for the `gforth-c64` port.

* **Goal:** Provide a lightweight, interactive command-line shell inside GForth for querying IEC device status, listing directories non-destructively, sending drive/SD2IEC DOS commands, inspecting source files, and loading binary programs into memory.
* **Clean-Room Mandate:** Do **not** inspect, disassemble, copy, or reference proprietary ROM code or source code from JiffyDOS, Epyx FastLoad, Action Replay, or commercial cartridges. Implement strictly from publicly documented Commodore KERNAL jump-table routines and standard IEC bus protocol behavior.
* **Target Environment:**
  * Host: Commodore 64 running `gforth-c64` (`kernel-ec` / 6502 target).
  * Storage: Commodore 1541/1571/1581 or SD2IEC mass-storage devices on IEC bus (devices `8`–`15`).
  * Memory Budget: Target `< 3 KB` total dictionary footprint (code + headers + buffers).

---

## 2. User Command Interface (CLI Syntax)

The wedge supports two input modes so it works both out-of-the-box with standard Forth parsing and seamlessly with classic single-token Commodore wedge habits:

1. **Standard Forth Word Mode (Mandatory Baseline):** `@` is a standard Forth word that reads the remainder of the current input line (`0 PARSE` or `SOURCE` slice) and dispatches on its trimmed contents.
2. **Prefix-Hook Mode (Recommended Enhancement):** Hook the Forth dictionary lookup / `NOTFOUND` handler so any token beginning with `@`, `%`, or `/` is intercepted and routed to the wedge dispatcher without requiring a space after `@`.

### 2.1 Command Reference Table

| Command Syntax | Aliases / Spacing | Behavior | Underlying IEC Operation |
| :--- | :--- | :--- | :--- |
| `@` | `@` (empty line tail) | Read and display the active drive's error/status channel. | `OPEN` LFN `15`, `DEV#`, SA `15`, no name; `CHKIN` `15`; read via `CHRIN` until `CR` (`$0D`); `CLRCHN`; `CLOSE` `15`. |
| `@$` | `@ $`, `@$:pattern`, `@ $pattern` | Stream and print the directory listing without modifying BASIC/Forth RAM. | `OPEN` LFN `2`, `DEV#`, SA `0`, name `"$"` (or `"$:pattern"`); `CHKIN` `2`; parse binary directory stream; `CLRCHN`; `CLOSE` `2`. |
| `@#<n>` | `@ #8`, `@#9` | Set the active IEC device number (`8`–`15`). Reject out-of-range values with a clear message. | Store `<n>` into `VARIABLE DEV#`. Print active device confirmation (optional or silent). |
| `@<dos-cmd>` | `@ I0`, `@S0:FOO`, `@CD:DIR`, `@CD←` | Transmit a literal DOS command string to channel `15` of `DEV#`. | `OPEN` LFN `15`, `DEV#`, SA `15`, name `<dos-cmd>`; immediately `CLOSE` `15` (or send via `CHKOUT` `15` + `CHROUT` + `CR`). |
| `@T:<file>` | `@T <file>`, `@T:FOO.FS` | Print a `SEQ` or `PRG` text/Forth source file from `DEV#` to the console. | `OPEN` LFN `2`, `DEV#`, SA `2`, name `"<file>,S,R"`; `CHKIN` `2`; stream bytes to `EMIT` with pause/abort; `CLRCHN`; `CLOSE` `2`. |
| `%<file>` | `% <file>`, `%KERNL.PRG` | Load a binary (`PRG`) file to the 2-byte load address stored in its file header. | `SETLFS` LFN `1`, `DEV#`, SA `1`; `SETNAM` `<file>`; `LOAD` (`A=0`). Print start/end load addresses (`$AE/$AF`). |
| `/<file>` | `/ <file>`, `/PROG` | Load a file to the default BASIC start address (`$0801`). | `SETLFS` LFN `1`, `DEV#`, SA `0`; `SETNAM` `<file>`; `LOAD` (`A=0`). |

---

## 3. Architecture & Layered Implementation

Structure the implementation into four cleanly separated layers so an LLM agent can write, test, and verify each layer independently in VICE.

### Layer 1: KERNAL IEC Low-Level Bindings (`iec-kernal.fs`)

Wrap the standard Commodore 64 KERNAL jump-table routines (`$FF90`–`$FFEA`) as clean Forth `CODE` words (or `SYS`-style `ABI-CODE` wrappers matching `gforth-c64` calling conventions).

#### Required KERNAL Entry Points

| Routine | Address | Inputs (6502 Registers) | Outputs / Side Effects |
| :--- | :--- | :--- | :--- |
| `SETMSG` | `$FF90` | `.A` = control flags (`$00` = suppress KERNAL messages, `$80` = error msgs) | Sets `$9D` (`MSGFLG`). Set to `$00` inside wedge routines so KERNAL prints don't corrupt Forth screen output. |
| `READST` | `$FFB7` | None | `.A` = IEC status byte (`$90`). Bit 6 (`$40`) = EOI/EOF; Bit 7 (`$80`) = Device Not Present / Timeout. |
| `SETLFS` | `$FFBA` | `.A` = Logical File #, `.X` = Device #, `.Y` = Secondary Addr | Stores file parameters in `$B8`, `$BA`, `$B9`. |
| `SETNAM` | `$FFBD` | `.A` = Filename length, `.X` = Addr low, `.Y` = Addr high | Stores filename descriptor in `$B7`, `$BB/$BC`. |
| `OPEN` | `$FFC0` | Parameters set via `SETLFS` & `SETNAM` | Opens logical file. Carry set on error (`.A` = KERNAL error code). |
| `CLOSE` | `$FFC3` | `.A` = Logical File # | Closes logical file and restores bus state. |
| `CHKIN` | `$FFC6` | `.X` = Logical File # | Sets input channel to logical file. Carry set on error. |
| `CHKOUT` | `$FFC9` | `.X` = Logical File # | Sets output channel to logical file. Carry set on error. |
| `CLRCHN` | `$FFCC` | None | Restores default I/O channels (keyboard/screen) and sends `UNTALK`/`UNLISTEN`. |
| `CHRIN` | `$FFCF` | None (channel set via `CHKIN`) | `.A` = byte read from active IEC channel. |
| `CHROUT` | `$FFD2` | `.A` = byte to send (channel set via `CHKOUT`) | Transmits byte over active IEC channel. |
| `LOAD` | `$FFD5` | `.A` = `0` (Load) / `1` (Verify), `.X/.Y` = override addr (if SA=0) | Carry set on error; `.X/.Y` = end address + 1 (`$AE/$AF`). |
| `SAVE` | `$FFD8` | `.A` = ZP pointer to start addr, `.X/.Y` = end addr + 1 | Carry set on error. |

#### Critical Implementation Constraints for Layer 1
1. **Zero-Page Preservation:** `gforth-c64` uses specific Zero-Page locations for its VM registers (`IP`, `RP`, `SP`, `W`, `UP`, scratch). Before calling any KERNAL IEC routine, verify that the KERNAL's I/O Zero-Page region (`$90`–`$FF`) does **not** collide with `gforth-c64` VM registers. If any register overlaps `$90`–`$FF`, save and restore those ZP bytes around the KERNAL call.
2. **Interrupt Safety:** Ensure normal IRQ state is clean during IEC transfers (do not leave `SEI` active across `CHRIN`/`CHROUT` loops, as IEC timing relies on CIA timers/standard KERNAL delays).
3. **Always Cleanup on Exit:** Every file-opening word must guarantee `CLRCHN` and `CLOSE` execute even if an error or `RUN/STOP` abort occurs (use `CATCH`/`THROW` or structured cleanup blocks).

---

### Layer 2: Safe Channel & Error Primitives (`iec-io.fs`)

Build safe, composable Forth words on top of Layer 1:

* `VARIABLE DEV#` — Initialized to `8`.
* `2 CONSTANT LFN-DATA` — Logical file number for directory and file streaming.
* `15 CONSTANT LFN-CMD` — Logical file number for the DOS command/status channel.
* `DEVICE-PRESENT? ( dev -- flag )` — Opens/checks channel `15` (or performs a zero-length command open/close) and checks `READST` bit 7 (`$80`) and Carry flag. Returns `FALSE` immediately if the drive is powered off or disconnected, preventing IEC bus lockups.
* `DOS-STATUS ( -- )` — Opens `LFN-CMD` (`SA=15`, empty name), calls `CHKIN`, reads bytes via `CHRIN` until `READST` has `$40` (EOI) or byte = `$0D`, prints characters to console, then runs `CLRCHN` and `CLOSE`.
* `DOS-CMD ( c-addr u -- )` — Checks `DEV# DEVICE-PRESENT?`. Opens `LFN-CMD` (`SA=15`) with filename `(c-addr, u)`, immediately calls `CLOSE`. *(Note: Opening channel 15 with a filename string executes the command on all Commodore drives and SD2IEC without needing a separate `CHKOUT` loop, though `CHKOUT` + `CHROUT` + `CR` is an acceptable alternative if `u > 38`.)*

---

### Layer 3: Directory Streamer & File Viewer (`iec-dir.fs`)

#### 3.1 Non-Destructive Directory Parser (`DOS-DIR`)
Commodore drives transmit directories on Secondary Address `0` (`"$"`) as a synthetic tokenized BASIC program. Parse this byte stream on the fly without writing to BASIC RAM:

1. **Open Stream:** `SETLFS` (`LFN-DATA`, `DEV# @`, `0`), `SETNAM` (`"$"` or `"$:pattern"`), `OPEN`, `CHKIN`.
2. **Header Skip:** Read and discard the first **2 bytes** (the dummy BASIC load address `$0401`).
3. **Line Loop:**
   * Read **2 bytes** (next-line link pointer). If both bytes are `$00` (or `READST` bit 6/7 is set), exit loop cleanly.
   * Read **2 bytes** (little-endian 16-bit unsigned integer) = **file size in blocks** (or `0` for the disk header line). Print right-aligned or followed by a space (`U.`).
   * **Line Body Loop:** Read 1 byte at a time via `CHRIN`:
     * If byte = `$00`: emit `CR` and break to next directory entry.
     * If byte = `$12` (`RVS ON`) or `$92` (`RVS OFF`): ignore/skip (or optionally emit ANSI/PETSCII reverse video).
     * Otherwise: `EMIT` the byte.
   * **Interactive Flow Control (between lines):**
     * Poll keyboard (`KEY?` or KERNAL `STOP` `$FFE1` / `$91` check):
     * If **RUN/STOP** (`$03`) is pressed: print `"BREAK"`, exit loop, and close file.
     * If **Space** (`$20`) is pressed: pause until another key is pressed (if that key is `RUN/STOP`, abort).
4. **Cleanup:** `CLRCHN`, `LFN-DATA CLOSE`.

#### 3.2 Text / Source Viewer (`DOS-TYPE`)
1. Append `,S,R` (or open with `SA=2` directly so it works on both `SEQ` and `PRG` files without failing on file type mismatch).
2. Stream bytes via `CHRIN` until `READST` reports `$40` (EOI) or `$80` (error).
3. Map `$0D` (CR) to `CR`; optionally translate ASCII lowercase/uppercase if inspecting cross-compiled `.fs` files written in ASCII on SD2IEC.
4. Support the exact same **Space to pause / RUN/STOP to abort** flow control as `DOS-DIR`.

---

### Layer 4: Command Parser & Forth Interpreter Hook (`wedge.fs`)

#### 4.1 Dispatcher Word: `@`
Define `: @ ( -- )` to parse the remainder of the current input line (`0 PARSE` or `13 PARSE`):
1. Strip leading spaces (`BL SKIP` or equivalent).
2. **Case 1 (`u = 0`):** Call `DOS-STATUS`.
3. **Case 2 (First char = `$`):** Call `DOS-DIR` with the `(c-addr, u)` string (`"$"` or `"$:pattern"`).
4. **Case 3 (First char = `#`):** Advance past `#`, parse integer (`>NUMBER`). Verify `8 <= n <= 15`; if valid, `n DEV# !`, else print `"INVALID DEVICE"`.
5. **Case 4 (Starts with `T:` or `t:`):** Advance 2 chars, strip leading spaces, call `DOS-TYPE`.
6. **Case 5 (Anything else):** Call `DOS-CMD` with `(c-addr, u)`.

#### 4.2 Binary / BASIC Loaders: `%` and `/`
* `: % ( "filename" -- )` — Parse filename (`BL WORD` or remainder of line), `SETLFS` (`1`, `DEV# @`, `1`), `SETNAM`, `0 0 0 LOAD`, check Carry/status, print loaded start (`$2B/$2C` or header) and end address (`$AE/$AF`).
* `: / ( "filename" -- )` — Same as `%`, but `SETLFS` uses `SA = 0` so KERNAL loads to `$0801`.

#### 4.3 Optional No-Space Prefix Interception
In `gforth-c64`, inspect how the outer interpreter resolves unknown words (`'find-name` / `interpreter-notfound` vector):
* If a token starts with `@`, `%`, or `/`:
  * Rewind `>IN` back to the start of that token so `@` (or `%` / `/`) can parse the token itself plus any trailing arguments on the line.
  * Execute the corresponding wedge word (`@`, `%`, or `/`).
* If this hook is deferred to v0.2, document clearly that users type `@ $`, `@ #8`, `@ CD:SRC`, `% FILE` with a single space after the prefix character.

---

## 4. Verification & Testing Plan (VICE Emulator)

An LLM agent iterating on this codebase should verify each milestone automatically using VICE (`x64sc`) with a virtual drive (`-8` directory or `.d64` image) and remote monitor / serial log output:

1. **Test 1 — Device Presence & Status (`@`):**
   * Run `@` on device `8` with a mounted `.d64` or host directory. Expected output: `00, OK,00,00`.
   * Switch to an unused device (`@ #11`) and run `@`. Expected output: `?DEVICE NOT PRESENT` (must **not** hang the emulator).
2. **Test 2 — Directory Listing (`@$`):**
   * Run `@$` on a disk containing multiple files. Verify block counts, quoted filenames, file types (`PRG`, `SEQ`, `DIR`), and `BLOCKS FREE.` footer print cleanly, and dictionary pointer `HERE` is unchanged before and after `@$`.
3. **Test 3 — DOS & SD2IEC Commands (`@<cmd>`):**
   * Create a scratch file, rename it (`@ R0:NEWNAME=OLDNAME`), verify via `@$`, then scratch it (`@ S0:NEWNAME`) and verify `@` reports `01,FILES SCRATCHED,01,00`.
   * On SD2IEC / VICE virtual filesystem, test `@ CD:SUBDIR` and `@ CD←`.
4. **Test 4 — Source File Viewer (`@T:TEST.FS`):**
   * Read a multi-line `.fs` file from disk and verify every line prints cleanly without dropping characters or leaking open logical files (`LFN` table `$98` returns to prior count).
5. **Test 5 — Binary Load (`%`):**
   * Save a known 16-byte pattern at `$C000` as a `.prg`, overwrite `$C000` with zeros, execute `% PATTERN.PRG`, and verify `$C000`–`$C00F` matches the saved bytes and GForth's VM state remains intact.

---

## 5. Out of Scope for v0.1 (Deferred to v0.2+)

* Fastloader protocols (JiffyDOS bit-banging, 2-bit burst protocols, DreamLoad).
* Memory-range `SAVE` (`←filename`) syntax.
* Integration with Forth `INCLUDED` / `REQUIRE` file-search paths (will be built on top of Layer 1/Layer 2 in the next phase toward self-hosting).
