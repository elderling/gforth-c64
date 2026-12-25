\ ASM.FS  CODE words: words written in machine code
\
\ Loaded from disk on the C64:  include asm
\ Not cross-compiled, to save image space.
\
\ Instructions are written postfix: the operand,
\ the addressing mode, then the instruction, whose
\ name ends in a comma. This adds one to the number
\ on top of the stack:
\
\   code 1up
\     0 ,x inc,
\     eq if,        \ low byte wrapped to 0
\       1 ,x inc,
\     then,
\   next, end-code
\
\ Addressing modes:
\   addr lda,     address (zero page if it fits)
\   n #. lda,     the number n itself
\   a. asl,       the accumulator
\   addr ,x lda,  address + X
\   addr ,y lda,  address + Y
\   zp x) lda,    via the pointer at zp + X
\   zp )y lda,    via the pointer at zp, then + Y
\   addr ). jmp,  jump to the address held at addr
\
\ There are no branch mnemonics or labels. Use a
\ condition with one of these structures, which
\ work like IF and BEGIN loops in Forth:
\   eq if, ... then,
\   eq if, ... else, ... then,
\   begin, ... eq until,
\   begin, ... eq while, ... repeat,
\   begin, ... again,
\ The condition tests the flags left by the last
\ instruction. Its name is the branch's ending:
\   eq ne  zero / not zero (equal / not equal)
\   cs cc  carry set / clear
\   mi pl  negative / not negative
\   vs vc  overflow set / clear
\
\ Rules for the machine code:
\ - X is the data stack pointer and must be kept.
\   The top cell is at 0,X (low) and 1,X (high).
\ - A and Y may be changed.
\ - It must finish with NEXT, , which goes on to
\   the following Forth word.

\ NEXT, lays down "JMP Next". The primitive NOOP
\ is nothing but that jump, so its operand is the
\ address of Next in the running kernel. Gforth
\ finds NEXT through NOOP too; jumping straight
\ there saves a second JMP in every CODE word.
: next, ( -- )  $4c c,  ['] noop @ 1+ @ , ;

\ The mode words only note which mode was asked
\ for. The next instruction reads it and resets it.
\ 0 means a plain address.
variable amode
: #. ( -- ) 1 amode ! ;
: a. ( -- ) 2 amode ! ;
: x) ( -- ) 3 amode ! ;
: )y ( -- ) 4 amode ! ;
: ,x ( -- ) 5 amode ! ;
: ,y ( -- ) 6 amode ! ;
: ). ( -- ) 7 amode ! ;

: bad-mode ( -- )
  0 amode !  true abort" bad addressing mode" ;

\ One-byte instructions: the word holds the opcode.
: op1 ( opcode "name" -- ) create c,  does> c@ c, ;
$00 op1 brk,  $08 op1 php,  $18 op1 clc,  $28 op1 plp,
$38 op1 sec,  $40 op1 rti,  $48 op1 pha,  $58 op1 cli,
$60 op1 rts,  $68 op1 pla,  $78 op1 sei,  $88 op1 dey,
$8a op1 txa,  $98 op1 tya,  $9a op1 txs,  $a8 op1 tay,
$aa op1 tax,  $b8 op1 clv,  $ba op1 tsx,  $c8 op1 iny,
$ca op1 dex,  $d8 op1 cld,  $e8 op1 inx,  $ea op1 nop,
$f8 op1 sed,

\ Instructions with an operand. The 6510 numbers
\ their opcodes as base + 4 * slot, where the slot
\ (0-7) stands for an addressing mode:
\   0 x) or #.   1 zero page   2 #. or a.
\   3 address    4 )y          5 zero page ,x
\   6 ,y         7 address ,x
\ Each word holds three bytes: the base opcode, a
\ mask with a bit for each slot it has, and flags.
\ Flag 1: #. is slot 0, and slot 2 is a. (all but
\ the arithmetic group). Flag 2: the index register
\ is Y, not X (LDX and STX).
variable op   \ the data of the current instruction
: flag? ( bit -- f ) op @ 2 + c@ and 0<> ;
: slot? ( slot -- f )
  1 swap lshift op @ 1+ c@ and 0<> ;
