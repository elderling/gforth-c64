\ RAMFS.FS  A small file system for a RAM disk

\ Not loaded by itself: include ramdisk. Define first
\   rd-fetch ( c-addr off u -- )
\   rd-stash ( c-addr off u -- )
\ which copy between C64 RAM and the store, and load
\ file.fs. The tests give it a store in C64 RAM.

\ A file name starting r: is on the RAM disk; any
\ other goes to the drive. (No Forth convention.)

\ LAYOUT: 1 KB of directory, then the files end to
\ end with NO HOLES:
\   header | entry 0 | entry 1 | ... | A | B | free
\ Entries are in the same order as the data. So a
\ file is only a start and a length, a new file goes
\ at the free mark, and only the newest can grow.
\ The price: DELETE-FILE (and so CREATE-FILE of an
\ existing name) slides every later file down.
\ Offsets fit one cell, so a store is under 64 KB.

\ Directory checks catch power-on garbage and a slide
\ cut off by a reset. File data is not checked.

#1024 constant dir-bytes
#20 constant /ent    \ name 16, start 2, length 2
#50 constant max-files    \ 10 + 50*20 <= 1024
#4 constant max-open
$4652 constant rd-sig

\ Header: sig, count, free, busy, check.
create hdr #10 allot
: h.count  hdr #2 + ;
: h.free   hdr #4 + ;
: h.busy   hdr #6 + ;
: h.check  hdr #8 + ;
: hdr-sum ( -- n )
  hdr @ h.count @ + h.free @ + h.busy @ + $5A5A xor ;
: hdr! ( -- )  hdr-sum h.check !  hdr 0 #10 rd-stash ;

create ent /ent allot
: ent-start  ent #16 + ;
: ent-len    ent #18 + ;
: ent-off ( i -- off )  /ent * #10 + ;
: ent@ ( i -- )  ent swap ent-off /ent rd-fetch ;
: ent! ( i -- )  ent swap ent-off /ent rd-stash ;

\ An open file: entry+1 (0 = slot free), position in
\ the file, write flag. The position counts from the
\ file's own start, so a slide does not disturb it.
\ fileid is $100 + slot; disk ids are 2 to 14.
create htab max-open #6 * allot
: h-slot ( n -- a )  #6 * htab + ;
: h.pos ( a -- a2 )  #2 + ;
: h.write ( a -- a2 )  #4 + ;
: ram-id? ( fileid -- flag )  $FF u> ;

: free-slot ( -- n | -1 )
  max-open 0 do
    i h-slot @ 0= if  i unloop exit  then
  loop  -1 ;
: writing? ( -- flag )
  max-open 0 do
    i h-slot @ 0<>  i h-slot h.write @ 0<>  and
    if  true unloop exit  then
  loop  false ;
: entry-open? ( i -- flag )
  1+  max-open 0 do
    dup i h-slot @ = if  drop true unloop exit  then
  loop  drop false ;

: rd-format ( -- )  \ forget every file
  hdr #10 erase  rd-sig hdr !  dir-bytes h.free !
  hdr!  htab max-open #6 * erase ;

variable rd-limit    \ first offset past the store
: hdr-ok? ( -- flag )
  hdr @ rd-sig =  hdr-sum h.check @ = and
  h.count @ max-files u> 0= and
  h.free @ dir-bytes u< 0= and
  h.free @ rd-limit @ u> 0= and ;

: rd-open ( limit -- )
  rd-limit !  htab max-open #6 * erase
  hdr 0 #10 rd-fetch
  hdr-ok? 0= if  rd-format exit  then
  h.busy @ if
    ." ram disk damaged: reformatted" cr  rd-format
  then ;

create pname #16 allot    \ name, padded with 0
: >pname ( c-addr u -- )
  pname #16 erase  pname swap move ;
: ram-find ( c-addr u -- i | -1 )
  2dup name-ok? 0= if  2drop -1 exit  then
  >pname  h.count @ 0 ?do
    i ent@  ent #16 pname #16 compare 0=
    if  i unloop exit  then
  loop  -1 ;

\ Add an empty file named PNAME at the free mark.
: ram-add ( -- i | -1 )
  h.count @ max-files = if  -1 exit  then
  ent /ent erase  pname ent #16 move
  h.free @ ent-start !
  h.count @ dup ent!  1 h.count +!  hdr! ;

variable o-fam
: ram-attach ( i -- fileid ior )  \ O-FAM, a free slot
  free-slot dup h-slot >r
  swap 1+ r@ !  0 r@ h.pos !  o-fam @ r> h.write !
  $100 +  0 ;

