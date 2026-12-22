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
