\ What must Forth do between two CHRINs to break
\ the read? Each word adds one thing. No asm.
\ r1 store only      r2 + READST
\ r3 + raw CHROUT    r4 + EMIT
\ r5 + print a number with .
decimal
create r-buf 36 allot

: r-open s" $" 1 0 dos-open drop
  1 k-chkin drop ;
: r-get ( n -- ) k-chrin swap r-buf + c! ;
: r-show 1 dos-done cr
  10 0 do r-buf i + c@ . loop ;

: r1 r-open 36 0 do i r-get loop r-show ;
: r2 r-open 36 0 do
    i r-get k-readst drop loop r-show ;
: r3 r-open 36 0 do
    i r-get 46 k-chrout loop r-show ;
: r4 r-open 36 0 do
    i r-get 46 emit loop r-show ;
: r5 r-open 36 0 do
    i r-get i . loop r-show ;

\ r5 failed. Split up what . does.
\ q1 two characters    q2 one space
\ q3 convert, no output
\ q4 wait, no output and no arithmetic
: q1 r-open 36 0 do
    i r-get 46 emit 46 emit loop r-show ;
: q2 r-open 36 0 do
    i r-get 32 emit loop r-show ;
: q3 r-open 36 0 do
    i r-get i s>d <# #s #> 2drop
  loop r-show ;
: q4 r-open 36 0 do
    i r-get 100 0 do loop loop r-show ;
