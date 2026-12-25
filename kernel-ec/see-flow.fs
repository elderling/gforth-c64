\ SEE-FLOW.FS  Rebuild IF, BEGIN and DO structures for SEE

\ Copyright (C) 2026 Free Software Foundation, Inc.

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


\ Loaded from disk on the C64:  include see-flow
\ It loads SEE itself if that is not there yet.
\ It replaces see-thread, so SEE itself does not change.
\
\ CASE comes out as the IF ... ELSE chain it compiles to. A
\ definition that jumps in unusual ways (CS-ROLL and the like)
\ is shown with the nearest structure words.

\ One after another, not nested, as in see.fs
require opcodes
require disasm
require see

base @ decimal

\ All branches of the definition, source and destination
32 constant see-max
create see-src see-max cells allot
create see-dst see-max cells allot
variable see-n
variable see-last  \ the final ;s
: see-src@ ( i -- p )  cells see-src + @ ;
: see-dst@ ( i -- p )  cells see-dst + @ ;
: see-add ( p -- )
  see-n @ see-max = abort" see: too many branches"
  dup see-n @ cells see-src + !
  see-target see-n @ cells see-dst + !  1 see-n +! ;
: see-collect ( body -- )
  0 see-n !  dup see-end see-last !
  begin dup see-last @ u< while
    dup see-branch? if dup see-add then
    see-next
  repeat drop ;

\ An empty BEGIN AGAIN branches to itself.
: see-back? ( p -- f )  dup see-target swap u> 0= ;
: see-loop? ( xt -- f )
  dup ['] (loop) = over ['] (+loop) = or swap ['] (next) = or ;
\ LEAVE jumps to the UNLOOP that follows LOOP
: see-leave? ( p -- f )
  see-target dup @ ['] unloop = if 2 cells - @ see-loop? exit then
  drop false ;

\ Does the branch at src end with a THEN at p? q is the item
\ before p. After ELSE, or the REPEAT of a WHILE, it does not.
variable see-p
variable see-q
: see-closes? ( src -- f )
  dup see-p @ u< 0= if drop false exit then
  dup see-leave? if drop false exit then
  dup @ ['] branch = if drop true exit then
  see-q @ dup 0= if 2drop true exit then
  dup see-branch? 0= if 2drop true exit then
  dup @ ['] branch <> if 2drop true exit then
  dup see-leave? if 2drop true exit then
  dup see-back? if see-target swap u> exit then
  2drop false ;

\ Is there a ?branch to p from before 'from'?
: see-if-to? ( p from -- f )
  see-n @ 0 ?do
    over i see-dst@ = if
      i see-src@ @ ['] ?branch = if
        i see-src@ over u< if 2drop true unloop exit then
      then
    then
  loop 2drop false ;
\ Is the backward branch at p the REPEAT of a WHILE?
: see-repeat? ( p -- f )
  see-n @ 0 ?do
    i see-src@ @ ['] ?branch = if
      dup 2 cells + i see-dst@ = if
        dup see-target i see-src@ u> 0= if drop true unloop exit then
      then
    then
  loop drop false ;
: see-while? ( p -- f )
  dup see-target 2 cells -
  dup @ ['] branch <> if 2drop false exit then
  dup see-back? 0= if 2drop false exit then
  see-target swap u> 0= ;

\ Layout: structure words get their own line
variable see-fresh
: see-flush ( -- )  see-fresh @ if see-nl 0 see-fresh ! then ;
: see-kw ( c-addr u -- )  see-nl see-word true see-fresh ! ;
: see-in ( -- )  2 see-level +! ;
: see-out ( -- )  -2 see-level +! ;

: see-thens ( p -- )
  see-n @ 0 ?do
    dup i see-dst@ = if
      i see-src@ see-closes? if see-out s" then" see-kw then
    then
  loop drop ;
: see-begins ( p -- )
  see-n @ 0 ?do
    dup i see-dst@ = if
      dup i see-src@ u> 0= if s" begin" see-kw see-in then
    then
  loop drop ;

: see-branch ( p -- )
  dup see-leave? if drop see-flush s" leave" see-word exit then
  dup see-back? if
    see-out see-repeat? if s" repeat" else s" again" then see-kw
    exit
  then
  dup 2 cells + swap see-if-to?
  if see-out s" else" else s" ahead" then see-kw see-in ;
: see-?branch ( p -- )
  dup see-back? if drop see-out s" until" see-kw exit then
  see-while? if
    see-out s" while" see-kw see-in
  else s" if" see-kw see-in then ;

\ Show the item at p and return the address after it
: see-unloop ( p -- p' )  dup @ ['] unloop = if cell+ then ;
: see-step ( p -- p' )
  dup see-jump? 0= if
    dup @ ['] 0= = if
      dup cell+ dup see-branch? if
        dup see-leave? if
          see-q !  see-flush s" ?leave" see-word  3 cells + exit
        then
      then drop
    then
    dup see-q !
    dup see-does? if
      0 see-level !  s" does>" see-kw  2 see-level !  see-next exit
    then
    dup @ ['] (do) = if s" do" see-kw see-in cell+ exit then
    dup @ ['] (for) = if s" for" see-kw see-in cell+ exit then
    see-flush
    dup @ ['] ;s = if s" exit" see-word cell+ exit then
    dup see-item see-next exit
  then
  dup see-q !
  dup @ dup ['] branch = if drop dup see-branch else
  dup ['] ?branch = if drop dup see-?branch else
  dup ['] (?do) = if drop s" ?do" see-kw see-in else
  see-out
  dup ['] (loop) = if drop s" loop" else
  ['] (+loop) = if s" +loop" else s" next" then then
  see-kw 2 cells + see-unloop exit
  then then then
  2 cells + ;

: see-flow ( body -- )
  dup see-collect  0 see-q !  true see-fresh !
  begin dup see-last @ u< while
    dup see-p !  dup see-thens  dup see-begins
    see-step
  repeat
  dup see-p !  dup see-thens  see-begins
  see-flush s" ;" see-word ;

' see-flow is see-thread

base !
