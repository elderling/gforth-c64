\ TOOLS.FS     Toolkit extentions                      2may93jaw

\ Authors: Anton Ertl, Bernd Paysan
\ Copyright (C) 1995,1998,1999,2001,2003,2006,2007,2011,2012,2019 Free Software Foundation, Inc.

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

\ Loaded from disk on the C64: include tools
\ Not cross-compiled, to save image space, so
\ no cross directives here. The screen is 40
\ columns. SEE is not here.

base @ decimal

\ .S

variable maxdepth-.s  9 maxdepth-.s !

: .s ( -- )
  ." <" depth 0 .r ." > "
  depth 0 max maxdepth-.s @ min
  dup 0 ?do  dup i - pick .  loop
  drop ;

\ ?

: ? ( a-addr -- )  @ . ;

\ DUMP: 8 bytes a line, 38 columns:
\ "aaaa: hh hh hh hh hh hh hh hh cccccccc"

: .byte ( c -- )  space 0 <# # # #> type ;

\ Only printable ASCII: other bytes can be
\ screen control codes.
: .char ( c -- )
  dup 32 127 within 0= if drop [char] . then
  emit ;

: dump-line ( addr n -- )  \ n is 1 to 8
  cr over 0 <# # # # # #> type [char] : emit
  8 0 do
    i over < if over i + c@ .byte
    else 3 spaces then
  loop
  space 0 ?do dup i + c@ .char loop drop ;

: dump ( addr u -- )
  base @ >r 16 base !
  begin dup while
    2dup 8 min dump-line
    dup 8 min /string
  repeat
  2drop r> base ! cr ;

\ WORDS
\ Wraps before column 39: filling all 40
\ would leave a blank line after the CR.

\ One thread after another, newest first within each, so the
\ latest definitions are not all at the top. Merging the threads
\ into age order took about 15 s against 6 s for this (sim);
\ the standard sets no order. Lists the first word list in the
\ search order (CONTEXT, in int.fs).
: words-thread ( col nt -- col' )
  begin dup while
    2dup name>string nip + 39 >= if
      cr nip 0 swap
    then
    dup name>string dup 1+ >r type space
    r> under+
    @
  repeat
  drop ;
: words ( -- )
  cr 0 context @ #threads 0 ?do   ( col slot )
    dup >r @ words-thread r> cell+
  loop
  2drop cr ;

base !
