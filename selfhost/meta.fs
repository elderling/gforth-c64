\ Metacompiler, MVP: compiles colon definitions into a buffer
\ that stands for a piece of the target image. See
\ SELF-HOSTING.md; test with selfhost/test.py.
\
\ So far: headers, calls, numbers, IF ELSE THEN. Anything else
\ aborts. No DO or BEGIN loops, strings or defining words.
\
\ Words:  tsyms   target words, as constants holding their address
\         timm    words that run while compiling (IF ; \ ...)
\         theads  the newest header in each hash chain, so far
require order

wordlist constant tsyms
wordlist constant timm
wordlist constant ttop      \ all that is visible between definitions
create theads 16 cells allot
512 constant tsize
create tbuf tsize allot
variable torg               \ target address of tbuf's first byte
variable tp                 \ target "here"

: set-origin ( taddr -- ) dup torg ! tp ! ;
: t>h ( taddr -- addr ) torg @ - tbuf + ;
: troom ( n -- ) tp @ torg @ - + tsize u> abort" tbuf full" ;
: tc, ( c -- ) 1 troom  tp @ t>h c!  1 tp +! ;
: t, ( x -- ) 2 troom  tp @ t>h !  2 tp +! ;

: tsym ( c-addr u -- taddr )
    tsyms search-wordlist 0= abort" not a target word" execute ;
: tcall ( c-addr u -- ) tsym t, ;

\ The same hash as (thread) in arch/6502/prim.fs.
: thread# ( c-addr u -- i )
    over c@ 2* >r              \ first character, doubled
    2dup + 1- c@               \ last character
    r> xor xor 15 and nip ;

\ A header: link to the previous word in the same chain, length
\ with the top bit set, name, a space if needed for alignment.
: theader ( c-addr u -- )
    2dup thread# cells theads + ( c-addr u head )
    dup @ >r  tp @ swap !  r> t,
    dup 128 or tc,
    0 ?do dup i + c@ tc, loop drop
    tp @ 1 and if bl tc, then ;

: next-name ( -- c-addr u )
    begin parse-name dup 0= while
        2drop refill 0= abort" source ends inside a definition"
    repeat ;

variable tdone

: tnumber ( c-addr u -- )
    s>number? 0= abort" unknown word" drop
    s" lit" tcall t, ;

: compile-one ( c-addr u -- )
    2dup timm search-wordlist if >r 2drop r> execute exit then
    2dup tsyms search-wordlist if execute t, 2drop exit then
    tnumber ;

: tcolon ( "name" -- )
    parse-name theader  s" :docol" tcall
    false tdone !
    begin next-name compile-one tdone @ until ;

get-current
\ While compiling. Offsets are relative to the offset cell.
timm set-current
: \ postpone \ ;
: ( postpone ( ;
: ; s" ;s" tcall true tdone ! ;
: if ( -- orig ) s" ?branch" tcall tp @ 0 t, ;
: then ( orig -- ) tp @ over - swap t>h ! ;
: else ( orig1 -- orig2 )
    s" branch" tcall tp @ 0 t,
    swap tp @ over - swap t>h ! ;
\ Between definitions.
ttop set-current
: \ postpone \ ;
: ( postpone ( ;
: : tcolon ;
set-current

: compile-file ( c-addr u -- )
    ttop 1 set-order  included  only ;
