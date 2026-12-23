\ REU.FS  RAM Expansion Unit transfers and size

\ Loaded from disk on the C64:  include reu
\ Not cross-compiled, so the system runs without it.

\ The REU's controller copies bytes between C64 and
\ REU memory by itself (DMA); the CPU waits.
\ $DF01 command      $DF02 C64 address
\ $DF04 REU address  $DF06 bank (REU address bits 16+)
\ $DF07 length       $DF09 interrupt mask
\ $DF0A address control (0 = both addresses count up)
\ Command $80 starts now; $10 says do not wait for a
\ write to $FF00; the low bits pick the direction.

\ An REU address is a double, so the bank is the high
\ cell and D+ and M+ carry into it. Nothing reserves
\ REU memory: a transfer may use any address.

\ Limits, none of them checked:
\ - A transfer passes from one 64 KB bank to the next,
\   but wraps at the end of a 512 KB segment (128 KB
\   on a 1700). A buffer aligned to its own size, up
\   to 64 KB, never crosses that.
\ - Past the end of the installed memory, writes are
\   lost or land elsewhere. See REU-BANKS.
\ - The C64 address sees what the CPU sees: $D000 is
\   I/O, and reading $E000 up gives the KERNAL ROM.

\ Every register is written each time, so nothing left
\ by an earlier transfer matters. A length of 0 would
\ make the hardware move 64 KB, so it copies nothing.
: reu-move ( c-addr ud-reu u command -- )
  >r  ?dup 0= if  r> drop 2drop drop  exit then
  $DF07 !  $DF06 c!  $DF04 !  $DF02 !
  0 $DF09 !  r> $DF01 c! ;

: reu-stash ( c-addr ud-reu u -- )  $90 reu-move ;
: reu-fetch ( c-addr ud-reu u -- )  $91 reu-move ;
: reu-swap  ( c-addr ud-reu u -- )  $92 reu-move ;

\ The rest finds the size. It tries the first byte of
\ a few banks and puts back what was there.
create reu-byte 1 allot
: reu-peek ( bank -- byte )
  reu-byte 0 rot 1 reu-fetch  reu-byte c@ ;
: reu-poke ( byte bank -- )
  swap reu-byte c!  reu-byte 0 rot 1 reu-stash ;

\ Write $55 to the bank, then $AA to bank 0, and read
\ the bank again. $55 means the bank is its own memory.
\ $AA means either that it is bank 0 again (the address
\ wrapped) or that there is no memory there: reading
\ that gives the last byte transferred.
: reu-bank? ( bank -- flag )
  dup reu-peek  over $55 swap reu-poke  $AA 0 reu-poke
  over reu-peek $55 = >r  swap reu-poke  r> ;

\ Without an REU nothing is copied, so the $AA left in
\ REU-BYTE is still there after the fetch.
: reu-here? ( -- flag )
  $55 0 reu-poke  $AA reu-byte c!
  0 reu-peek $55 = ;

\ REU sizes are powers of two, so only banks 1 2 4 ...
\ 128 need trying; the first one missing is the count.
: reu-banks ( -- n )  \ 64 KB banks, 0 = no REU
  0 reu-peek >r
  reu-here? 0= if  r> drop 0  exit then
  1 begin
    dup 256 < if  dup reu-bank?  else  0  then
  while  2*  repeat
  r> 0 reu-poke ;
