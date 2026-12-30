\ Directory read tests for the turbo fault
\ on the C64 Ultimate. Load with turbo OFF.
\ d# raw bytes   d2 read first, print after
\ d3 pause after each byte
\ d4 untalk between bytes, as BASIC does
decimal

: d# s" $" 1 0 dos-open drop 1 k-chkin drop
  begin k-chrin . k-readst until
  1 dos-done ;

create d-buf 64 allot
variable d-n  variable d-st

: d2 0 d-n !
  s" $" 1 0 dos-open drop 1 k-chkin drop
  begin
    k-chrin d-buf d-n @ + c!  1 d-n +!
    k-readst dup d-st !  d-n @ 64 = or
  until
  1 dos-done
  d-n @ 0 do d-buf i + c@ . loop
  cr ." st=" d-st @ . ;

: d3 s" $" 1 0 dos-open drop 1 k-chkin drop
  20 0 do
    k-chrin  2000 0 do loop  .
    k-readst if leave then
  loop
  1 dos-done ;

\ Like BASIC GET#: CHKIN, one byte, CLRCHN
: d4 s" $" 1 0 dos-open drop
  20 0 do
    1 k-chkin drop  k-getin  k-readst
    k-clrchn  swap .  if leave then
  loop
  1 dos-done ;
