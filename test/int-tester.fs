\ Integer-only test harness, Hayes { -> } syntax.
\
\ Uses CORE words only: no floating point, no [IF], no ENVIRONMENT?,
\ nothing machine specific. Meant to run the Hayes-style tests
\ (e.g. coretest.fs) on small systems where ttester.fs cannot load.
\ Floating point checks, if ever wanted, belong in a separate file.
\
\ { <code> -> <expected stack> }
\ A mismatch prints a message and the failing line (SOURCE).
\ #ERRORS counts failures; .ERRORS prints the total.

variable #errors
variable start-depth
variable actual-depth
create actual-results 32 cells allot

: empty-stack ( ... -- )  \ also repairs an underflowed stack
  depth start-depth @ < if
    depth start-depth @ swap do 0 loop
  then
  depth start-depth @ > if
    depth start-depth @ do drop loop
  then ;

: error ( c-addr u -- )
  1 #errors +!  type source type cr  empty-stack ;

: .errors ( -- )  ." ERRORS: " #errors @ . cr ;

: {  ( -- )  depth start-depth ! ;

: -> ( ... -- )
  depth dup actual-depth !
  start-depth @ > if
    depth start-depth @ - 0 do actual-results i cells + ! loop
  then ;

: }  ( ... -- )
  depth actual-depth @ = if
    depth start-depth @ > if
      depth start-depth @ - 0 do
        actual-results i cells + @ <> if
          s" INCORRECT RESULT: " error leave
        then
      loop
    then
  else
    s" WRONG NUMBER OF RESULTS: " error
  then ;

0 #errors !
