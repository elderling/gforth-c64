\ NAMETOOLS.FS  Forth 2012 words that work on names
\
\ Loaded from disk on the C64:  include nametools
\ Not cross-compiled, to save image space.
\
\ A "name token" (nt) is the address of a word's
\ header in the dictionary. A header holds a link
\ to the previous header, a byte with the name's
\ length and three flags, and the name. An
\ "execution token" (xt) is what EXECUTE takes.
\ The dictionary is a linked list of headers,
\ newest first; FORTH-WORDLIST holds its head.
\
\ Flags in the length byte: 128 = not an alias,
\ 64 = immediate, 32 = compile-only.

\ The xt that runs the word at the keyboard, or 0
\ for a compile-only word.
: name>interpret ( nt -- xt | 0 )
  (name>x) #32 and if drop 0 then ;

\ The kernel already does this under another name.
' name>comp alias name>compile ( nt -- x xt )

\ Run xt once for every word, newest first, until
\ it returns false or the words run out. xt is
\ ( i*x nt -- j*x flag ). The loop keeps xt and nt
\ on the return stack while xt runs, so that xt
\ can use the data stack for its own results.
: traverse-wordlist ( i*x xt wid -- j*x )
  @ begin dup while
    2>r  r@  2r@ drop execute
    2r> rot
  while
    @
  repeat then
  2drop ;

\ A new name for an old word. ALIAS alone is not
\ enough: it drops the immediate and compile-only
\ flags, so they are copied from the old header.
\ ALIAS also parses its own name, too early to
\ look up the old word, so its steps are written
\ out here. The old word is looked up before the
\ new header is made: "synonym x x" finds the old x.
: synonym ( "newname" "oldname" -- )
  parse-name (')             ( c-addr u nt )
  dup >r (name>x) drop       ( c-addr u xt )
  -rot header, reveal        ( xt )
  #128 lastflags creset  dup , lastcfa !
  r> cell+ c@ #96 and
  lastflags dup c@ rot or swap c! ;