\ As on the drive: writing needs a new name, and
\ R/W means writing. One writer at a time, so that
\ the file being written stays the last one.
: ram-open ( c-addr u fam -- fileid ior )
  o-fam !
  2dup name-ok? 0= free-slot 0< or
  if  2drop 0 #-37 exit  then
  ram-find
  o-fam @ if
    0< 0= writing? or if  0 #-37 exit  then
    ram-add dup 0< if  drop 0 #-37 exit  then
  else
    dup 0< if  drop 0 #-38 exit  then
  then
  ram-attach ;

variable io-h    \ slot of the transfer
variable io-u
\ Select an open file and load its entry.
: h-ok? ( fileid -- flag )
  $FF and  dup max-open u< 0=  if  drop false exit  then
  h-slot dup io-h !
  @ dup if  dup 1- ent@  then  0<> ;
: h-left ( -- u )  ent-len @  io-h @ h.pos @ - ;
: h-skip ( u -- )  io-h @ h.pos +! ;
: ram-fetch ( c-addr u1 -- u2 )  \ does not move on
  h-left umin  dup >r
  ent-start @ io-h @ h.pos @ +  swap rd-fetch  r> ;

: ram-close-file ( fileid -- ior )
  h-ok? if  0 io-h @ !  0  else  #-37  then ;

: ram-read-file ( c-addr u1 fileid -- u2 ior )
  h-ok? 0= if  2drop 0 #-37 exit  then
  ram-fetch dup h-skip  0 ;

\ Index of the first newline, or u if there is none.
\ Not SCAN: that costs 1.5 ms a character here, which
\ made reading slower than from the drive.
: find-nl ( c-addr u -- k )
  dup 0 ?do
    over i + c@ #10 = if  drop i leave  then
  loop  nip ;

\ The store copies by itself, so fetch straight into
\ the caller's buffer (u1+2 bytes, as the standard
\ asks) and then look for the newline.
: ram-read-line ( c-addr u1 fileid -- u2 flag ior )
  h-ok? 0= if  2drop 0 0 #-37 exit  then
  h-left 0= if  2drop 0 0 0 exit  then
  dup io-u !  over swap 1+ ram-fetch    ( c-addr n )
  dup >r find-nl  dup r> <              ( k found? )
  if  dup 1+ h-skip  else  io-u @ umin  dup h-skip  then
  true 0 ;

: ram-write-file ( c-addr u fileid -- ior )
  h-ok? 0= if  2drop #-37 exit  then
  io-h @ h.write @ 0=  if  2drop #-37 exit  then
  dup rd-limit @ h.free @ - u>
  if  2drop #-37 exit  then    \ disk full
  dup >r  h.free @ swap rd-stash
  r@ ent-len +!  r> h.free +!
  io-h @ @ 1- ent!  hdr!  0 ;

create lf-byte 1 allot  #10 lf-byte c!
: ram-write-line ( c-addr u fileid -- ior )
  dup >r ram-write-file
  ?dup if  r> drop exit  then
  lf-byte 1 r> ram-write-file ;

\ Scratch space borrowed above HERE: nothing is
\ reserved. Used only inside one word.
: rd-tmp ( -- a-addr )  here #64 + ;

\ Copy SRC up to the free mark down to DST. Each
\ piece is read whole before it is written, so the
\ overlap is safe going upwards. 1 KB pieces: the
\ Forth loop costs more than the copy, and 256-byte
\ pieces took 3 s to slide 60 KB.
: slide ( dst src -- )
  begin  dup h.free @ u<  while
    h.free @ over - #1024 umin >r
    rd-tmp over r@ rd-fetch
    over rd-tmp swap r@ rd-stash
    r@ +  swap r> +  swap
  repeat  2drop ;

variable d-i
variable d-len
: delete-entry ( i -- ior )
  dup entry-open? if  drop #-37 exit  then
  d-i !  1 h.busy !  hdr!    \ until the slide is done
  d-i @ ent@  ent-len @ d-len !
  ent-start @  dup d-len @ +  slide
  h.count @ d-i @ 1+ ?do
    i ent@  d-len @ negate ent-start +!  i 1- ent!
  loop
  d-len @ negate h.free +!  -1 h.count +!
  \ open files after it have moved down one entry
  max-open 0 do
    i h-slot @  d-i @ 1+  u> if  -1 i h-slot +!  then
  loop
  0 h.busy !  hdr!  0 ;

: ram-delete-file ( c-addr u -- ior )
  ram-find dup 0< if  drop #-38  else  delete-entry  then ;

