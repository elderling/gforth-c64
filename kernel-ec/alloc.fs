\ ALLOC.FS  Regions of numbered 1 KB units

\ Who owns which part of a store. Nothing here knows
\ about the REU: define these before including it,
\   dir-read  ( c-addr off u -- )  directory to RAM
\   dir-write ( c-addr off u -- )  RAM to directory
\ then give the size in units to ALLOC-OPEN.
\ Unit 0 holds the directory.

\ Stable regions are named, grow up from unit 1 and are
\ recorded in the directory. Scratch regions have no
\ name, grow down from the top and are known only in
\ C64 RAM.

\ Only one entry is held in C64 RAM at a time, so the
\ number of regions costs no RAM.

\ Errors: -59 no room, -24 same name with another
\ size, -19 name over 8 bytes.

\ Header: signature, count, checksum (count plus every
\ byte of the entries). An entry: 8 bytes of name
\ padded with 0, start unit, size in units.
$5244 constant dir-sig
#12 constant /entry
#84 constant max-regions  \ as many as fit in 1 KB
create dir-head 6 allot
create entry /entry allot
: #regions ( -- a-addr )  dir-head cell+ ;
: dir-sum  ( -- a-addr )  dir-head #4 + ;
variable units         \ size of the store
variable stable        \ first unit above stable ones
variable scratch-base  \ lowest scratch unit

: entry-off ( i -- off )  /entry * #8 + ;
: read-entry ( i -- )
  entry swap entry-off /entry dir-read ;
: entry-sum ( -- n )
  0 /entry 0 do  entry i + c@ +  loop ;
: write-head ( -- )  dir-head 0 6 dir-write ;

: alloc-format ( -- )  \ forget every region
  dir-sig dir-head !  dir-head cell+ 4 erase
  write-head  1 stable !  units @ scratch-base ! ;

: dir-valid? ( -- flag )  \ also sets STABLE
  dir-head 0 6 dir-read
  dir-head @ dir-sig <>  #regions @ max-regions u>  or
  if  false exit  then
  1 stable !
  #regions @  #regions @ 0 ?do
    i read-entry  entry-sum +  entry #10 + @ stable +!
  loop
  dir-sum @ =  stable @ units @ u> 0=  and ;

\ A size of 0 means no store: every claim then fails.
: alloc-open ( units -- )
  dup units !  dup scratch-base !
  if    dir-valid? 0= if  alloc-format  then
  else  0 stable !  then ;

: need ( n -- n )  \ throw unless n units are free
  dup scratch-base @ stable @ - u> #-59 and throw ;

: scratch ( n -- unit )
  need negate scratch-base +!  scratch-base @ ;

\ Is ENTRY's name this one? u is at most 8.
: name= ( c-addr u -- flag )
  dup #8 u< if
    dup entry + c@ if  2drop false exit  then
  then
  entry over compare 0= ;

: find-region ( c-addr u -- c-addr u flag )
  #regions @ 0 ?do
    i read-entry  2dup name= if  true unloop exit  then
  loop  false ;

\ The entry is written before the header that counts
\ it, so a reset between the two only loses this claim.
: region ( n c-addr u -- unit )
  dup #8 u> #-19 and throw
  find-region if
    2drop  entry #10 + @ <> #-24 and throw
    entry #8 + @  exit
  then
  rot need >r
  #regions @ max-regions = #-59 and throw
  entry /entry erase  entry swap move
  stable @ entry #8 + !  r@ entry #10 + !
  entry #regions @ entry-off /entry dir-write
  entry-sum 1+ dir-sum +!  1 #regions +!  write-head
  r> stable +!  entry #8 + @ ;
