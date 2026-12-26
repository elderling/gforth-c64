\ The C64 load file for the self-hosted build, in place of
\ kernel-ec/main.fs (SELF-HOSTING.md, stage 6). Load it after
\ meta.fs and metaasm.fs. So far it builds arch/6502/prim.fs and
\ the files that one includes, from the start of the image.
\ Sources are unchanged, on disk under the names they are
\ included by; prim.fs itself is "prim.fs".

get-current ttop set-current
\ The sources' own includes. require skips a file already
\ loaded, which the sources rely on (zero.fs, softuart.fs).
: include include ;
: require require ;
\ cross.fs drops definitions it already has as primitives
\ between these two. tcolon does that all the time.
: undef-words ;
: all-words ;
set-current

: build ( -- )
    theads 16 cells 0 fill
    $7ff set-origin
    s" prim.fs" compile-file
    talign ;                \ the next header would do this
