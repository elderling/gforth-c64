\ Print the cross compiler's symbol list, one line per target word:
\     SYM <address, hex> <kind> <name>
\ Load after kernel-ec/main.fs (selfhost/host.py does). Only reads
\ cross.fs's list, so the image is not affected.
\
\ unlock: main.fs leaves names resolving in the target; we need the
\ cross compiler's own words. lock puts it back for save-cross.
unlock >cross

: .kind ( magic -- )
    CASE <res> OF ." word" ENDOF
         <imm> OF ." immediate" ENDOF
         <do:> OF ." doer" ENDOF
         ." other"
    ENDCASE ;

\ Left out: names still forward (words that exist only on the host,
\ such as [IF]), and entries with no address or no name.
: .sym ( ghost -- )
    dup >magic @ <fwd> = IF drop EXIT THEN
    dup >link @ 0= IF drop EXIT THEN
    dup >ghostname nip 0= IF drop EXIT THEN
    ." SYM " dup >link @ 0 .r space
    dup >magic @ .kind space
    >ghostname type cr ;

: .syms ( -- )
    base @ hex
    ghost-list BEGIN @ dup WHILE dup .sym REPEAT drop
    base ! ;

cr .syms
lock