: opcode, ( slot -- )
  dup slot? 0= if bad-mode then  4 * op @ c@ + c, ;
: short, ( n slot -- )
  over $ff u> if bad-mode then  opcode, c, ;
\ Take the zero page form if the address fits and
\ the instruction has one, else the two byte form.
: addr, ( addr zp-slot slot -- )
  >r over $100 u< over slot? and
  if r> drop short, exit then
  drop r> opcode, , ;
: indexed, ( addr -- ) 5 7 addr, ;

: operand, ( operand mode -- )
  case
    0 of 1 3 addr, endof
    1 of 1 flag? if 0 else 2 then short, endof
    2 of 1 flag? 0= if bad-mode then 2 opcode, endof
    3 of 1 flag? if bad-mode then 0 short, endof
    4 of 4 short, endof
    5 of 2 flag? if bad-mode then indexed, endof
    6 of 2 flag? if indexed, else 6 opcode, , then endof
    bad-mode
  endcase ;

: op8 ( base mask flags "name" -- )
  create rot c, swap c, c,
  does> op !  amode @  0 amode !  operand, ;
$01 $ff 0 op8 ora,   $21 $ff 0 op8 and,
$41 $ff 0 op8 eor,   $61 $ff 0 op8 adc,
$81 $fb 0 op8 sta,   $a1 $ff 0 op8 lda,
$c1 $ff 0 op8 cmp,   $e1 $ff 0 op8 sbc,
$02 $ae 1 op8 asl,   $22 $ae 1 op8 rol,
$42 $ae 1 op8 lsr,   $62 $ae 1 op8 ror,
$82 $2a 3 op8 stx,   $a2 $ab 3 op8 ldx,
$c2 $aa 1 op8 dec,   $e2 $aa 1 op8 inc,
$20 $0a 1 op8 bit,   $80 $2a 1 op8 sty,
$a0 $ab 1 op8 ldy,   $c0 $0b 1 op8 cpy,
$e0 $0b 1 op8 cpx,

: jmp, ( addr -- )
  amode @  0 amode !
  case 0 of $4c endof  7 of $6c endof  bad-mode endcase
  c, , ;
: jsr, ( addr -- )
  amode @ if bad-mode then  $20 c, , ;

\ A code field holds the address of the machine
\ code to run, here the bytes that follow it. The
\ new word stays hidden until END-CODE.
: code ( "name" -- )
  0 amode !  header here cell+ , ;
: end-code ( -- )  reveal ;

\ Control structures. A condition is the opcode of
\ the branch taken when it is false: eq is BNE,
\ which skips the body of "eq if,".
$d0 constant eq   $f0 constant ne
$90 constant cs   $b0 constant cc
$10 constant mi   $30 constant pl
$50 constant vs   $70 constant vc

\ A branch reaches -128..127 bytes from the
\ instruction after it.
: offset, ( addr offset -- )
  dup -128 128 within 0=
  abort" branch out of range"  swap c! ;

\ orig is the address of a jump's operand, still
\ to be filled in; dest is an address to go back
\ to. ELSE, uses JMP, which has no range limit
\ and changes no flag, so THEN, checks which kind
\ of orig it has.
: if, ( cond -- orig )  c,  here  0 c, ;
: then, ( orig -- )
  dup 1- c@ $4c =
  if here swap ! else here over 1+ - offset, then ;
: else, ( orig1 -- orig2 )
  $4c c,  here  0 ,  swap then, ;
: begin, ( -- dest )  here ;
: until, ( dest cond -- )
  c,  here  0 c,  tuck 1+ - offset, ;
: again, ( dest -- )  $4c c, , ;
: while, ( dest cond -- orig dest )  if, swap ;
: repeat, ( orig dest -- )  again, then, ;
