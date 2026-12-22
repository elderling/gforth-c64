\ ENVIRONMENT? for the embedded kernel: the queries of Forth 2012
\ table 3.4, and nothing else. environ.fs in the root needs
\ vocabularies and SEARCH-WORDLIST, which this kernel does not have.
\ Anything else, word set names included, is "unknown" (false).

\ Case-insensitive, like word names. c-addr2 u2 is in upper case.
: env= ( c-addr u c-addr2 u2 -- c-addr u f )
    2 pick over <> IF  2drop false EXIT  THEN
    3 pick swap 0 ?DO ( c-addr u c-addr2 c-addr )
	over i + c@  over i + c@ toupper <>
	IF  2drop unloop false EXIT  THEN
    LOOP  2drop true ;

\ STACK-CELLS and RETURN-STACK-CELLS are the physical sizes, see the
\ zero page map in arch/6502/zero.fs. The system and the KERNAL use
\ part of the return stack.
: environment? ( c-addr u -- false | i*x true ) \ core environment-query
    s" /COUNTED-STRING"    env= IF  2drop #255 true EXIT  THEN
    s" /HOLD"              env= IF  2drop #34 true EXIT  THEN
    s" /PAD"               env= IF  2drop #84 true EXIT  THEN
    s" ADDRESS-UNIT-BITS"  env= IF  2drop #8 true EXIT  THEN
    s" FLOORED"            env= IF  2drop true true EXIT  THEN
    s" MAX-CHAR"           env= IF  2drop #255 true EXIT  THEN
    s" MAX-D"              env= IF  2drop #-1 #32767 true EXIT  THEN
    s" MAX-N"              env= IF  2drop #32767 true EXIT  THEN
    s" MAX-U"              env= IF  2drop #-1 true EXIT  THEN
    s" MAX-UD"             env= IF  2drop #-1 #-1 true EXIT  THEN
    s" RETURN-STACK-CELLS" env= IF  2drop #128 true EXIT  THEN
    s" STACK-CELLS"        env= IF  2drop #57 true EXIT  THEN
    2drop false ;
