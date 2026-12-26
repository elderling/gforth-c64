\ Metacompiler, CODE words. Loaded after meta.fs and asm.fs, and
\ only for sources that have machine code, so that others do not
\ pay for the assembler.
\
\ Between Code and end-code "here" points where the target memory
\ (tram.fs, treu.fs) says to assemble, and asm-shift (asm.fs) is
\ the distance from there to the target address. So addresses
\ are right when they are written. Nothing may be added to this
\ system's dictionary meanwhile, except through label.
\ Code: and, between definitions, label start the same mode.

\ Words used between Code and end-code, searched before the
\ assembler's own (asm-list). ttop and its lists stay below.
wordlist constant tcode
variable real-dp            \ this system's "here" meanwhile
variable real-current       \ and current, in host definitions

: asm-here ( -- taddr ) here asm-shift @ + ;

\ Local labels, as in prim.fs: "1 $:" sets label 1 and "1 $" is
\ its address, also before it is set. 0-31 (prim.fs is in hex: 13 $ is 19).
\ New in each Code word.
create label-at 32 cells allot      \ 0: not set yet
16 constant max-refs
create ref-at max-refs cells allot  \ instruction still to patch
create ref-to max-refs cells allot  \ its label, or -1 when done
variable #refs
: new-labels ( -- ) label-at 32 cells 0 fill  0 #refs ! ;
\ at: an instruction with the placeholder. A branch has its
\ opcode in the form xxx10000; the rest take an address.
: patch ( taddr at -- )
    dup c@ $1f and $10 = if
        dup >r asm-shift @ + 2 + -  r> 1+ swap offset,
    else 1+ ! then ;
: all-set ( -- )
    #refs @ 0 ?do
        ref-to i cells + @ -1 <> abort" label not set"
    loop ;

: branch, ( taddr opcode -- )
    c,  asm-here 1+ -  here 0 c,  swap offset, ;

: host-off ( -- )
    tconsts thost ttop 3 set-order  real-current @ set-current ;

: host-on ( -- )
    get-current real-current !
    forth-wordlist asm-list tcode 3 set-order  tcode set-current ;

\ Start of machine code at tp.
: asm-on ( -- )
    new-labels
    here real-dp !  tp @ asm-start dp !  tp @ here - asm-shift !
    get-order asm-list swap 1+ tcode swap 1+ set-order ;

\ A name for this place, for use from other Code words too.
: name-here ( "name" -- )
    asm-here  here >r  real-dp @ dp !
    get-current >r tcode set-current  constant  r> set-current
    here real-dp !  r> dp ! ;
\ End of machine code: tp follows, the order goes back.
: asm-off ( -- )
    all-set  tp @ asm-here  dup tp !  real-dp @ dp !  0 asm-shift !
    asm-store
    get-order nip nip 2 - set-order ;

get-current tcode set-current
: $ ( n -- taddr )
    dup cells label-at + @ ?dup if nip exit then
    #refs @ max-refs = abort" too many label references"
    #refs @ cells  here over ref-at + !  ref-to + !  1 #refs +!
    asm-here ;          \ placeholder, not in zero page
: $: ( n -- )
    asm-here over cells label-at + !
    #refs @ 0 ?do
        ref-to i cells + @ over = if
            asm-here  ref-at i cells + @  patch
            -1 ref-to i cells + !
        then
    loop drop ;
\ Branches to an address; asm.fs has only if, and the like.
: bpl, $10 branch, ;
: bmi, $30 branch, ;
: bvc, $50 branch, ;
: bvs, $70 branch, ;
: bcc, $90 branch, ;
: bcs, $b0 branch, ;
: bne, $d0 branch, ;
: beq, $f0 branch, ;
: end-code asm-off ;
: end-label asm-off ;
: label ( "name" -- ) name-here ;
\ Data laid down among the instructions: LABEL IP-R 0 ,
: , ( x -- ) , ;
: c, ( c -- ) c, ;
\ prim.fs's back2 moves cross.fs's target "here", which in this
\ mode is the C64's own.
dp constant tdp
: 1+ 1+ ;
: 2+ 2 + ;
\ Host definitions (start-macros ... end-macros) are compiled by
\ the C64 itself, into tcode, where only machine code sees them.
: equ constant ;
: end-macros host-off ;
: lock host-off ;

ttop set-current
: start-macros ( -- ) host-on ;
\ prim.fs has "UNLOCK also assembler definitions ... LOCK" around
\ a host definition. UNLOCK does nothing (meta.fs).
: also ( "assembler" "definitions" -- )
    parse-name 2drop  parse-name 2drop  host-on ;
: code ( "name" -- ) thead  tp @ 2 + t,  asm-on ;
\ A doer: bare code, no header.
: code: ( "name" -- )
    >in @ name-at !  tp @ tsyms hdef  asm-on ;
: label ( "name" -- ) asm-on name-here ;
set-current