\ Everything that could fail is checked before the
\ old file is deleted.
: ram-create-file ( c-addr u fam -- fileid ior )
  drop  1 o-fam !
  2dup name-ok? 0=  writing? or  free-slot 0< or
  if  2drop 0 #-37 exit  then
  ram-find dup 0< if  drop
  else  delete-entry ?dup if  0 swap exit  then  then
  ram-add dup 0< if  drop 0 #-37 exit  then
  ram-attach ;

: ram-rename-file ( c-addr1 u1 c-addr2 u2 -- ior )
  2dup name-ok? 0= if  2drop 2drop #-37 exit  then
  2dup ram-find 0< 0= if  2drop 2drop #-37 exit  then
  >r >r ram-find r> r>  rot
  dup 0< if  drop 2drop #-38 exit  then
  >r >pname  r>  dup ent@  pname ent #16 move  ent!  0 ;

\ Not a standard word.
: ram-dir ( -- )
  cr  h.count @ 0 ?do
    i ent@  ent  ent #16 0 scan nip #16 swap -  type
    space ent-len @ u. cr
  loop
  rd-limit @ h.free @ - u. ." bytes free" cr ;

\ --- Join these to the standard file words ---
: ram-name ( c-addr u -- c-addr2 u2 flag )
  dup #2 u< if  false exit  then
  over c@ $20 or [char] r =
  >r over 1+ c@ [char] : = r> and
  if  #2 /string true  else  false  then ;

: any-open-file ( c-addr u fam -- fileid ior )
  >r ram-name r> swap
  if  ram-open  else  disk-open-file  then ;
: any-close-file ( fileid -- ior )
  dup ram-id?
  if  ram-close-file  else  disk-close-file  then ;
: any-read-line ( c-addr u1 fileid -- u2 flag ior )
  dup ram-id?
  if  ram-read-line  else  disk-read-line  then ;
' open-file defer@ constant prev-open
' close-file defer@ constant prev-close
' read-line defer@ constant prev-read
' any-open-file IS open-file
' any-close-file IS close-file
' any-read-line IS read-line

\ A MARKER made before this file was loaded removes
\ it, so the File words must stop pointing here. HERE
\ is then below this word. The hook is put back before
\ the older one runs, which may remove itself too.
' (forget) defer@ constant prev-forget
: ram-forget ( -- )
  here ['] any-open-file u< if
    prev-open is open-file  prev-close is close-file
    prev-read is read-line  prev-forget is (forget)
  then  prev-forget execute ;
' ram-forget is (forget)

: read-file ( c-addr u1 fileid -- u2 ior )
  dup ram-id?
  if  ram-read-file  else  read-file  then ;
: write-file ( c-addr u fileid -- ior )
  dup ram-id?
  if  ram-write-file  else  write-file  then ;
: write-line ( c-addr u fileid -- ior )
  dup ram-id?
  if  ram-write-line  else  write-line  then ;
: create-file ( c-addr u fam -- fileid ior )
  >r ram-name r> swap
  if  ram-create-file  else  create-file  then ;
: delete-file ( c-addr u -- ior )
  ram-name
  if  ram-delete-file  else  delete-file  then ;
\ Renaming does not move a file between disks.
: rename-file ( c-addr1 u1 c-addr2 u2 -- ior )
  ram-name >r  2swap ram-name r> over <>
  if  drop 2drop 2drop #-37 exit  then
  >r 2swap r>
  if  ram-rename-file  else  rename-file  then ;

\ Not a standard word. Works between any two names:
\   s" x.fs" s" r:x.fs" copy-file throw
variable cp-src
variable cp-dst
variable cp-ior
: copy-piece ( -- more? )
  rd-tmp #256 cp-src @ read-file
  ?dup if  cp-ior ! drop false exit  then
  dup 0= if  exit  then
  rd-tmp swap cp-dst @ write-file  dup cp-ior !  0= ;
: copy-file ( c-addr1 u1 c-addr2 u2 -- ior )
  \ Onto itself would delete the source: creating
  \ a file first removes one of that name.
  2over 2over compare 0= if  2drop 2drop #-37 exit  then
  >r >r  r/o open-file
  ?dup if  nip r> drop r> drop exit  then  cp-src !
  r> r>  w/o create-file
  ?dup if  nip cp-src @ close-file drop exit  then
  cp-dst !  0 cp-ior !
  begin  copy-piece 0=  until
  cp-src @ close-file drop
  \ A read or write error, else the close's.
  cp-dst @ close-file  cp-ior @ ?dup if  nip  then ;
