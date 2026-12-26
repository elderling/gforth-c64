\ Target memory in C64 RAM: a buffer standing for one piece of
\ the image. For the simulator, which has no REU (test.py).
\ treu.fs is the other choice; load one of the two before meta.fs.
\ Both define the same words:
\   torg            target address where the piece starts
\   tc@ tc!         a target byte
\   tcell!  tcell@  a target cell
\   tin?            can this address be stored to?
\   tfits           stop unless the target may end here
\   asm-start       where to assemble code meant for taddr
\   asm-store       the code from start to end is complete

variable torg
4096 constant tsize
create tbuf tsize allot
: t>h ( taddr -- addr ) torg @ - tbuf + ;
: tin? ( taddr -- flag ) torg @ - tsize u< ;
: tfits ( taddr-end -- ) torg @ - tsize u> abort" tbuf full" ;
: tc@ ( taddr -- c ) t>h c@ ;
: tc! ( c taddr -- ) t>h c! ;
: tcell@ ( taddr -- x ) t>h @ ;
: tcell! ( x taddr -- ) t>h ! ;
\ Code is assembled straight into the buffer.
: asm-start ( taddr -- addr ) t>h ;
: asm-store ( taddr-start taddr-end -- ) nip tfits ;
