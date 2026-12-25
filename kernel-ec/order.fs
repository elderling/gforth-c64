\ ORDER.FS  Forth 2012 Search-Order words
\
\ Loaded from disk on the C64:  include order
\ Not cross-compiled, to save image space.
\ GForth's search.fs needs full GForth.
\
\ A "word list" is a separate set of names, named
\ by a number, its "wid". The "search order" is
\ the lists FIND looks in, first one first. The
\ "current" list gets new definitions.
\
\ A wid is what FORTH-WORDLIST already is: one
\ chain head per thread (32 bytes). A list made
\ here has one more cell, a link to the list made
\ before it; WORDLISTS (int.fs) holds the newest.
\ CURRENT, CONTEXT and WORDLISTS are kernel
\ variables, and FIND-NAME is a deferred word that
\ this file points at its own search.

base @ decimal

\ Forth 2012 asks for room for at least 8.
8 constant order-max
variable #order
create order-list  order-max cells allot

\ Search one list. (f83find) must not be given an
\ empty chain: it reads the header before testing
\ for the end, and address 0 on a C64 is not zero,
\ so it follows garbage and hangs. FORTH-WORDLIST
\ has no empty chain; a new list is all of them.
\ The sim has zero there and cannot show this.
: search-in ( c-addr u wid -- nt | 0 )
  (thread) @ dup if  (f83find)
  else  nip nip  then ;

: order-find ( c-addr u -- nt | 0 )
  #order @ 0 ?do
    2dup order-list i cells + @ search-in
    ?dup if  nip nip unloop exit  then
  loop  2drop 0 ;

: wordlist ( -- wid ) \ search
  align here
  #threads 0 ?do  0 ,  loop
  here  wordlists @ ,  wordlists ! ;

: search-wordlist ( c-addr u wid -- 0 | xt 1 | xt -1 ) \ search
  search-in dup if  (name>intn)  then ;

: get-current ( -- wid ) \ search
  current @ ;
: set-current ( wid -- ) \ search
  current ! ;
: definitions ( -- ) \ search
  context @ current ! ;

\ The list on top of the stack is searched first.
: get-order ( -- widn .. wid1 n ) \ search
  #order @ dup
  begin dup while
    1- dup cells order-list + @ -rot
  repeat drop ;

\ -1 asks for the minimum order, which here is
\ FORTH-WORDLIST alone.
: set-order ( widn .. wid1 n -- ) \ search
  dup -1 = if  drop forth-wordlist 1  then
  dup order-max u> if  -49 throw  then
  dup #order !
  0 ?do  order-list i cells + !  loop
  #order @ if  order-list @
  else  forth-wordlist  then  context ! ;

\ The extension words.

\ The order, failing if it is empty.
: some-order ( -- widn .. wid1 n )
  get-order dup 0= if  -50 throw  then ;

: only ( -- ) \ search-ext
  -1 set-order ;
: also ( -- ) \ search-ext
  some-order over swap 1+ set-order ;
: previous ( -- ) \ search-ext
  some-order nip 1- set-order ;
\ Replace the first list with FORTH-WORDLIST.
: forth ( -- ) \ search-ext
  get-order dup if  nip  else  1+  then
  forth-wordlist swap set-order ;

\ Only FORTH-WORDLIST has a name; other lists
\ are shown as their wid.
: .wid ( wid -- )
  dup forth-wordlist = if  drop ." Forth "
  else  u.  then ;
: order ( -- ) \ search-ext
  get-order 0 ?do  .wid  loop
  4 spaces  get-current .wid ;

\ MARKER must also put back the search order and
\ forget words added to lists that survive. This
\ one makes a kernel marker, then a word of the
\ same name over it, which saves the order, puts
\ it back, runs the kernel one and tidies the
\ lists. (prune) is the kernel marker's own word.
: prune-lists ( -- )
  here wordlists (prune)
  wordlists @
  begin dup while
    here over #threads cells -
    #threads 0 ?do  2dup (prune) cell+  loop
    2drop @
  repeat drop ;

: marker ( "<spaces>name" -- ) \ core-ext
  >in @ >r  marker latestxt  r> >in !
  create  ,  #order @ ,
  order-max 0 ?do  order-list i cells + @ ,  loop
does> ( -- )
  dup cell+ @ #order !
  dup 2 cells + order-list order-max cells move
  @ execute  prune-lists ;

only
' order-find is find-name

base !
