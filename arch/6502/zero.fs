\ ZERO PAGE MAP -- the one authoritative copy.
\ Other files point here. Conflicts in zero
\ page have been a recurring problem: read
\ this before using any address below $100,
\ and update it when you add one.
\
\ Address   Use                           Defined
\ $00-$01  CPU port (ROM banking)         hardware
\ $02-$03  ip, Forth instruction ptr      prim.fs
\ $04      not used by us (unverified)
\ $05      JMP () opcode ($6C), set at    prim.fs
\          IntoForth; sits just below W
\ $06-$07  W, the code field address;     prim.fs
\          NEXT jumps through $05
\ $08-$0D  N, scratch (6 bytes: CMOVE and  prim.fs
\          CMOVE> use all of it). Code
\          words use it freely, so it is
\          only good within one primitive.
\          k-save puts its start address
\          at $08/$09 for the KERNAL.
\ $0E-$0F  not used by us (unverified)
\ $10      wpshd, saved X (stack pointer) below
\          while a code word calls the
\          KERNAL (which clobbers X)
\ $11-$12  up, the task/user area ptr     below
\ $13-$14  >tib   $15-$16 #tib            below
\ $17-$18  tibstack  $19-$1A >in          below
\ $1B-$8E  DATA STACK, 16-bit cells. X is
\          the stack pointer, starts at
\          $8E (c64-cold) and grows DOWN
\          toward $1B: room for about 57
\          cells. NOT checked for overflow.
\
\ INTENTIONAL TRADEOFFS (kernel review,
\ kernel-review/02-errors.md). Do not
\ "fix" these without asking.
\ Overflow: more than about 57 cells runs
\ into up, >in, W and ip, and crashes. A
\ check would cost speed on every push,
\ and Forth 2012 does not require one.
\ Underflow: ?stack looks only between
\ words. Inside a definition, two or more
\ drops too many and then a push write
\ into KERNAL zero page from $90, before
\ -4 is reported. Seen in VICE: seven
\ drops and a push set $9A, the output
\ device, and the screen went silent
\ until reset. A check in every drop would
\ slow all programs. A gap (start at $7E)
\ costs 8 cells and only covers 9 drops.
\ $8F      unused
\ $90-$FF  KERNAL (and BASIC). Off limits
\          to us, except the documented
\          reads/writes of ST ($90), the
\          file count ($98) and keys
\          waiting ($C6); see c64io.fs.
\
\ Other places that matter:
\ $01      BASIC ROM is switched out by
\          c64-cold (prim.fs). KERNAL and
\          I/O stay in.
\ $07FF-$CFFF  the image, then the
\          dictionary (mach.fs)
\ $D000-$DFFF  I/O    $E000-$FFFF  KERNAL
\ $0100-$01FF  hardware stack = Forth
\          return stack. Shared with the
\          KERNAL and IRQ, which push on
\          it too; the headroom they need
\          has not been measured.
\ $0259-$0262 KERNAL logical file numbers,
\          $0263 devices (see c64io.fs)
\ tib0 (below) is NOT zero page: 80 bytes
\          in the dictionary.
\
\ KNOWN RISK: BASIC's floating point work
\ area (about $57-$70, unverified) is in
\ the data stack's path. Fine until the
\ stack is deeper than about 15 cells
\ AND ROM floating point is used. Data
\ stack of 32 cells (the standard's
\ minimum) was tested without FP only.
\ Check this before using ROM FP.
\
\ BASIC's other zero page use is ignored
\ on purpose: we never return to BASIC.
\ The data stack also covers CHRGET
\ ($73-$8A), which BASIC needs to run any
\ line. So the READY. prompt that RUN/STOP-
\ RESTORE gives is dead: reset to leave.

hex

$10
dup constant wpshd 1 +
dup constant up 2 +
dup constant >tib 2 +
dup constant #tib 2 +
dup constant tibstack 2 +
dup constant >in 2 +
has? ds-bottom <> [IF]
    .( mach.fs: ds-bottom is wrong) abort
[THEN]

Create tib0 80 allot
