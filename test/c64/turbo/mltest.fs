\ turbobug's tests 5 and 6, run from Forth.
\ include asm   must come first.
\ t5 reads, t6 reads and prints "." between.
decimal

create ml5
  162 c, 1 c, 32 c, 198 c, 255 c, 169 c, 0 c,
  133 c, 251 c, 32 c, 207 c, 255 c, 164 c,
  251 c, 153 c, 0 c, 193 c, 230 c, 251 c,
  165 c, 251 c, 201 c, 36 c, 208 c, 240 c,
  32 c, 204 c, 255 c, 96 c,
create ml6
  162 c, 1 c, 32 c, 198 c, 255 c, 169 c, 0 c,
  133 c, 251 c, 32 c, 207 c, 255 c, 164 c,
  251 c, 153 c, 0 c, 193 c, 169 c, 46 c, 32 c,
  210 c, 255 c, 230 c, 251 c, 165 c, 251 c,
  201 c, 36 c, 208 c, 235 c,
  32 c, 204 c, 255 c, 96 c,
ml5 $C000 29 move
ml6 $C030 34 move

code go5  $10 stx,  $C000 jsr,  $10 ldx,
  next, end-code
code go6  $10 stx,  $C030 jsr,  $10 ldx,
  next, end-code

: t-open s" $" 1 0 dos-open drop ;
: t-show 1 dos-done cr
  10 0 do $C100 i + c@ . loop ;
: t5 t-open go5 t-show ;
: t6 t-open go6 t-show ;
