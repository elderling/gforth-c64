\ Metacompiler, CODE words. Loaded after meta.fs and asm.fs, and
\ only for sources that have machine code, so that others do not
\ pay for the assembler.
\
\ Code is assembled straight into the target buffer: between Code
\ and end-code "here" points into it, and asm-shift (asm.fs) is
\ the distance from there to the target address. So addresses
\ are right when they are written. Nothing may be added to this
\ system's dictionary meanwhile, except through label.

\ Words used between Code and end-code, searched before the
\ assembler's own (asm-list). ttop and its lists stay below.
wordlist constant tcode
variable tnext              \ target address of Next
variable tnext1             \ and of Next1, its final JMP
variable real-dp            \ this system's "here" meanwhile

: asm-here ( -- taddr ) here asm-shift @ + ;

\ Local labels, as in prim.fs: "1 $:" sets label 1 and "1 $" is
\ its address, also before it is set. 0-9, new in each Code word.
create label-at 10 cells allot      \ 0: not set yet
16 constant max-refs
create ref-at max-refs cells allot  \ instruction still to patch
create ref-to max-refs cells allot  \ its label, or -1 when done
variable #refs
: new-labels ( -- ) label-at 10 cells 0 fill  0 #refs ! ;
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
\ A name for this place, for use from other Code words too.
: label ( "name" -- )
    asm-here  here >r  real-dp @ dp !
    get-current >r tcode set-current  constant  r> set-current
    here real-dp !  r> dp ! ;
\ Branches to an address; asm.fs has only if, and the like.
: bpl, $10 branch, ;
: bmi, $30 branch, ;
: bvc, $50 branch, ;
: bvs, $70 branch, ;
: bcc, $90 branch, ;
: bcs, $b0 branch, ;
: bne, $d0 branch, ;
: beq, $f0 branch, ;
also assembler
\ asm.fs's next, jumps to THIS system's Next.
: next, ( -- ) tnext @ jmp, ;
previous
: next1 ( -- taddr ) tnext1 @ ;
: end-code ( -- )
    all-set  asm-here tp !  real-dp @ dp !  0 asm-shift !
    0 troom
    get-order nip nip 2 - set-order ;
\ prim.fs has these as EQU and as a macro; they are supplied
\ here until the metacompiler has EQU.
$02 constant ip
$08 constant n
0 constant bot-
: dout drop ;
: 1+ 1+ ;
: 2+ 2 + ;

ttop set-current
: code ( "name" -- )
    thead  tp @ 2 + t,  new-labels
    here real-dp !  tp @ t>h dp !  torg @ tbuf - asm-shift !
    get-order asm-list swap 1+ tcode swap 1+ set-order ;
set-current
