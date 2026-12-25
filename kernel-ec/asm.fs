\ ASM.FS  CODE words: words written in machine code
\
\ Loaded from disk on the C64:  include asm
\ Not cross-compiled, to save image space.
\
\ So far there is no assembler. Instructions are
\ laid down as bytes with C, (operands that are
\ addresses with , ). This adds one to the number
\ on top of the stack:
\
\   code 1up
\     $f6 c, 0 c,   \ inc 0,x
\     $d0 c, 2 c,   \ bne +2
\     $f6 c, 1 c,   \ inc 1,x
\   next, end-code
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

\ A code field holds the address of the machine
\ code to run, here the bytes that follow it. The
\ new word stays hidden until END-CODE.
: code ( "name" -- )  header here cell+ , ;
: end-code ( -- )  reveal ;
