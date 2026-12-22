\ FILE.FS  File words that are not built in

\ Authors: Anton Ertl, Bernd Paysan, Neal Crook, Jens Wilke, Gerald Wodni
\ Copyright (C) 1995,1998,2000,2003,2005,2007,2009,2010,2012,2019 Free Software Foundation, Inc.

\ This file is part of Gforth.

\ Gforth is free software; you can redistribute it and/or
\ modify it under the terms of the GNU General Public License
\ as published by the Free Software Foundation, either version 3
\ of the License, or (at your option) any later version.

\ This program is distributed in the hope that it will be useful,
\ but WITHOUT ANY WARRANTY; without even the implied warranty of
\ MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
\ GNU General Public License for more details.

\ You should have received a copy of the GNU General Public License
\ along with this program. If not, see http://www.gnu.org/licenses/.
\ Loaded from disk on the C64:  include file
\ Not cross-compiled, to save image space. It uses
\ the built-in file words in kernel-ec/c64io.fs.
\
\ R/W is not here yet: a 1541 sequential file is
\ open for reading or for writing, never both.
\ See "File" in GOALS.md.

\ Every file is read and written byte for byte, so
\ "binary" changes nothing.
: bin ( fam -- fam ) ;

\ u2 is 0 once the end of the file has been read.
\ Shares the end-of-file note with READ-LINE, so it
\ has the same limit: only one file at its end is
\ remembered (eof-lfn).
\ ST is cleared after CHKIN so that another file's
\ end is not taken for this one's.
: read-file ( c-addr u1 fileid -- u2 ior )
  dup rd-lfn !
  dup eof-lfn @ = if drop 2drop 0 0 exit then
  k-chkin if 2drop 0 #-37 exit then
  0 #144 c!  \ clear ST ($90)
  0 ( c-addr u1 u2 )
  begin 2dup u> while
    k-chrin
    3 pick 2 pick + c!  1+
    k-readst ?dup if
      k-clrchn
      \ Bit 64 = end of file. Bit 2 as well means
      \ we were already past it (the note was lost
      \ to another file), so the byte is not real.
      dup #64 and 0= if drop 2drop 0 #-37 exit then
      2 and if 1- then
      rd-lfn @ eof-lfn !  nip nip 0 exit
    then
  repeat
  k-clrchn nip nip 0 ;

\ x is always 0. ior is 0 if the file can be read.
: file-status ( c-addr u -- x ior )
  r/o open-file dup if exit then
  drop close-file 0 swap ;

\ DELETE-FILE and RENAME-FILE send a command to
\ the drive on channel 15. name-ok? and scratch
\ are in c64io.fs, shared with CREATE-FILE.

create cmd-buf #40 allot
Variable cmd-len

: cmd+ ( c-addr u -- )
  dup >r cmd-buf cmd-len @ + swap move
  r> cmd-len +! ;

: cmd-send ( -- ior )
  cmd-open
  cmd-buf cmd-len @ 2dup >petscii
  #15 write-file if #-37 exit then
  drive-ior ;

\ The drive does not call it an error to scratch a
\ file that is not there, so look for it first.
: delete-file ( c-addr u -- ior )
  2dup name-ok? 0= if 2drop #-37 exit then
  2dup file-status nip ?dup if nip nip exit then
  scratch ;

\ Fails if the new name is already in use.
: rename-file ( c-addr1 u1 c-addr2 u2 -- ior )
  2dup name-ok? >r  2over name-ok? r> and 0=
  if 2drop 2drop #-37 exit then
  0 cmd-len !  s" r0:" cmd+  cmd+
  s" =" cmd+  cmd+  cmd-send ;
