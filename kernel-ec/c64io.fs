\ High-level C64 ANS File I/O, binary load/save, and INCLUDE
\ Compiled after kernel-ec/cbr.fs and kernel-ec/saccept.fs

decimal

: >petscii-name ( addr u -- fname-buf u' )
  63 min dup >r
  fname-buf swap
  0 ?do
    over i + c@
    dup 97 >= over 122 <= and if 223 and then
    over i + c!
  loop
  nip r> ;

: drive@ ( -- dev )
  drive @ dup 8 < over 15 > or if drop default-drive dup drive ! then ;

: alloc-lfn ( -- lfn )
  next-lfn @ dup 2 < over 14 > or if drop 2 then
  dup 1+ dup 14 > if drop 2 then next-lfn ! ;

\ The device's status is not kept between reads, so
\ read-line must remember which file reached the end.
Variable eof-lfn  Variable rd-lfn

: open-file ( c-addr u fam -- fileid ior )
  >r >petscii-name
  alloc-lfn dup eof-lfn @ = if 0 eof-lfn ! then dup drive@
  r> 0= if over else 1 then k-setlfs
  rot rot k-setnam
  dup k-open dup if nip 0 swap else drop 0 then ;

: create-file ( c-addr u fam -- fileid ior )
  drop w/o open-file ;

: close-file ( fileid -- ior )
  k-close 0 ;

: read-line ( c-addr u1 fileid -- u2 flag ior )
  dup rd-lfn !
  dup eof-lfn @ = if drop 2drop 0 0 0 exit then
  k-chkin dup if nip nip 0 0 rot exit then drop
  0 >r
  begin
    dup r@ >
  while
    k-readst if
      k-clrchn 2drop r> dup 0<> 0 exit
    then
    k-chrin
    k-readst if
      dup 32 < over 126 > or if
        drop
      else
        dup 65 >= over 90 <= and if 32 or then
        2 pick r@ + c! r> 1+ >r
      then
      rd-lfn @ eof-lfn !
      k-clrchn 2drop r> dup 0<> 0 exit
    then
    dup 13 = over 10 = or if
      drop k-clrchn 2drop r> -1 0 exit
    then
    dup 65 >= over 90 <= and if 32 or then
    2 pick r@ + c!
    r> 1+ >r
  repeat
  k-clrchn 2drop r> -1 0 ;

: write-file ( c-addr u fileid -- ior )
  k-chkout dup if nip nip exit then drop
  0 ?do
    dup i + c@
    dup 10 = if drop 13 then
    dup 97 >= over 122 <= and if 223 and then
    k-chrout
  loop
  drop k-clrchn 0 ;

: write-line ( c-addr u fileid -- ior )
  dup >r write-file dup if r> drop exit then drop
  13 r> k-chkout drop k-chrout k-clrchn 0 ;

: bload ( addr c-addr u -- end-addr ior )
  >petscii-name
  1 drive@ 0 k-setlfs
  k-setnam
  0 k-load ;

: bsave ( start-addr end-addr c-addr u -- ior )
  >petscii-name
  1 drive@ 0 k-setlfs
  k-setnam
  k-save ;

: eval-line ( addr u -- )
  >tib @ >r  #tib @ >r  >in @ >r
  evaluate
  r> >in !  r> #tib !  r> >tib ! ;

Variable inc-line
Variable inc-len

: included ( c-addr u -- )
  r/o open-file if drop exit then
  inc-fid !  0 inc-line !
  begin
    line-buf 80 inc-fid @ read-line
    if drop inc-fid @ close-file drop exit then
  while
    dup inc-len !  1 inc-line +!
    line-buf swap ['] eval-line catch
    ?dup if
      cr ." line " inc-line @ 0 .r ." : "
      line-buf inc-len @ type
      inc-fid @ close-file drop  throw
    then
  repeat
  drop inc-fid @ close-file drop ;

: include ( "filename" -- )
  parse-name included ;
