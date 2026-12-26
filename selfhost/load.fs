\ The C64 load file for the self-hosted build, in place of
\ kernel-ec/main.fs (SELF-HOSTING.md, stage 6). Load it after
\ meta.fs and metaasm.fs. It builds the files that
\ arch/6502/manifest.fs lists, from the start of the image, then
\ finishes it with tfinish and tboot (meta.fs) in place of pass.fs
\ and >boot.
\ Sources are unchanged. Every name on the disk is a plain file
\ name, so the files can be copied back to the host; disk-name
\ turns the name a source asks for into it.

\ A leading "./" goes. The others have a folder in them, or are
\ over 16 characters. kernel/ keeps a prefix: there is another
\ prim.fs and doers.fs.
: disk-name ( c-addr u -- c-addr2 u2 )
    dup 1 > if over 2 s" ./" compare 0= if 2 /string then then
    2dup s" ../compat/strcomp.fs" compare 0=
    if 2drop s" strcomp.fs" exit then
    2dup s" kernel/version.fs" compare 0=
    if 2drop s" version.fs" exit then
    2dup s" kernel/prim.fs" compare 0=
    if 2drop s" kernel-prim.fs" exit then
    2dup s" kernel/doers.fs" compare 0=
    if 2drop s" kernel-doers.fs" then ;

get-current ttop set-current
\ The sources' own includes. require skips a file already
\ loaded, which the sources rely on (zero.fs, softuart.fs).
: include parse-name disk-name included ;
: require parse-name disk-name required ;
\ cross.fs drops definitions it already has as primitives
\ between these two. tcolon does that all the time.
: undef-words ;
: all-words ;
\ kernel/prim.fs computes with cell inside [ ] before vars.fs
\ defines it; cross.fs knows the target's cell size already.
2 constant cell
set-current

\ The manifest's kernel-file names, counted strings, ended by an
\ empty one. Read now, not by build, so that no source file is
\ open for it then (only 3 can be). In a buffer: include puts the
\ manifest's own name in the dictionary, ahead of what it compiles.
create klist #256 allot
variable kend   klist kend !
: skip-name parse-name 2drop ;
: kernel-file
    parse-name dup kend @ + klist - #254 > abort" klist is full"
    dup kend @ c!  kend @ 1+ swap  dup 1+ kend +!  move  skip-name ;
: kernel-part skip-name skip-name ;
: library-file kernel-part ;
include manifest.fs
0 kend @ c!

variable knext
: kernel-files ( -- )
    klist knext !
    begin knext @ count dup while 2dup + knext ! included repeat
    2drop ;

\ Not compile-file, which puts the number base back after each
\ file: some files rely on the base an earlier one left.
: build ( -- )
    theads 16 cells 0 fill
    $7ff set-origin
    base @ >r
    tconsts thost ttop 3 set-order
    ['] kernel-files catch
    only  r> base !  throw
    talign                  \ the next header would do this
    tfinish                 \ after the last file: pass.fs's job
    tboot ;                 \ and mach.fs's >boot
