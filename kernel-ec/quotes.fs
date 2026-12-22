\ quote: S" and ." words

\ Authors: Anton Ertl, Bernd Paysan
\ Copyright (C) 1996,1998,1999,2002,2003,2007,2012,2019 Free Software Foundation, Inc.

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

\ this file comes last, because these words override cross' words.

require ./vars.fs

: CLiteral ( Compilation c-addr1 u ; run-time -- c-addr )
    2>r postpone ahead here 2r> s, >r postpone then
    r> postpone literal ; immediate restrict

: SLiteral ( Compilation c-addr1 u ; run-time -- c-addr2 u ) \ string
\G Compilation: compile the string specified by @i{c-addr1},
\G @i{u} into the current definition. Run-time: return
\G @i{c-addr2 u} describing the address and length of the
\G string.
    tuck 2>r postpone ahead here 2r> chars mem, align >r postpone then
    r> postpone literal postpone literal ; immediate restrict

\ \ abort"							22feb93py

: abort" ( compilation 'ccc"' -- ; run-time f -- ) \ core,exception-ext	abort-quote
\G If any bit of @i{f} is non-zero, perform the function of @code{-2 throw},
\G displaying the string @i{ccc} if there is no exception frame on the
\G exception stack.
    postpone if [char] " parse postpone cliteral postpone c(abort")
    postpone then ; immediate restrict

\ State-smart: the cross compiler's interpret/compile: words
\ do not dispatch on STATE in this embedded kernel.
: S" ( compilation 'ccc"' -- ; run-time -- c-addr u ) \ core,file s-quote
    [char] " parse
    state @ IF  postpone SLiteral  THEN ; immediate

: ." ( compilation 'ccc"' -- ; run-time -- )  \ core dot-quote
    [char] " parse
    state @ IF  postpone SLiteral postpone type  ELSE  type  THEN ; immediate



\ Core-ext words from extend.fs, which is not in the embedded kernel.
\ State-smart for the same reason as S" above (C" is compile-only).
: .( ( compilation&interpretation 'ccc<close-paren>' -- ) \ core-ext dot-paren
    [char] ) parse type ; immediate

: C" ( compilation "ccc<quote>" -- ; run-time -- c-addr ) \ core-ext c-quote
    [char] " parse dup #255 u> #-18 and throw postpone CLiteral
    ; immediate restrict

\ comp' leaves w xt here; w is the xt to compile for both normal and
\ immediate words, so it is dropped-to, as in extend.fs.
: [compile] ( compilation "name" -- ; run-time ? -- ? ) \ core-ext bracket-compile
    comp' drop compile, ; immediate

\ S\"  Literals here are hex.
\ The text is decoded into one of two buffers, used in turn, so an
\ interpreted string survives the next one. A buffer holds a whole
\ file line (80 hex = 128); a longer result throws -18.
create esc-bufs 100 allot
Variable esc-sel  \ offset of the last buffer used

\ pairs: letter after the backslash, byte it stands for
create esc-tab
  61 c, 07 c,  62 c, 08 c,  65 c, 1B c,  66 c, 0C c,
  6C c, 0A c,  6E c, 0A c,  71 c, 22 c,  72 c, 0D c,
  74 c, 09 c,  76 c, 0B c,  7A c, 00 c,

: esc-next ( -- c true | false )
    source >in @ tuck > IF  + c@ 1 >in +! true  ELSE  2drop false  THEN ;

: esc-add ( buf u c -- buf u+1 )
    over 80 u< 0= IF  #-18 throw  THEN
    >r 2dup + r> swap c! 1+ ;

: esc-digit ( -- n )
    esc-next IF  toupper 30 - dup 9 > IF  7 -  THEN  ELSE  0  THEN ;

: esc-map ( c -- c' ) \ \" and \\ fall through unchanged
    0B 0 DO
	esc-tab i 2* + dup c@ 2 pick =
	IF  1+ c@ nip unloop EXIT  THEN  drop
    LOOP ;

: esc-char ( buf u c -- buf u' )
    dup [char] m = IF  drop 0D esc-add 0A esc-add EXIT  THEN
    dup [char] x = IF
	drop esc-digit 4 lshift esc-digit + esc-add EXIT  THEN
    esc-map esc-add ;

: S\" ( compilation 'ccc"' -- ; run-time -- c-addr u ) \ core-ext,file-ext s-backslash-quote
    esc-sel @ 80 xor dup esc-sel ! esc-bufs + 0
    BEGIN  esc-next  WHILE  dup [char] " <>  WHILE
	    dup [char] \ = IF  drop esc-next IF  esc-char  THEN
	    ELSE  esc-add  THEN
    REPEAT  drop  THEN
    state @ IF  postpone SLiteral  THEN ; immediate
