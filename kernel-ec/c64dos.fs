\ DOS shell (IEC wedge) for the C64
\ Compiled after kernel-ec/c64io.fs
\ Strings here are ASCII; names and drive
\ text are converted at the IEC boundary.
\ LFN 1 = data, LFN 15 = command

decimal

create dos-buf 80 allot

: dos-open ( c-addr u lfn sa -- ior )
  0 $90 c!  \ clear ST; OPEN may not
  >r drive@ r> k-setlfs
  >petscii-name k-setnam k-open ;

: dos-done ( lfn -- )
  k-clrchn k-close ;

: no-dev ( -- )
  ." ?device not present" cr ;

: dos-status ( -- )
  0 0 15 15 dos-open drop
  0 $90 c!  \ clear ST ($90)
  \ CHKIN hangs if there is no device,
  \ so probe with CHKOUT first.
  15 k-chkout if no-dev else
    k-clrchn 15 k-chkin drop
    begin
      k-chrin dup 13 <>
      k-readst 130 and 0= and
    while petscii>ascii emit repeat
    drop cr
  then
  15 dos-done ;

\ Channel 15 stays open so that the
\ drive keeps the command's status.
: dos-send ( c-addr u -- )
  15 dos-done
  15 15 dos-open
  if no-dev 15 dos-done then ;

: dos-cmd ( c-addr u -- )
  dos-send 15 dos-done ;

\ Space pauses, RUN/STOP aborts.
\ $C6 = count of keys waiting (keyboard
\ buffer length, KERNAL zero page)
: dos-stop? ( lfn -- flag )
  198 c@ 0= if drop 0 exit then
  k-clrchn k-getin
  dup 32 = if
    drop begin k-getin ?dup until
  then
  3 = swap k-chkin drop ;

: dos-word ( -- u )
  k-chrin k-chrin 256 * + ;

: dos-entry ( -- )
  begin
    k-chrin dup 0<> k-readst 0= and
  while
    dup 18 <> over 146 <> and
    if petscii>ascii emit else drop then
  repeat
  drop cr ;

: dos-dir ( c-addr u -- )
  1 0 dos-open
  if no-dev 1 dos-done exit then
  1 k-chkin drop
  dos-word drop  \ load address
  k-readst
  if 1 dos-done dos-status exit then
  begin
    dos-word 0<> k-readst 0= and
  while
    dos-word u.  dos-entry
    1 dos-stop?
    if ." break" cr 1 dos-done exit then
  repeat
  1 dos-done ;

: dos-type ( c-addr u -- )
  1 2 dos-open
  if no-dev 1 dos-done exit then
  1 k-chkin drop
  k-chrin k-readst 130 and
  if
    drop 1 dos-done dos-status exit
  then
  0 swap  ( prev char )
  begin
    2dup 10 = swap 13 = and 0=
    if dup emit then  \ CR LF = one CR
    nip k-readst 0=
  while
    dup 13 = over 10 = or if
      1 dos-stop? if
        drop 1 dos-done
        cr ." break" cr exit
      then
    then
    k-chrin
  repeat
  drop cr 1 dos-done ;

: bad-dev ( -- )
  ." ?invalid device" cr ;

: dos-device ( c-addr u -- ) \ "#n"
  s>number? 0=
  if 2drop bad-dev exit then
  if drop bad-dev exit then
  dup 8 16 within
  if 15 dos-done drive !
  else drop bad-dev then ;

: dos-type? ( c-addr u -- flag )
  1 > if
    dup c@ 32 or 116 = swap 1+ c@
    dup 58 = swap 32 = or and
  else drop 0 then ;

: dos-run ( c-addr u -- )
  bl skip
  over c@ dup 64 = swap 62 = or
  if 1 /string bl skip then  \ @ or >
  dup 0= if 2drop dos-status exit then
  over c@ 36 = if dos-dir exit then
  over c@ 35 = if dos-device exit then
  2dup dos-type?
  if
    2 /string bl skip dos-type exit
  then
  dos-send ;

: dos ( -- )
  cr ." empty line exits" cr
  begin
    ." dos>"
    dos-buf 80 accept cr
    dup
  while
    dos-buf swap dos-run
  repeat
  drop 15 dos-done ;
