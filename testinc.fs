\ include test
111
222
variable total

: squares ( n -- )
  0 ?do
    i i * .
  loop ;

: countdown ( n -- )
  begin
    dup
  while
    dup .
    1-
  repeat
  drop ;

: kind ( n -- )
  case
    1 of ." one " endof
    2 of ." two " endof
    ." many "
  endcase ;

: sum ( n -- )
  0 total !
  1+ 1 ?do
    i total +!
  loop
  total @ . ;

defer greet
: hi ." hello " ;
' hi is greet

cr greet
cr 5 squares
cr 3 countdown
cr 1 kind 2 kind 7 kind
cr 10 sum
cr . .
: done ." done" ;
cr done cr
