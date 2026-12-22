\ STRING.FS  String words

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


\ Loaded from disk on the C64:  include string
\ Not cross-compiled, to save image space.
\
\ The rest of the String word set (compare /string
\ cmove move sliteral) is already built in.
\ -trailing is from kernel/int.fs, blank and search
\ from extend.fs.

\ Shorten the string to leave off trailing spaces.
: -trailing ( c-addr u1 -- c-addr u2 )
  begin
    dup
  while
    1- 2dup + c@ bl <>
  until  1+  then ;

\ Fill u characters with spaces.
: blank ( c-addr u -- )
  bl fill ;

\ Find string 2 in string 1. If found, c-addr3 u3
\ is the rest of string 1 from the match on. If
\ not, it is string 1 unchanged.
: search ( c-addr1 u1 c-addr2 u2 -- c-addr3 u3 flag )
  2>r 2dup                 \ R: the sought string
  begin
    dup r@ >=              \ enough left to match?
  while
    2dup 2r@ string-prefix? if
      2swap 2drop 2r> 2drop true exit
    then
    1 /string
  repeat
  2drop 2r> 2drop false ;
