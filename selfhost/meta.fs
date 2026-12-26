\ Metacompiler: compiles kernel source into target memory, apart
\ from its own dictionary. Load tram.fs (a RAM buffer) or treu.fs
\ (the REU) first. See SELF-HOSTING.md; test with
\ selfhost/test.py and selfhost/vicetest.py.
\
\ So far: what kernel/prim.fs, vars.fs, basics.fs, environ.fs,
\ c64io.fs, int.fs, comp.fs and a few small files need, and
\ tfinish, which stands in for pass.fs, and tboot for >boot.
\ Anything else stops the build, except that an unknown word
\ BETWEEN definitions stops it too. No LEAVE, Value or C".
\
\ Word lists:
\   tsyms   target words, as constants holding their address
\   tconsts target constants, as constants holding their value
\   thost   target constants, variables and user variables,
\           for use between definitions (value or address)
\   timm    words that run while compiling (IF ; [ ...)
\   ttop    words that run between definitions and inside [ ]
\   tflags  the has? flags that are true
\   tcond   the words that matter while skipping [IF] ... [THEN]
\   timmed  the image's immediate words (their addresses), for
\           POSTPONE and [COMPILE]
\   tfwd    names used before they are defined (see tforward)
\   tfwd2   the same, where the cell wants address + 2 (IS)
\   tfwdi   the same, from [COMPILE]: the word may be immediate
\   theads is not a list: the newest header in each hash chain
require order

wordlist constant tsyms
wordlist constant tconsts
wordlist constant thost
wordlist constant timm
wordlist constant ttop
wordlist constant tflags
wordlist constant tcond
wordlist constant timmed
wordlist constant tfwd
wordlist constant tfwd2
wordlist constant tfwdi
variable tfwds              \ newest entry of those three lists
variable tpatched           \ had the newest name been used already?
variable tforwards          \ forward references compiled
create theads 16 cells allot
variable tp                 \ target "here"
variable thdr               \ newest header's count byte
variable tself              \ code field of the current colon
variable ubase              \ target address of the user area
variable uoff               \ bytes of user area given out
variable udp-at             \ target address of udp's value

: set-origin ( taddr -- ) dup torg ! tp ! ;
: troom ( n -- ) tp @ + tfits ;
: tc, ( c -- ) 1 troom  tp @ tc!  1 tp +! ;
: t, ( x -- ) 2 troom  tp @ tcell!  2 tp +! ;

\ Forward references: a cell that names a word not yet defined.
\ The cells waiting for one name form a chain in the target, each
\ holding the address of the previous one, 0 at the end (the usual
\ Forth scheme: no memory here for a second use). The name's entry
\ is a variable named after it:
\   +0 newest cell of the chain, 0 once filled in
\   +2 the previous entry, for tcheck
\   +4 the entry's own header, for its name
: tentry ( c-addr u wid -- entry )
    >r 2dup r@ search-wordlist
    if nip nip r> drop execute exit then
    get-current r> set-current >r
    header, reveal dovar: cfa,
    here  0 ,  tfwds @ ,  last @ ,  dup tfwds !
    r> set-current ;
: tforward ( c-addr u wid -- ) \ compile such a cell
    tentry  tp @ >r  dup @ t,  r> swap !  1 tforwards +! ;

\ The address of a word, immediate ones included (['] 2literal).
: tknown ( c-addr u -- false | taddr true )
    2dup tsyms search-wordlist if execute nip nip true exit then
    timmed search-wordlist if execute true else false then ;
\ For a value needed now, so it cannot be a forward reference.
: tsym ( c-addr u -- taddr ) tknown 0= abort" not a target word" ;
\ Compile a cell holding the word's address.
: tcall ( c-addr u -- )
    2dup tknown if t, 2drop else tfwd tforward then ;

\ Is name in the image below "here"? The symbol list comes from
\ a finished build, so it also holds words still to come.
: tdefined? ( c-addr u -- flag )
    tsyms search-wordlist if execute tp @ u< else false then ;

\ The same hash as (thread) in arch/6502/prim.fs.
: thread# ( c-addr u -- i )
    over c@ 2* >r              \ first character, doubled
    2dup + 1- c@               \ last character
    r> xor xor 15 and nip ;

\ A space if needed to make "here" even.
: talign ( -- ) tp @ 1 and if bl tc, then ;

\ The symbol table: tsyms and timmed. Every header's name is
\ looked up there. If listed (by the host's symbol list), its
\ address must be the one compiled; if not, it is recorded.
create tname 32 allot       \ newest header's name, counted
variable tlast              \ and its entry's value
: tlisted ( -- 0 | xt n )
    tname count tsyms search-wordlist
    ?dup 0= if tname count timmed search-wordlist then ;
: tadd ( x wid -- )         \ Constant, its name from tname
    get-current >r set-current
    tname count header, reveal docon: cfa, ,  r> set-current ;
\ The newest name is at taddr: fill in the cells waiting for it.
: tfill ( x chain -- )
    begin dup while  dup tcell@ >r  over swap tcell!  r> repeat 2drop ;
: tfixup ( x wid -- )
    tname count rot search-wordlist 0= if drop exit then
    execute  dup @ ?dup 0= if 2drop exit then
    1 tpatched !  0 rot !  tfill ;
\ Stop unless every forward reference was filled in.
: tcheck ( -- )
    0  tfwds @
    begin dup while
        dup @ if
            dup 2 cells + @ name>string cr type ."  : never defined"
            swap 1+ swap
        then  cell+ @
    repeat drop
    abort" forward references left" ;
: trecord ( taddr -- )
    dup tfwdi tfixup        \ first: does not count for tpatched
    0 tpatched !  dup tfwd tfixup  dup 2 + tfwd2 tfixup
    dup tlast !
    tlisted 0= if tsyms tadd exit then
    execute 2dup <> if
        hex ." host " u. ." here " u. tname count type
        true abort"  : address differs"
    then 2drop ;

\ A header: link to the previous word in the same chain, length
\ with the top bit set, name. It starts and ends aligned (ALLOT
\ can leave "here" odd).
: (theader) ( c-addr u -- )
    dup tname c!  2dup tname 1+ swap move
    talign
    2dup thread# cells theads + ( c-addr u head )
    dup @ >r  tp @ swap !  r> t,
    tp @ thdr !  dup 128 or tc,
    0 ?do dup i + c@ tc, loop drop
    talign ;
: theader ( c-addr u -- ) (theader)  tp @ trecord ;

: next-name ( -- c-addr u )
    begin parse-name dup 0= while
        2drop refill 0= abort" source ends too soon"
    repeat ;

\ cross.fs skips a colon definition it already has (a primitive)
\ by dropping lines up to the next blank one. So do we.
: blank? ( c-addr u -- flag )
    0 ?do dup i + c@ bl > if drop false unloop exit then loop
    drop true ;
: skip-def ( -- )
    begin refill while source blank? until then ;

variable tdone
variable tcount             \ definitions compiled

: tliteral ( x -- ) s" lit" tcall t, ;
\ A name that is neither a word nor a number is a word still to
\ come; tcheck catches one that never does. A number with a dot
\ is a double: two literals, high cell last.
: tnumber ( c-addr u -- )
    2dup 2>r  snumber? ?dup 0= if 2r> tfwd tforward exit then
    2r> 2drop
    0< if tliteral else swap tliteral tliteral then ;

\ cross.fs compiles a constant as its value, but only once it has
\ been defined; an earlier use is an ordinary (forward) call.
: constant? ( c-addr u -- false | value true )
    2dup tdefined? 0= if 2drop false exit then
    tconsts search-wordlist if execute true else false then ;

: compile-one ( c-addr u -- )
    2dup timm search-wordlist if >r 2drop r> execute exit then
    2dup 2>r constant? if 2r> 2drop tliteral exit then  2r>
    2dup timmed search-wordlist abort" immediate, not in timm"
    2dup tsyms search-wordlist if execute t, 2drop exit then
    tnumber ;

\ Compile until ; or [
: t] ( -- )
    false tdone !
    begin next-name compile-one tdone @ until ;

: tcolon ( "name" -- )
    parse-name 2dup tdefined? if 2drop skip-def exit then
    theader  tp @ tself !  s" :docol" tcall  1 tcount +!  t] ;

\ Defining words make the host word for a new name by parsing
\ the name again for the C64's own CONSTANT.
variable name-at            \ >in in front of the name
: hdef ( x wid -- )
    name-at @ >in !
    get-current >r set-current  constant  r> set-current ;
\ Target header; its code field address is now known by name.
: thead ( "name" -- )
    >in @ name-at !  parse-name theader ;
: tvariable ( "name" -- )
    thead  s" :dovar" tcall  tp @ thost hdef ;
: tconstant ( x c-addr u "name" -- ) \ c-addr u: the doer
    thead  tcall  dup t,  dup tconsts hdef  thost hdef ;
\ A user variable's code field is followed by its offset in the
\ user area. udp counts the bytes given out.
: tuser ( "name" -- )
    thead  s" :douser" tcall  uoff @ t,
    ubase @ uoff @ + thost hdef  2 uoff +!
    udp-at @ ?dup if uoff @ swap tcell! then ;
\ A store outside the RAM buffer (IS on an earlier deferred word)
\ is printed: selfhost/test.py checks it against the image.
: t! ( x taddr -- )
    dup tin? if tcell! exit then
    base @ >r hex  cr ." P " u. u.  r> base ! ;
\ As in cross.fs: POSTPONE of one of the image's immediate words
\ compiles a call to it; of any other word, its address and a
\ call to compile, . [COMPILE] takes immediate words only.
: timmed? ( c-addr u -- flag )
    timmed search-wordlist if execute t, true else false then ;
: tpostpone ( "name" -- )
    parse-name 2dup timmed? if 2drop exit then
    s" lit" tcall tcall  s" compile," tcall ;
\ A name not yet defined is taken to be immediate: int.fs has
\ [COMPILE] [ and comp.fs [COMPILE] EXIT, both defined later.
: tbcompile ( "name" -- )
    parse-name 2dup timmed? if 2drop exit then
    2dup tsyms search-wordlist abort" not immediate"
    tfwdi tforward ;
\ The code a defining word compiles for DOES>: give the newest
\ word the stub that follows, and return. The stub is JSR
\ :dodoes and a pad byte (arch/6502/prim.fs); the words that run
\ for the defined word come after it, with no :docol.
: tdoes> ( -- )
    tp @ 8 + tliteral  s" !does" tcall  s" ;s" tcall
    $20 tc,  s" :dodoes" tsym t,  0 tc, ;
: tflag ( mask -- ) thdr @ dup tc@ rot or swap tc! ;
: trestrict ( -- ) 32 tflag ;
: tis ( taddr "name" -- ) parse-name tsym 2 + t! ;
: tdefer ( "name" -- )
    thead  s" :dodefer" tcall  s" noop" tcall ;

\ In place of pass.fs, which is not compiled: it runs host code
\ (UNLOCK, split-threads) that fills in what is only known once
\ everything else is compiled. It stores
\   normal-dp  the end of the image: "here" for the new system
\   Last       the link field of the newest header
\   the chain heads of forth-wordlist: the newest header in each.
\              pass.fs splits one long list into these; theader
\              has kept them apart from the start.
\ pass.fs's fourth store, udp, is already kept up by tuser.
\ Call it after the last file and before anything else.
: tuser-cell ( c-addr u -- taddr ) \ where a user variable's value is
    thost search-wordlist 0= abort" no such user variable" execute ;
: tfinish ( -- )
    tcheck
    tp @  s" normal-dp" tuser-cell t!
    thdr @ 2 -  s" Last" tuser-cell t!
    16 0 do
        theads i cells + @  s" forth-wordlist" tsym  i 1+ 2* +  t!
    loop ;

\ As mach.fs's >boot: the two cells c64-cold reads, IP-R and
\ MAIN-R in prim.fs, get boot's body (the first thing to run)
\ and main-task's (the user area). They are labels, not words,
\ so their addresses are written out: just after the BASIC stub,
\ which does not change size. A body is 2 past the code field.
\ Call it after tfinish.
: tboot ( -- )
    s" boot" tsym 2 +  $80d t!
    s" main-task" tsym 2 +  $80f t! ;

\ A string is a call, then a count, the characters and a space
\ if needed for alignment.
: tstring ( c-addr u "ccc<quote>" -- )
    tcall  [char] " parse  dup tc,
    0 ?do dup i + c@ tc, loop drop  talign ;
\ A name with a quote in it cannot be written with S" .
: [name] parse-name postpone sliteral ; immediate
: tallot ( n -- )
    dup troom  dup 0 ?do 0 tp @ i + tc! loop  tp +! ;
\ A forward reference compiles a call, which would be wrong for
\ an immediate word.
: timmediate ( -- )
    tpatched @ abort" used before it was found to be immediate"
    64 tflag
    tname count timmed search-wordlist
    if drop else tlast @ timmed tadd then ;
\ An alias is a deferred word of its own (as in cross.fs), but
\ compiling its name calls the target directly.
: talias ( taddr "name" -- )
    parse-name (theader)  s" :dodefer" tcall  dup t,  trecord ;

\ Branch offsets are relative to the offset cell.
: tmark> ( -- orig ) tp @ 0 t, ;
: tresolve ( orig -- ) tp @ over - swap tcell! ;
: t<resolve ( dest -- ) tp @ - t, ;

\ The end of a loop. ?DO left an empty offset cell just before
\ the loop start (DO left the xt of (do), never 0): point it
\ here, at the unloop.
: tloop-end ( start -- )
    dup t<resolve
    2 - dup tcell@ 0= if tresolve else drop then
    s" unloop" tcall ;

\ Skip to the matching [else] or [then], nesting included.
: tskip ( -- )
    1 begin
        next-name tcond search-wordlist if execute then
        dup 0= until drop ;

: flag? ( "name" -- flag )
    parse-name tflags search-wordlist if execute else false then ;

get-current
tcond set-current
: [if] 1+ ;
: [ifdef] 1+ ;
: [ifundef] 1+ ;
: [else] dup 1 = if 1- then ;
: [then] 1- ;
: [endif] 1- ;

\ While compiling.
timm set-current
: until ( dest -- ) s" ?branch" tcall t<resolve ;
: \ postpone \ ;
: \g postpone \ ;
: [char] parse-name drop c@ tliteral ;
: recurse tself @ t, ;
: chars ;
: ['] s" lit" tcall  parse-name tcall ;
: s" [name] (S") tstring ;
: ." [name] (.") tstring ;
: abort" [name] (ABORT") tstring ;
: ( postpone ( ;
: ; s" ;s" tcall true tdone ! ;
: [ true tdone ! ;
: literal ( x -- ) tliteral ;
: exit s" ;s" tcall ;
: if ( -- orig ) s" ?branch" tcall tmark> ;
: then ( orig -- ) tresolve ;
: endif ( orig -- ) tresolve ;
: postpone tpostpone ;
: [compile] tbcompile ;
: does> tdoes> ;
\ A conditional may also open or close inside a definition.
: [else] tskip ;
: [then] ;
: [endif] ;
\ Compiled IS stores into the deferred word's body.
: is s" lit" tcall
    parse-name 2dup tknown if 2 + t, 2drop else tfwd2 tforward then
    s" !" tcall ;
: else ( orig1 -- orig2 ) s" branch" tcall tmark> swap tresolve ;
: begin ( -- dest ) tp @ ;
: again ( dest -- ) s" branch" tcall t<resolve ;
: while ( dest -- orig dest ) s" ?branch" tcall tmark> swap ;
: repeat ( orig dest -- ) s" branch" tcall t<resolve tresolve ;
\ A loop is one control item, its start, so that WHILE inside
\ it can swap past it (-text does).
: do ( -- do-sys ) s" (do)" tcall tp @ ;
: ?do ( -- do-sys ) s" (?do)" tcall 0 t, tp @ ;
: loop ( do-sys -- ) s" (loop)" tcall tloop-end ;
: +loop ( do-sys -- ) s" (+loop)" tcall tloop-end ;
\ cross.fs's own constants.
: mini -32768 tliteral ;
: maxi 32767 tliteral ;
: maxu -1 tliteral ;

\ Between definitions, and inside [ ].
ttop set-current
: \ postpone \ ;
: \g postpone \ ;
\ "\- name rest": rest is for when name is not defined yet.
: \- parse-name tdefined? if postpone \ then ;
: ( postpone ( ;
: : tcolon ;
: :noname ( -- taddr )
    talign  tp @ dup tself !  s" :docol" tcall  1 tcount +!  t] ;
\ A doer the image has as code by now. :dovalue and :dofield are
\ DOES> parts in comp.fs, not code, and cross.fs's doer? is false
\ for them even afterwards, so getdoers.fs skips them.
: doer? ( "name" -- flag )
    parse-name  2dup s" :dovalue" compare 0=
    >r  2dup s" :dofield" compare 0=  r> or
    if 2drop false else tdefined? then ;
: restrict trestrict ;
: compile-only trestrict ;
: ] t] ;
: [if] 0= if tskip then ;
: [ifundef] parse-name tdefined? if tskip then ;
: [ifdef] parse-name tdefined? 0= if tskip then ;
: [else] tskip ;
: [then] ;
: [endif] ;
: has? flag? ;
: e? flag? ;
: groupadd drop ;
: group parse-name 2drop ;
: require parse-name 2drop ;
: ' parse-name tsym ;
\ getdoers.fs reads a code field back out of the target.
: >code-address ( taddr -- x ) tcell@ ;
\ A header whose code field is the DOES> routine itself, so that
\ getdoers.fs can read that address from it.
: does>-dummy ( "name" -- ) thead  s" :dodoes" tcall ;
: constant s" :docon" tconstant ;
: aconstant s" :doacon" tconstant ;
: variable
    >in @ parse-name s" udp" compare 0= swap >in !
    tvariable  if tp @ udp-at ! then  0 t, ;
: avariable tvariable 0 t, ;
: create tvariable ;
: user tuser ;
: auser tuser ;
: alias talias ;
: defer tdefer ;
: is tis ;
: immediate timmediate ;
: , t, ;
: c, tc, ;
: ! t! ;
: a! t! ;
: allot tallot ;
\ Of the target: its cell alignment, and what stands in for
\ cross.fs's memory regions (mach.fs: kernel-start, -size).
2 constant /maxalign
: unlock ;
: lock ;
: ram-dictionary ;
\ Puts the next Create in ROM; there is none (has? rom).
: const ;
: borders $7ff $d000 ;
: region ( addr len "name" -- ) drop ubase !  parse-name 2drop ;
: user-region ;
: setup-region ;

\ The C64's own words that the sources run between
\ definitions. Each is listed by hand: any other word the
\ compiler does not define is an error.
: hex hex ;
: decimal decimal ;
: 0= 0= ;
: - - ;
: + + ;
: 1- 1- ;
: lshift lshift ;
: cells cells ;
: and and ;
: 2/ 2/ ;
: dup dup ;
: drop drop ;
: swap swap ;
: nip nip ;
: char char ;
: = = ;
: <> <> ;
: or or ;
\ From mach.fs, where only cross.fs sees it.
8 constant bits/char
: 2* 2* ;
: * * ;
: cell+ cell+ ;
\ compat/strcomp.fs asks whether to define its words.
: s" [char] " parse ;
: environment? environment? ;
: defined parse-name tdefined? ;

\ The flags cross.fs has on for this build (mach.fs and its
\ defaults). A flag not listed here is false.
tflags set-current
true constant f83headerstring
true constant standardthreading
true constant compiler
true constant ec
true constant tib0
\ Not flags: values from mach.fs that has? also reads.
$8e constant ds-top
$1b constant ds-bottom
$10 constant word-threads
#128 constant file-line
3 constant file-depth
set-current

: compile-file ( c-addr u -- )
    base @ >r
    tconsts thost ttop 3 set-order
    ['] included catch
    only  r> base !  throw ;
