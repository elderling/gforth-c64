\ The files that make up the C64 system. This is the only list of
\ them: kernel-ec/main.fs (host build), selfhost/load.fs (build on
\ the C64), c64.sh (the .d64), selfhost/vicetest.py and
\ test/c64/loadtest.py all read it.
\
\ One entry a line:  word  name-on-disk  path-from-the-source-root
\ The line must hold nothing else: c64.sh and the Python scripts
\ split it on spaces. Names are at most 16 characters, lower case.
\
\ kernel-file   the build includes these, in this order (image order)
\ kernel-part   pulled in by include or require from another kernel
\               file; listed so that the source disk gets it
\ library-file  goes on the .d64, to be loaded by the user

kernel-file prim.fs      arch/6502/prim.fs
kernel-file basics.fs    kernel-ec/basics.fs
kernel-file io.fs        kernel-ec/io.fs
kernel-file nio.fs       kernel-ec/nio.fs
kernel-file errore.fs    kernel-ec/errore.fs
kernel-file version.fs   kernel/version.fs
kernel-file int.fs       kernel-ec/int.fs
kernel-file comp.fs      kernel-ec/comp.fs
kernel-file saccept.fs   kernel-ec/saccept.fs
kernel-file doers.fs     kernel-ec/doers.fs
kernel-file cbr.fs       kernel-ec/cbr.fs
kernel-file cloop.fs     kernel-ec/cloop.fs
kernel-file quotes.fs    kernel-ec/quotes.fs
kernel-file environ.fs   kernel-ec/environ.fs
kernel-file getdoers.fs  kernel-ec/getdoers.fs
kernel-file c64io.fs     kernel-ec/c64io.fs
kernel-file c64dos.fs    kernel-ec/c64dos.fs

kernel-part zero.fs          arch/6502/zero.fs
kernel-part kernel-prim.fs   kernel/prim.fs
kernel-part kernel-doers.fs  kernel/doers.fs
kernel-part softuart.fs      arch/6502/softuart.fs
kernel-part c64file.fs       arch/6502/c64file.fs
kernel-part vars.fs          kernel-ec/vars.fs
kernel-part strcomp.fs       compat/strcomp.fs

library-file tools        kernel-ec/tools.fs
library-file order        kernel-ec/order.fs
library-file toolsext     kernel-ec/toolsext.fs
library-file asm          kernel-ec/asm.fs
library-file opcodes      kernel-ec/opcodes.fs
library-file disasm       kernel-ec/disasm.fs
library-file string       kernel-ec/string.fs
library-file substitute   kernel-ec/substitute.fs
library-file double       kernel-ec/double.fs
library-file file         kernel-ec/file.fs
library-file facility     kernel-ec/facility.fs
library-file structure    kernel-ec/structure.fs
library-file nametools    kernel-ec/nametools.fs
library-file stacktools   kernel-ec/stacktools.fs
library-file see          kernel-ec/see.fs
library-file see-flow     kernel-ec/see-flow.fs
library-file reu          kernel-ec/reu.fs
library-file alloc        kernel-ec/alloc.fs
library-file reualloc     kernel-ec/reualloc.fs
library-file ramfs        kernel-ec/ramfs.fs
library-file ramdisk      kernel-ec/ramdisk.fs
