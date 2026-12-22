\ STRUCTURE.FS  Forth 2012 structure words
\
\ Loaded from disk on the C64:  include structure
\ Not cross-compiled, to save image space.
\
\ A structure describes the layout of a record.
\ Each field name adds its offset to an address:
\
\   begin-structure point
\     field: p.x
\     field: p.y
\     cfield: p.color
\   end-structure
\   create pt  point allot   \ point is the size
\   5 pt p.x !
\
\ Upstream is struct0x.fs. It builds the size with
\ VALUE internals, and has float and wider fields
\ that need words this system does not have, so
\ this is a shorter version of the same words.

\ n1 is the offset of the new field, n2 its size.
\ n3 is the offset for the field after it. The new
\ word stores n1; when run, it adds n1 to addr.
: +field ( n1 n2 "name" -- n3 )
  create over , +
  does> ( addr1 body -- addr2 ) @ + ;

\ The size is not known until the end, so leave a
\ cell for it, and leave that cell's address on
\ the stack for END-STRUCTURE. The 0 is the offset
\ of the first field.
: begin-structure ( "name" -- addr 0 )
  create here 0 , 0
  does> ( body -- size ) @ ;

: end-structure ( addr size -- )
  swap ! ;

\ A field: starts at an even offset, because that
\ is what ALIGNED does here (as upstream). The
\ 6510 does not need it, so after a cfield: one
\ byte goes unused. Put cfields last to avoid it.
: field: ( n1 "name" -- n2 )
  aligned 1 cells +field ;

: cfield: ( n1 "name" -- n2 )
  1 chars +field ;
