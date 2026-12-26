\ The C64 load file for the self-hosted build, in place of
\ kernel-ec/main.fs (SELF-HOSTING.md, stage 6). Load it after
\ meta.fs and metaasm.fs. So far it builds arch/6502/prim.fs and
\ the files that one includes, then vars.fs, basics.fs,
\ strcomp.fs, io.fs, nio.fs, errore.fs, version.fs, int.fs, comp.fs, saccept.fs,
\ doers.fs, cbr.fs, cloop.fs, quotes.fs, environ.fs,
\ getdoers.fs, c64io.fs and c64dos.fs, from the start of the
\ image, then finishes it with tfinish and tboot (meta.fs) in
\ place of pass.fs and >boot.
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

\ The files in image order. require compares names, so a file is
\ listed under the name the other sources require it by.
: kernel-files ( -- )
    s" prim.fs" included
    s" basics.fs" included      \ it requires ./vars.fs first
    s" io.fs" included          \ it requires strcomp.fs first
    s" nio.fs" included
    s" errore.fs" included
    s" version.fs" included
    s" int.fs" included
    s" comp.fs" included
    s" saccept.fs" included
    s" doers.fs" included       \ adds nothing: compiler is on
    s" cbr.fs" included         \ main.fs gets these two through
    s" cloop.fs" included       \ cond.fs
    s" quotes.fs" included
    s" environ.fs" included
    s" getdoers.fs" included
    s" c64io.fs" included
    s" c64dos.fs" included ;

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
