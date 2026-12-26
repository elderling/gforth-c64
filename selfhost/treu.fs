\ Target memory in the REU: the whole image, at REU address
\ image-bank * 64K + target address. The same words as tram.fs
\ (listed there), and TSAVE to write the image to disk.
\ Needs an REU (VICE or hardware); vicetest.py.
require reu

variable torg               \ where this compile started
1 constant image-bank       \ 64 KB of its own, not reserved
: >reu ( taddr -- ud ) image-bank ;

\ One cell goes through here to or from the REU.
create tcell 2 allot
: tin? ( taddr -- flag ) drop true ;
: tfits ( taddr-end -- ) drop ;
: tc@ ( taddr -- c ) tcell swap >reu 1 reu-fetch  tcell c@ ;
: tc! ( c taddr -- ) swap tcell c!  tcell swap >reu 1 reu-stash ;
: tcell@ ( taddr -- x ) tcell swap >reu 2 reu-fetch  tcell @ ;
: tcell! ( x taddr -- ) swap tcell !  tcell swap >reu 2 reu-stash ;

\ The assembler can only write C64 memory, so code is assembled
\ here and copied out when it is complete. tbuf also carries the
\ image to disk. One Code word or label block must fit; the check
\ comes after the fact, so keep a wide margin.
512 constant tsize
create tbuf tsize allot
: asm-start ( taddr -- addr ) drop tbuf ;
: asm-store ( taddr-start taddr-end -- )
    over - dup tsize u> abort" code too long"
    >r >r tbuf r> >reu r> reu-stash ;

\ Write the target to disk, a buffer at a time. It is a PRG
\ file: the image begins with its own load address. The drive
\ will not replace a file, so it is scratched first. The name
\ ends ",p,w", which opens it for writing; r/o only stops
\ OPEN-FILE adding ",s,w".
variable tfile
create tname 24 allot
: prg-name ( c-addr u -- c-addr2 u2 )
    16 min >r  tname r@ move  s" ,p,w" tname r@ + swap move
    tname r> 4 + ;
: tchunk ( taddr n -- )
    >r >reu tbuf rot rot r@ reu-fetch
    tbuf r> tfile @ write-file throw ;
: tsave ( taddr u c-addr u2 -- )
    2dup scratch throw  prg-name r/o open-file throw tfile !
    begin dup while
        2dup tsize min dup >r tchunk  r> /string
    repeat 2drop
    tfile @ close-file throw ;
