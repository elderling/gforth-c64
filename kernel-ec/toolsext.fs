\ TOOLSEXT.FS  Conditional compilation

\ Authors: Anton Ertl, Bernd Paysan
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


\ Loaded from disk on the C64:  include toolsext
\ Not cross-compiled, to save image space.
\
\ Follows the Forth 2012 reference implementation
\ of [IF] [ELSE] [THEN]. GForth's own version swaps
\ in a special word list, which needs search-order
\ internals that this kernel does not have.
\ Gforth's extras ([IFDEF] [DO] and so on) are not
\ here.

\ True if the two strings match, ignoring case.
\ (The kernel's own capscomp has no header.)
: [word=] ( c-addr1 u1 c-addr2 u2 -- flag )
  rot over <> if  drop 2drop false exit  then
  0 ?do                  ( a1 a2 )
    over i + c@ toupper
    over i + c@ toupper <>
    if  2drop false unloop exit  then
  loop
  2drop true ;

\ Change the nesting level for one skipped word.
\ Level 0 means: stop skipping.
: [level] ( n c-addr u -- n' )
  2dup s" [if]" [word=] if  2drop 1+ exit  then
  2dup s" [else]" [word=] if
    2drop 1- dup if 1+ then  exit  then
  s" [then]" [word=] if  1-  then ;

\ Discard words, reading more lines as needed,
\ up to the matching [else] or [then].
: [else] ( -- )
  1
  begin
    begin  parse-name dup  while
      [level]  dup 0= if  drop exit  then
    repeat
    2drop
    refill 0=
  until
  drop ; immediate

: [if] ( flag -- )
  0= if  postpone [else]  then ; immediate

\ Only a marker for [if] and [else] to find.
: [then] ( -- ) ; immediate

: [defined] ( "name" -- flag )
  parse-name find-name 0<> ; immediate

: [undefined] ( "name" -- flag )
  postpone [defined] 0= ; immediate
