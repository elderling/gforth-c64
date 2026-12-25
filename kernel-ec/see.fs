\ SEE.FS  A small decompiler for the C64 build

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


\ Loaded from disk on the C64:  include see
\ This file lists a definition item by item, with offsets.
\ For IF, loops and so on, also:  include see-flow
\ CODE words are shown as machine code, so this loads
\ the disassembler (disasm.fs) too.
\
\ Written for this kernel rather than ported: GForth's see.fs
\ needs locals, quotations and dynamic strings, and does not
\ know how this kernel compiles strings.
\
\ What a thread looks like here (all offsets are relative to
\ the cell that holds them):
\   lit n          branch off       ?branch off
\   (?do) off      (loop) off       (+loop) off    (next) off
\   (.") (S") (abort")   then a counted string
\   S" ."    branch off, chars, lit addr, lit len
\   C"       branch off, counted string, lit addr
\   ABORT"   ?branch off, C" as above, c(abort")
\   DOES>    lit stub, !does, ;s, 4 byte stub, thread

base @ decimal

\ disasm requires opcodes itself, but loading that
\ first keeps the files from nesting one deeper: only
\ three can be open (file-depth, arch/6502/mach.fs).
require opcodes
require disasm

\ Names.  >head-noprim crashes on this build, and primitives
\ are reached through alias headers, so search the word list.
\ A header matches if xt is its code field (a normal word) or
\ is stored in it (an alias).
: see-thread ( xt slot -- xt nt|0 )
  begin @ dup while
    2dup name>string + cfaligned
    2dup = >r @ = r> or if exit then
  repeat ;
\ The newest match over all the threads of all the word lists.
\ WORDLISTS links the lists made by order.fs (see it there).
: see-wid ( best xt wid -- best xt )
  #threads 0 ?do   ( best xt slot )
    2dup see-thread nip >r
    rot r> 2dup u< if swap then drop
    -rot cell+
  loop
  drop ;
: see-xt>nt ( xt -- nt|0 )
  0 swap forth-wordlist see-wid
  wordlists @
  begin dup while
    dup >r #threads cells - see-wid r> @
  repeat
  2drop ;

\ Output, kept within the 40 column screen.
variable see-col
variable see-level
: see-nl ( -- )  cr see-level @ dup spaces see-col ! ;
: see-room ( u -- )  see-col @ + 39 > if see-nl then ;
: see-type ( c-addr u -- )  dup see-col +! type ;
: see-sp ( -- )  space 1 see-col +! ;
: see-word ( c-addr u -- )  dup see-room see-type see-sp ;
: see-num$ ( n -- c-addr u )
  dup >r abs 0 <# #s r> 0< if [char] - hold then #> ;
: see-num ( n -- )  see-num$ see-word ;
: see-quoted ( c-addr u prefix u -- )
  2 pick over + 2 + see-room
  see-type see-sp see-type [char] " emit 1 see-col +! see-sp ;

\ A word inside a definition. An immediate one can only have
\ got there through POSTPONE.
: see-body-word ( xt -- )
  see-xt>nt dup 0= if drop s" ???" see-word exit then
  dup cell+ c@ 64 and if s" postpone" see-word then
  name>string see-word ;

\ Recognising what is at address p in a thread
: see-target ( p -- target )  cell+ dup @ + ;
: see-str? ( p -- f )  \ a branch over string characters
  dup @ ['] branch <> if drop false exit then
  dup see-target 2dup u< 0= if 2drop false exit then
  dup @ ['] lit <> if 2drop false exit then
  cell+ @ swap 2 cells + = ;
: see-abort? ( p -- f )
  dup @ ['] ?branch <> if drop false exit then
  dup see-target swap 2 cells +
  dup see-str? 0= if 2drop false exit then
  see-target
  dup 2 cells + @ ['] c(abort") = >r 3 cells + = r> and ;
: see-does? ( p -- f )
  dup @ ['] lit = if 2 cells + @ ['] !does = exit then
  drop false ;
: see-postpone? ( p -- f )
  dup @ ['] lit = if 2 cells + @ ['] compile, = exit then
  drop false ;
: see-slit? ( s -- f )  \ lit addr lit len, not just lit addr
  dup 2 cells + @ ['] lit <> if drop false exit then
  dup cell+ @ over 3 cells + @ + aligned = ;
: see-counted? ( xt -- f )
  dup ['] (.") = over ['] (S") = or swap ['] (abort") = or ;
: see-arg? ( xt -- f )  \ takes a branch offset
  dup ['] branch = if drop true exit then
  dup ['] ?branch = if drop true exit then
  dup ['] (?do) = if drop true exit then
  dup ['] (loop) = if drop true exit then
  dup ['] (+loop) = if drop true exit then
  ['] (next) = ;
: see-jump? ( p -- f )  \ a jump that is not part of a string
  dup see-str? over see-abort? or if drop false exit then
  @ see-arg? ;
: see-branch? ( p -- f )  \ branch or ?branch only
  dup see-jump? 0= if drop false exit then
  @ dup ['] branch = swap ['] ?branch = or ;

\ The address of the item after the one at p
: see-str-end ( p -- p' )
  see-target dup see-slit? if
    4 cells + dup @ ['] type = if cell+ then exit
  then 2 cells + ;
: see-next ( p -- p' )
  dup see-does? if cell+ @ 2 cells + exit then
  dup see-postpone? if 3 cells + exit then
  dup see-str? if see-str-end exit then
  dup see-abort? if see-target exit then
  dup @ dup see-counted? if drop cell+ count + aligned exit then
  dup ['] lit = swap see-arg? or
  if 2 cells + else cell+ then ;

\ The final ;s is the first one that no branch jumps past.
: see-end ( body -- p )
  0 swap
  begin 2dup swap u< over @ ['] ;s <> or while
    dup see-branch? if
      dup see-target rot 2dup u< if nip else drop then swap
    then
    see-next
  repeat nip ;

\ Show the item at p, other than a jump
: see-string ( p -- )
  see-target dup see-slit? if
    dup cell+ @ over 3 cells + @ rot 4 cells + @ ['] type =
    if s\" .\"" else s\" s\"" then
  else cell+ @ count s\" c\"" then
  see-quoted ;
: see-item ( p -- )
  dup see-does? if drop s" does>" see-word exit then
  dup see-postpone? if
    s" postpone" see-word cell+ @ see-xt>nt
    dup if name>string else drop s" ???" then see-word exit
  then
  dup see-str? if see-string exit then
  dup see-abort? if
    2 cells + see-target cell+ @ count
    s\" abort\"" see-quoted exit
  then
  dup @ ['] lit = if cell+ @ see-num exit then
  dup @ dup see-counted? if
    dup ['] (.") = if drop s\" .\"" else
      ['] (S") = if s\" s\"" else s\" abort\"" then then
    rot cell+ count 2swap see-quoted exit
  then
  nip see-body-word ;

\ Linear listing: offset, then item. Jumps show their target.
variable see-start
: see-offset ( p -- n )  see-start @ - ;
: see-line ( p -- )
  dup see-jump? 0= if see-item exit then
  dup @ see-body-word
  s" >" see-type see-target see-offset see-num ;
: see-list ( body -- )
  dup see-start !  dup see-end swap
  begin 2dup u< 0= while
    see-nl dup see-offset see-num
    2dup = if s" ;" see-word else dup see-line then
    see-next
  repeat 2drop ;

\ see-flow.fs replaces this.
defer see-thread ( body -- )
' see-list is see-thread

\ Machine code. Nothing records where it ends, so SEE
\ stops at the first jump or return that no earlier
\ branch reaches past. The branch that skips an ELSE, or
\ leaves a WHILE loop, lands after the JMP, so forward
\ JMPs need no special care. A branch straight after its
\ opposite (BCS then BCC, as in (LOOP)) is always taken.
\ Not handled: code that only a forward JMP reaches.
variable see-far   \ highest branch target so far
variable see-prev  \ the previous opcode
: see-branch-op? ( byte -- f )  31 and 16 = ;
: see-reach ( addr -- )  \ note where a branch goes
  dup 1+ c@  dup 127 > if 256 - then  + 2 +
  see-far @ 2dup u< if nip else drop then  see-far ! ;
: see-stop? ( addr -- f )  \ never goes on to the next one?
  dup c@ see-branch-op? if
    dup see-reach  c@ see-prev @ xor 32 = exit then
  c@ dup 76 = over 108 = or      \ jmp, jmp ()
  over 96 = or over 64 = or      \ rts, rti
  swap 0= or ;                   \ brk
: see-code ( addr -- )
  dup see-far !  0 see-prev !
  begin   ( addr )
    cr dup 4 .hex ." : "
    dup see-stop?  over dis-insn   ( addr stop? len )
    rot dup c@ see-prev !  +       ( stop? next )
    swap over see-far @ u> and
  until drop  cr ." end-code " ;

variable see-nt
variable see-xt
: see-name ( -- )  see-nt @ name>string see-word ;
: see-immediate ( -- )
  see-nt @ cell+ c@ 64 and if s" immediate" see-word then ;
: see-definer ( c-addr u -- )  see-word see-name ;
: see-defer ( -- )
  s" defer" see-definer
  see-xt @ cell+ @ see-xt>nt ?dup if
    see-nl s" '" see-word name>string see-word
    s" is" see-definer
  then ;

: see ( "name" -- ) \ tools
  parse-name find-name dup 0= if -13 throw then
  dup see-nt ! (name>x) drop see-xt !
  0 see-level !  0 see-col !  cr
  see-xt @ >does-code ?dup if
    s" create" see-definer
    see-nl s" does>" see-word
    2 see-level !  2 cells + see-thread
  else
    see-xt @ @
    dup docol: = if
      drop s" :" see-definer
      2 see-level !  see-xt @ cell+ see-thread
    else dup docon: = if
      drop see-xt @ cell+ @ see-num s" constant" see-definer
    else dup dovar: = if
      drop s" variable" see-definer
    else dup douser: = if
      drop s" user" see-definer
    else dodefer: = if see-defer
    else s" code" see-definer  see-xt @ @ see-code
    then then then then then
  then
  see-immediate ;

base !
