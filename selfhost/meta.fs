\ Metacompiler: compiles kernel source into a buffer that stands
\ for a piece of the target image. See SELF-HOSTING.md; test with
\ selfhost/test.py.
\
\ So far: what kernel/prim.fs needs. Anything else stops the
\ build. No strings, DOES>, LEAVE or general defining words.
\
\ Word lists:
\   tsyms   target words, as constants holding their address
\   tconsts target constants, as constants holding their value
\   timm    words that run while compiling (IF ; [ ...)
\   ttop    words that run between definitions and inside [ ]
\   tflags  the has? flags that are true
\   tcond   the words that matter while skipping [IF] ... [THEN]
\   theads is not a list: the newest header in each hash chain
require order

wordlist constant tsyms
wordlist constant tconsts
wordlist constant timm
wordlist constant ttop
wordlist constant tflags
wordlist constant tcond
create theads 16 cells allot
2560 constant tsize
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

\ Is name in the image below "here"? The symbol list comes from
\ a finished build, so it also holds words still to come.
: tdefined? ( c-addr u -- flag )
    tsyms search-wordlist if execute tp @ u< else false then ;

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
        2drop refill 0= abort" source ends too soon"
    repeat ;

\ cross.fs skips a colon definition it already has (a primitive)
\ by dropping lines up to the next blank one. So do we.
: blank? ( c-addr u -- flag )
    0 ?do dup i + c@ bl > if drop false unloop exit then loop
    drop true ;
: skip-def ( -- )
    begin refill while source blank? until then ;

variable tdone
variable tcount             \ definitions compiled

: tliteral ( x -- ) s" lit" tcall t, ;
: tnumber ( c-addr u -- )
    s>number? 0= abort" unknown word" drop tliteral ;

\ cross.fs compiles a constant as its value, but only once it has
\ been defined; an earlier use is an ordinary (forward) call.
: constant? ( c-addr u -- false | value true )
    2dup tdefined? 0= if 2drop false exit then
    tconsts search-wordlist if execute true else false then ;

: compile-one ( c-addr u -- )
    2dup timm search-wordlist if >r 2drop r> execute exit then
    2dup 2>r constant? if 2r> 2drop tliteral exit then  2r>
    2dup tsyms search-wordlist if execute t, 2drop exit then
    tnumber ;

\ Compile until ; or [
: t] ( -- )
    false tdone !
    begin next-name compile-one tdone @ until ;

: tcolon ( "name" -- )
    parse-name 2dup tdefined? if 2drop skip-def exit then
    theader  s" :docol" tcall  1 tcount +!  t] ;

\ Branch offsets are relative to the offset cell.
: tmark> ( -- orig ) tp @ 0 t, ;
: tresolve ( orig -- ) tp @ over - swap t>h ! ;
: t<resolve ( dest -- ) tp @ - t, ;

\ The end of a loop. ?DO left an empty offset cell just before
\ the loop start (DO left the xt of (do), never 0): point it
\ here, at the unloop.
: tloop-end ( start -- )
    dup t<resolve
    2 - dup t>h @ 0= if tresolve else drop then
    s" unloop" tcall ;

\ Skip to the matching [else] or [then], nesting included.
: tskip ( -- )
    1 begin
        next-name tcond search-wordlist if execute then
        dup 0= until drop ;

: flag? ( "name" -- flag )
    parse-name tflags search-wordlist if execute else false then ;

get-current
tcond set-current
: [if] 1+ ;
: [ifdef] 1+ ;
: [ifundef] 1+ ;
: [else] dup 1 = if 1- then ;
: [then] 1- ;
: [endif] 1- ;

\ While compiling.
timm set-current
: \ postpone \ ;
: ( postpone ( ;
: ; s" ;s" tcall true tdone ! ;
: [ true tdone ! ;
: literal ( x -- ) tliteral ;
: exit s" ;s" tcall ;
: if ( -- orig ) s" ?branch" tcall tmark> ;
: then ( orig -- ) tresolve ;
: else ( orig1 -- orig2 ) s" branch" tcall tmark> swap tresolve ;
: begin ( -- dest ) tp @ ;
: while ( dest -- orig dest ) s" ?branch" tcall tmark> swap ;
: repeat ( orig dest -- ) s" branch" tcall t<resolve tresolve ;
\ A loop is one control item, its start, so that WHILE inside
\ it can swap past it (-text does).
: do ( -- do-sys ) s" (do)" tcall tp @ ;
: ?do ( -- do-sys ) s" (?do)" tcall 0 t, tp @ ;
: loop ( do-sys -- ) s" (loop)" tcall tloop-end ;
: +loop ( do-sys -- ) s" (+loop)" tcall tloop-end ;
\ cross.fs's own constants.
: mini -32768 tliteral ;
: maxi 32767 tliteral ;
: maxu -1 tliteral ;

\ Between definitions, and inside [ ].
ttop set-current
: \ postpone \ ;
: ( postpone ( ;
: : tcolon ;
: ] t] ;
: [if] 0= if tskip then ;
: [ifundef] parse-name tdefined? if tskip then ;
: [else] tskip ;
: [then] ;
: [endif] ;
: has? flag? ;
: e? flag? ;
: groupadd drop ;
: group parse-name 2drop ;
: variable parse-name theader  s" :dovar" tcall  0 t, ;
: create parse-name theader  s" :dovar" tcall ;
: c, tc, ;

\ The flags cross.fs has on for this build (mach.fs and its
\ defaults). A flag not listed here is false.
tflags set-current
true constant f83headerstring
true constant standardthreading
true constant compiler
set-current

: compile-file ( c-addr u -- )
    forth-wordlist ttop 2 set-order  included  only ;
