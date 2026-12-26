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
\
\ The mnemonics and the other words used inside a
\ definition are in their own word list (ASM-LIST,
\ opcodes.fs), so names such as CC and W mean
\ nothing else outside. CODE and ;CODE add it to
\ the search order and END-CODE takes it off, as
\ in Gforth; ALSO ASSEMBLER does it by hand.
\ After an error inside a definition it is still
\ there: PREVIOUS removes it.

require order
\ The instruction words themselves, and how the
\ opcodes are laid out, are in opcodes.fs.
require opcodes

\ Replace the first list with the assembler's, as
\ the standard says. To keep the Forth words, type
\ ALSO ASSEMBLER and later PREVIOUS. With Forth
\ alone in the order, plain ASSEMBLER hides it and
\ nothing can bring it back short of a reset.
: assembler ( -- ) \ tools-ext
  some-order nip asm-list swap set-order ;

\ Helpers. They stay in the Forth list, so that
\ your own names win over them inside CODE too.
variable amode

\ Where the code will run, less where it is being written.
\ Zero, except in the metacompiler (selfhost/metaasm.fs). It is
\ added wherever an address inside the code is itself stored.
variable asm-shift

: bad-mode ( -- )
  0 amode !  true abort" bad addressing mode" ;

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

:noname ( data -- )
  op !  amode @  0 amode !  operand, ;  is op8-run

\ A branch reaches -128..127 bytes from the
\ instruction after it.
: offset, ( addr offset -- )
  dup #-128 #128 within 0=
  abort" branch out of range"  swap c! ;

\ The words used inside a definition go in the
\ assembler's list.
get-current  also assembler definitions

\ NEXT, lays down "JMP Next". The primitive NOOP
\ is nothing but that jump, so its operand is the
\ address of Next in the running kernel. Gforth
\ finds NEXT through NOOP too; jumping straight
\ there saves a second JMP in every CODE word.
: next, ( -- )  $4c c,  ['] noop @ 1+ @ , ;

\ The mode words only note which mode was asked
\ for. The next instruction reads it and resets it.
\ 0 means a plain address.
: #. ( -- ) 1 amode ! ;
: a. ( -- ) 2 amode ! ;
: x) ( -- ) 3 amode ! ;
: )y ( -- ) 4 amode ! ;
: ,x ( -- ) 5 amode ! ;
: ,y ( -- ) 6 amode ! ;
: ). ( -- ) 7 amode ! ;

: jmp, ( addr -- )
  amode @  0 amode !
  case 0 of $4c endof  7 of $6c endof  bad-mode endcase
  c, , ;
: jsr, ( addr -- )
  amode @ if bad-mode then  $20 c, , ;

\ ;CODE is DOES> written in machine code:
\
\   : const  create ,
\     ;code  2 #. ldy,  w )y lda,  dex,  dex,
\       0 ,x sta,  iny,  w )y lda,  1 ,x sta,
\       next, end-code
\
\ A word made by const runs that machine code. W is
\ then the address of the word's code field, so its
\ data starts at W + 2.
\
\ The address of W is read out of the machine code
\ behind a constant, which starts "LDY #2,
\ LDA (W),Y".
' bl >code-address 3 + c@ constant w

\ Control structures. A condition is the opcode of
\ the branch taken when it is false: eq is BNE,
\ which skips the body of "eq if,".
$d0 constant eq   $f0 constant ne
$90 constant cs   $b0 constant cc
$10 constant mi   $30 constant pl
$50 constant vs   $70 constant vc

\ orig is the address of a jump's operand, still
\ to be filled in; dest is an address to go back
\ to. ELSE, uses JMP, which has no range limit
\ and changes no flag, so THEN, checks which kind
\ of orig it has.
: if, ( cond -- orig )  c,  here  0 c, ;
: then, ( orig -- )
  dup 1- c@ $4c =
  if here asm-shift @ + swap !
  else here over 1+ - offset, then ;
: else, ( orig1 -- orig2 )
  $4c c,  here  0 ,  swap then, ;
: begin, ( -- dest )  here ;
: until, ( dest cond -- )
  c,  here  0 c,  tuck 1+ - offset, ;
: again, ( dest -- )  $4c c,  asm-shift @ + , ;
: while, ( dest cond -- orig dest )  if, swap ;
: repeat, ( orig dest -- )  again, then, ;

previous set-current

\ A code field holds the address of the machine
\ code to run, here the bytes that follow it. The
\ new word stays hidden until END-CODE.
: code ( "name" -- )
  0 amode !  header here cell+ ,  also assembler ;
: end-code ( -- )  previous reveal ;

\ (;CODE) ends the defining word: taking its return
\ address off both returns to the caller and gives
\ the address of the machine code, which goes in
\ the code field of the new word.
: (;code) ( -- )  r> latestxt code-address! ;
: ;code ( compilation colon-sys -- )
  ;-hook ?struc  postpone (;code)  reveal
  postpone [  0 amode !  also assembler ;
immediate restrict
