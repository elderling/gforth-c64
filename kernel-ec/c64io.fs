\ High-level C64 ANS File I/O, binary load/save, and INCLUDE
\ Compiled after kernel-ec/cbr.fs and kernel-ec/saccept.fs

decimal

: ascii>petscii ( c -- c' )
  dup 97 123 within if 223 and exit then
  dup 65 91 within if 128 or exit then
  dup 123 = if drop 179 exit then
  dup 124 = if drop 165 exit then
  dup 125 = if drop 171 exit then
  dup 126 = if drop 177 exit then
  dup 96 = if drop 173 then ;

: petscii>ascii ( c -- c' )
  dup 65 91 within if 32 or exit then
  dup 193 219 within if 127 and exit then
  dup 179 = if drop 123 exit then
  dup 165 = if drop 124 exit then
  dup 171 = if drop 125 exit then
  dup 177 = if drop 126 exit then
  dup 173 = if drop 96 then ;

: >petscii ( c-addr u -- )
  0 ?do
    dup i + dup c@ ascii>petscii swap c!
  loop drop ;

: >ascii ( c-addr u -- )
  0 ?do
    dup i + dup c@ petscii>ascii swap c!
  loop drop ;

\ Copy, so the caller's string is untouched.
: >petscii-name ( addr u -- fname-buf u' )
  63 min dup >r
  fname-buf swap
  0 ?do
    over i + c@ ascii>petscii
    over i + c!
  loop
  nip r> ;

: drive@ ( -- dev )
  drive @ dup 8 < over 15 > or if drop default-drive dup drive ! then ;

\ The KERNAL gives no way to ask for a free
\ logical file number, so read its table.
\ Raw KERNAL locations used in this file
\ (the only ones we read or write, besides
\ the documented JSR entry points):
\   $90 =144  ST, the I/O status byte
\   $98 =152  number of open files
\   $0259=601 logical file numbers (10 slots)
\   $0263=611 device numbers, same slots
\ A file number doubles as the drive
\ channel, so two open files must differ.
: lfn-slot ( lfn -- index | -1 )
  \ KERNAL file table: count $98,
  \ logical file numbers at $259
  -1 swap 152 c@ 0 ?do
    dup 601 i + c@ = if nip i swap then
  loop drop ;

\ Skip numbers still in use.
: alloc-lfn ( -- lfn )
  begin
    next-lfn @ dup 2 < over 14 > or
    if drop 2 then
    dup 1+ next-lfn !
    dup lfn-slot 0< 0=
  while drop repeat ;

\ OPEN of a missing file SUCCEEDS on the
\ KERNAL side; only the drive's error
\ channel (15) reports it. So after each
\ OPEN we read channel 15.
\ Closing channel 15 closes EVERY open
\ file on a 1541, so it is opened once
\ and left open. (Words in c64dos.fs that
\ close it would break a file being
\ included; they are not meant to be
\ used from inside one.) Reopened only if
\ the drive number has changed.
: cmd-open ( -- )
  15 lfn-slot dup 0< 0= if
    611 + c@ drive@ = if exit then  \ $0263
    15 k-close
  else drop then
  15 drive@ 15 k-setlfs
  fname-buf 0 k-setnam k-open drop ;

: drive-digit ( -- n ) k-chrin 48 - ;

\ 0, or a THROW code: -38 (non-existent
\ file, drive error 62) or -37 (any other
\ drive error of 20 or more).
: drive-ior ( -- ior )
  cmd-open
  0 144 c!  \ clear ST ($90)
  15 k-chkin ?dup if drop -37 exit then
  drive-digit 10 * drive-digit +
  begin
    k-chrin 13 = k-readst 0<> or
  until
  k-clrchn
  dup 20 < if drop 0 exit then
  62 = if -38 else -37 then ;

\ The device's status is not kept between reads, so
\ read-line must remember which files reached their
\ end. File numbers are 2 to 14 (alloc-lfn), and
\ each has its own byte, indexed by the number (0 and
\ 1 are unused). A bit mask would be smaller, but
\ LSHIFT is a Forth loop and EOF? runs for every
\ line. OPEN-FILE clears the byte.
\ Only disk file numbers may be passed here.
Variable eof-flags  #13 allot
Variable rd-lfn

: eof? ( lfn -- flag ) eof-flags + c@ 0<> ;
: -eof ( lfn -- ) eof-flags + 0 swap c! ;
: +eof ( lfn -- ) eof-flags + 1 swap c! ;

\ FILE TYPE. Files written with the File words are
\ SEQ, the Commodore type for data and text. PRG
\ means "can be LOADed into RAM" (its first two
\ bytes are the load address), so only BSAVE, which
\ uses KERNAL SAVE, makes PRG files.
\ The drive assumes PRG when a name gives no type,
\ so a write must say ",S,W". It must also use a
\ data channel (2-14): channels 0 and 1 are the
\ LOAD and SAVE shortcuts, which force the mode and
\ default to PRG. We use the file number.
\ Reading needs no suffix: any type opens.
\ R/W is opened for writing: a SEQ file cannot do
\ both (see "File" in GOALS.md).
\ https://www.pagetable.com/?p=1038

\ Append ",S,W" in PETSCII. fname-buf holds 64.
: seq-write ( c-addr u -- c-addr u2 )
  60 min 2dup + >r
  44 r@ c!  83 r@ 1+ c!  44 r@ 2 + c!  87 r> 3 + c!
  4 + ;

: disk-open-file ( c-addr u fam -- fileid ior )
  >r >petscii-name  r> if seq-write then
  alloc-lfn dup -eof dup drive@
  over k-setlfs
  rot rot k-setnam
  0 144 c!  \ clear ST ($90)
  k-open if -37 else drive-ior then
  dup if swap k-close 0 swap then ;

\ OPEN-FILE, CLOSE-FILE and READ-LINE are deferred
\ so that a library can add another kind of file
\ (include ramdisk). INCLUDED is compiled into the
\ image and calls these three, so redefining them
\ later would not reach it. The other file words
\ have no caller here and are simply redefined.
defer open-file ( c-addr u fam -- fileid ior )
' disk-open-file IS open-file

\ The drive reads these as "any name" or "another
\ name". Passed through, one scratch command could
\ erase many files, so such names are refused.
\ 16 is the longest name a disk can hold.
: name-ok? ( c-addr u -- flag )
  dup 1 17 within 0= if 2drop false exit then
  0 ?do
    dup i + c@
    dup [char] * = over [char] ? = or
    over [char] , = or swap [char] = = or
    if drop unloop false exit then
  loop drop true ;

\ Send "S0:name" to the drive. A file that is not
\ there is not an error. The caller checks name-ok?.
: scratch ( c-addr u -- ior )
  cmd-open
  15 k-chkout if drop 2drop -37 exit then
  83 k-chrout 48 k-chrout 58 k-chrout  \ "S0:"
  0 ?do
    dup i + c@ ascii>petscii k-chrout
  loop drop
  k-clrchn drive-ior ;

\ A new file with nothing written to it is not quite
\ empty on disk: the drive stores one CR. See the
\ note at READ-LINE.
\
\ Forth 2012: an existing file is emptied. The
\ drive will not do that, so scratch it first.
\ (Its "@0:" replace syntax is unreliable on a
\ 1541.) Do not use on a file that is still open.
: create-file ( c-addr u fam -- fileid ior )
  drop 2dup name-ok? 0= if 2drop 0 -37 exit then
  2dup scratch ?dup if nip nip 0 swap exit then
  w/o open-file ;

\ A full disk shows only on the drive's error
\ channel, so ask after closing: this is where a
\ failed write is reported.
: disk-close-file ( fileid -- ior )
  k-close drive-ior ;
defer close-file ( fileid -- ior )
' disk-close-file IS close-file

\ VERY SHORT FILES read back wrongly. This is the
\ drive, not this code, and BASIC sees the same.
\ A file holding one byte, x, reads as four bytes:
\ x, 0, 2, x. That includes a new "empty" file,
\ because the drive cannot send zero bytes and so
\ stores a CR (13) in it. Reading it therefore
\ gives one junk line, not end of file.
\ The bug is documented for all Commodore drives
\ (not CMD drives): https://www.pagetable.com/?p=1038
\ That page says one OR TWO byte files. In VICE's
\ 1541 two-byte files read correctly; real hardware
\ is not tested.
\ No workaround, on purpose: a real four-byte file
\ can hold the same bytes, so only reading the
\ disk's sectors could tell them apart.
\ READ-FILE is affected in the same way.
: disk-read-line ( c-addr u1 fileid -- u2 flag ior )
  dup rd-lfn !
  dup eof? if drop 2drop 0 0 0 exit then
  k-chkin dup if nip nip 0 0 rot exit then drop
  \ already at the end before reading anything
  over 0<> k-readst 0<> and
  if k-clrchn 2drop 0 0 0 exit then
  k-line
  if rd-lfn @ +eof dup 0<> else -1 then
  k-clrchn 0 ;
defer read-line ( c-addr u1 fileid -- u2 flag ior )
' disk-read-line IS read-line

: write-file ( c-addr u fileid -- ior )
  k-chkout dup if nip nip exit then drop
  0 ?do
    dup i + c@
    k-chrout
  loop
  drop k-clrchn 0 ;

: write-line ( c-addr u fileid -- ior )
  dup >r write-file dup if r> drop exit then drop
  10 r> k-chkout drop k-chrout k-clrchn 0 ;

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
  inc-fid @ (evaluate)
  r> >in !  r> #tib !  r> >tib ! ;

Variable inc-line
Variable inc-len
Variable inc-depth
Variable inc-paren  \ in a ( comment

\ State per nesting level lives on the
\ return stack (see INCLUDED), the line
\ buffer per level in line-buf.
\ INC-BUF is used for every line but changes only
\ with INC-DEPTH, so its address is kept rather
\ than multiplied out each time. Call SET-INC-BUF
\ after every change to INC-DEPTH.
Variable inc-bufp

: set-inc-buf ( -- )
  inc-depth @ 1-
  /file-line 2 + * line-buf + inc-bufp ! ;
: inc-buf ( -- addr ) inc-bufp @ ;

\ Forth 2012 lets ( span lines in a file.
\ ( itself only calls this when it finds
\ no ) on the line. We say "in a file"
\ by checking that the source is inside
\ line-buf, so ( in an EVALUATEd string
\ or typed at the keyboard stays on one
\ line. inc-eval then skips lines until
\ one has the ).
: paren-open ( -- )
  source drop line-buf -
  /file-line 2 + /file-depth * u<
  if -1 inc-paren ! then ;
' paren-open IS (unclosed)

: inc-eval ( c-addr u -- )
  inc-paren @ if
    [char] ) scan
    dup 0= if 2drop exit then
    1 /string  0 inc-paren !
  then
  eval-line ;

\ Read the next line of the current file
\ into this level's buffer.
: inc-read ( -- flag )
  inc-buf /file-line 1+
  inc-fid @ read-line throw
  if inc-len !  1 inc-line +!  true
  else drop false then ;

\ REFILL from a file: the source is already
\ this level's buffer, so only its length
\ and >IN change.
: file-refill ( -- flag )
  inc-read dup
  if inc-len @ #tib !  0 >in ! then ;
' file-refill IS (refill-file)

: (included) ( -- )
  begin inc-read while
    inc-buf inc-len @ inc-eval
  repeat ;

: ?inc-depth ( -- )
  inc-depth @ /file-depth =
  abort" include nested too deeply" ;

\ Interpret an open file from its current
\ position to the end, then close it.
\ Line numbers in reports count from where
\ reading started.
\ Each level saves the loader's variables
\ on the return stack, runs its file with
\ CATCH, and restores them, so an error
\ unwinds every level and each prints
\ its own "line N:" report.
\ The file stays open while its lines run,
\ which is what limits depth (see
\ file-depth in arch/6502/mach.fs).
: include-file ( i*x fileid -- j*x )
  ?inc-depth
  inc-fid @ >r  inc-line @ >r
  inc-len @ >r  inc-paren @ >r
  inc-fid !  0 inc-line !
  0 inc-paren !  1 inc-depth +!  set-inc-buf
  ['] (included) catch
  \ No report for -56 (QUIT passing through)
  \ or -1 (ABORT, which is silent).
  dup 0<> over -&56 <> and over -1 <> and if
    cr ." line " inc-line @ 0 .r ." : "
    inc-buf inc-len @ type
  then
  inc-fid @ close-file drop
  -1 inc-depth +!  set-inc-buf
  r> inc-paren !
  r> inc-len !  r> inc-line !
  r> inc-fid !
  throw ;

\ The depth is checked before the OPEN: a
\ drive with no free channel would report
\ only a file error.
: included ( c-addr u -- )
  ?inc-depth
  2dup r/o open-file throw >r
  +included  r> include-file ;

: include ( "filename" -- )
  parse-name included ;

\ Load a file only if it has not been loaded yet.
: required ( i*x c-addr u -- j*x )
  2dup included? if 2drop else included then ;
: require ( i*x "filename" -- j*x )
  parse-name required ;
