\ DOUBLE.FS  Double-Number words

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


\ Loaded from disk on the C64:  include double
\ Not cross-compiled, to save image space.
\
\ The rest of the Double-Number word set is already
\ built in. A double is a 32-bit number held in two
\ stack cells, with the high cell on top.
\ m*/ is from extend.fs, dmin and dmax from stuff.fs.

: d0= ( d -- flag )
  or 0= ;

: d0< ( d -- flag )
  nip 0< ;

: d= ( d1 d2 -- flag )
  d- d0= ;

\ The high cells decide, as signed numbers. If they
\ are equal, the low cells decide, as unsigned ones.
: d< ( d1 d2 -- flag )
  rot                      \ lo1 lo2 hi2 hi1
  2dup = if  2drop u<  else  > nip nip  then ;

: d>s ( d -- n )
  drop ;

: dmin ( d1 d2 -- d )
  2over 2over d< 0= if  2swap  then  2drop ;

: dmax ( d1 d2 -- d )
  2over 2over d< if  2swap  then  2drop ;

\ d1*n2/u3 with a 48-bit product, so it cannot
\ overflow on the way. u3 must be positive.
\ Division on this build is floored (rounds down),
\ so a negative result with a remainder is pushed one
\ further from zero. The upstream version chooses this
\ with [if], which is not built in here.
: m*/ ( d1 n2 u3 -- d )
  >r s>d >r abs -rot       \ |n2| d1        R: u3 sign2
  s>d r> xor               \ |n2| d1 sign   R: u3
  r> swap >r >r            \ |n2| d1        R: sign u3
  dabs rot tuck um* 2swap um*
  swap >r 0 d+ r> -rot     \ product: low mid high
  r@ um/mod -rot r> um/mod \ qhigh rem qlow
  -rot r> if               \ qlow qhigh rem
    if  1 0 d+  then  dnegate
  else
    drop
  then ;

\ unsigned double less-than: as d<, but the high
\ cells are compared as unsigned too.
: du< ( ud1 ud2 -- flag )
  rot                      \ lo1 lo2 hi2 hi1
  2dup = if  2drop u<  else  u> nip nip  then ;

: 2value ( d "name" -- )
  create  here 2 cells allot  2!
  does> ( -- d )  2@ ;

\ The built-in TO stores one cell. This TO takes
\ its place for definitions made after this file
\ is loaded, so a program that does not load it
\ pays nothing. Every 2value has the same code
\ field, which tells them from a value.
0 0 2value 2v-kind

: to ( "name" -- )
  ' dup @ [ ' 2v-kind @ ] literal = if
    >body state @ if  postpone aliteral postpone 2!
    else  2!  then
  else
    state @ if  postpone aliteral postpone defer!
    else  defer!  then
  then ; immediate
