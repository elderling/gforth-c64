\ SUBSTITUTE.FS  REPLACES SUBSTITUTE UNESCAPE
\
\ Copyright (C) 2026 Free Software Foundation, Inc.
\ This file is part of Gforth. GPL version 3 or
\ later: see string.fs.

\ Loaded from disk on the C64:  include substitute
\
\ Written for this port: substitute.fs in the root
\ needs $ strings and extra word lists, which the
\ embedded kernel does not have.
\
\ Each substitution is an ordinary word named %%
\ followed by the name, so no second word list is
\ needed and MARKER forgets substitutions like any
\ other word. Names beginning %% are therefore
\ taken. Like all names they ignore case.
\ Its body:  capacity, length (a byte each), text.
\
\ Limits: names 1 to 29 characters without spaces,
\ text up to 255 characters.

create %buf 40 allot
s" create %%" %buf swap move

\ Build "%%name" after the "create " in %buf.
: %name ( c-addr u -- c-addr2 u2 )
  dup >r %buf 9 + swap move
  %buf 7 + r> 2 + ;

: %name? ( c-addr u -- flag )
  dup 1 30 within 0= if 2drop false exit then
  over + swap ?do
    i c@ dup bl 1+ < swap [char] % = or
    if unloop false exit then
  loop true ;

\ Body of the substitution, or 0.
: %find ( c-addr u -- body | 0 )
  2dup %name? 0= if 2drop 0 exit then
  %name find-name dup if name>int >body then ;

: %text ( body -- c-addr u )
  dup 2 + swap 1+ c@ ;

\ A text longer than the old one gets a new word,
\ which hides the old. The old space stays used.
: replaces ( c-addr1 u1 c-addr2 u2 -- )
  2dup %name? 0= #-79 and throw
  2 pick 255 u> #-79 and throw
  2dup %find ( c1 u1 c2 u2 body|0 )
  dup if
    dup c@ 4 pick u< if drop 0 then
  then
  dup if
    nip nip
  else
    drop %name nip 7 + %buf swap evaluate
    here over c, 0 c,  over allot
  then ( c1 u1 body )
  2dup 1+ c!
  2 + swap move ;

Variable %dst  Variable %max  Variable %len
Variable %count  Variable %ior

: %put ( c -- )
  %len @ %max @ u< if
    %dst @ %len @ + c!  1 %len +!
  else
    drop #-78 %ior !
  then ;

: %puts ( c-addr u -- )
  over + swap ?do i c@ %put loop ;

\ Characters before the first %, or u if none.
: %scan ( c-addr u -- n )
  dup 0 ?do
    over i + c@ [char] % = if 2drop i unloop exit then
  loop nip ;

\ The string starts just after a %.
: %macro ( c-addr u -- c-addr2 u2 )
  2dup %scan ( c u n )
  2dup = if
    drop [char] % %put %puts 0 0 exit
  then
  dup 0= if
    [char] % %put
  else
    >r over r@ 2dup %find
    dup if
      %text %puts 2drop 1 %count +!
    else
      drop [char] % %put %puts [char] % %put
    then
    r>
  then
  1+ /string ;

\ n is the number of substitutions, or -78 if the
\ result does not fit or both strings start at the
\ same address.
: substitute ( c-addr1 u1 c-addr2 u2 -- c-addr2 u3 n )
  %max ! %dst !  0 %len !  0 %count !  0 %ior !
  over %dst @ = if #-78 %ior !  drop 0 then
  begin
    dup
  while
    2dup %scan >r
    over r@ %puts  r> /string
    dup if 1 /string %macro then
  repeat
  2drop %dst @ %len @
  %ior @ ?dup 0= if %count @ then ;

: %c, ( c-addr c -- c-addr+1 ) over c! 1+ ;

\ Double every %, so SUBSTITUTE gives back the
\ original. c-addr2 needs up to 2*u1 bytes.
: unescape ( c-addr1 u1 c-addr2 -- c-addr2 u2 )
  dup >r rot rot over + swap ?do
    i c@ dup [char] % = if dup >r %c, r> then %c,
  loop
  r> tuck - ;
