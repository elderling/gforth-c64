\ REUALLOC.FS  REU space allocator

\ include reualloc
\ Loads REU and ALLOC itself if they are not there.

require reu

\ The directory is at the start of the REU, one byte
\ in: REU-BANKS writes the first byte of a bank.
: dir-read ( c-addr off u -- )  >r 1+ 0 r> reu-fetch ;
: dir-write ( c-addr off u -- )  >r 1+ 0 r> reu-stash ;

require alloc

: unit>reu ( unit -- ud-reu )  #1024 um* ;

reu-banks #64 * alloc-open  \ 64 units to a bank
