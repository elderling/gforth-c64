\ STACKTOOLS.FS  N>R NR> CS-PICK CS-ROLL
\
\ Loaded from disk on the C64:  include stacktools
\ Not cross-compiled, to save image space.

\ N>R moves n items and then n itself to the
\ return stack; NR> brings them back. A colon
\ definition keeps its own return address on top
\ of the return stack, so each word lifts it off,
\ does the move, and puts it back.
: n>r ( i*x n -- ) ( R: -- j*x n )
  dup begin dup while
    rot r> swap >r >r
    1-
  repeat
  drop r> swap >r >r ; compile-only

: nr> ( -- i*x n ) ( R: j*x n -- )
  r> r> swap >r dup
  begin dup while
    r> r> swap >r -rot
    1-
  repeat
  drop ; compile-only

\ While compiling, IF BEGIN and the like leave one
\ cell each on the data stack: the address still
\ to be joined up. So the control-flow stack is
\ the data stack, and PICK and ROLL work on it.
' pick alias cs-pick ( orig|dest ... u -- ... )
' roll alias cs-roll ( orig|dest ... u -- ... )
