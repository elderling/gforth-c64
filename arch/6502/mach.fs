\ Parameter for target systems                         06oct92py

\ Authors: Anton Ertl, Bernd Paysan, Jens Wilke, Neal Crook
\ Copyright (C) 1995,1999,2001,2003,2007,2019 Free Software Foundation, Inc.

\ This file is part of Gforth.

\ Gforth is free software; you can redistribute it and/or
\ modify it under the terms of the GNU General Public License
\ as published by the Free Software Foundation, either version 3
\ of the License, or (at your option) any later version.

\ This program is distributed in the hope that it will be useful,
\ but WITHOUT ANY WARRANTY; without even the implied warranty of
\ MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
\ GNU General Public License for more details.

\ You should have received a copy of the GNU General Public License
\ along with this program. If not, see http://www.gnu.org/licenses/.

    2 Constant cell
    1 Constant cell<<
    4 Constant cell>bit
    8 Constant bits/char
    8 Constant float
    2 Constant /maxalign
false Constant bigendian
( true=big, false=little )

\ feature list

: prims-include  ." Include primitives" cr s" arch/6502/prim.fs" included ;
: asm-include    ." Include assembler" cr s" arch/6502/asm.fs" included ;
: >boot ." Prepare booting" cr s" ' boot >body IP-R ! ' main-task >body MAIN-R !" evaluate ;

>ENVIRON

true SetValue ec
false SetValue crlf
true SetValue tib0
false SetValue rom          \ false: .prg with BASIC stub
\ --- Limits on loading source files ---
\ Both are DefaultValue, so a custom
\ kernel can set them before this file.
\
\ file-line: longest line INCLUDED reads,
\ in characters. Forth 2012 11.3.5 says
\ at least 128, so that is the default.
\ A longer line is silently split in two.
\ The keyboard line is separate: /line in
\ kernel-ec/vars.fs (80, the standard's
\ minimum for the terminal buffer).
\ Costs file-line+2 bytes per level.
\ Write the #: the base is hex here.
#128 DefaultValue file-line
\
\ file-depth: how deeply INCLUDED nests.
\ Forth 2012 11.3.3 requires at least 8,
\ so 3 is a KNOWN DEVIATION, kept because
\ every file stays open while its
\ includes run and a 1541 (and, we
\ believe, other Commodore drives) holds
\ only 3 sequential files open. (SD2IEC
\ is unknown.) Past 3, the drive refuses
\ the OPEN. Raising this value alone
\ does nothing on such drives.
\ To reach 8 one could close the
\ outermost file when the drive's limit
\ is hit and, on return to it, reopen it
\ by name and skip the lines already
\ read. That needs a per-level name
\ (64 bytes) and state table, about
\ 1.6 KB in all. We judged it not worth
\ it: our test files nest 3 deep, and
\ the kernel can be loaded from a flat
\ list of files. 11.4.1.1 only asks that
\ the limit be documented, as here.
3 DefaultValue file-depth
\ The data stack, in zero page (map in
\ zero.fs). It grows DOWN from ds-top to
\ ds-bottom, the first address above the
\ variables. zero.fs checks ds-bottom.
$8E SetValue ds-top
$1B SetValue ds-bottom
\ kernel-start and kernel-size are .prg values
$07FF SetValue kernel-start \ PRG load address, 2 bytes below $0801
false SetValue header
false SetValue peephole
\ The dictionary is split into this many chains
\ ("threads") by a hash of the name, so a search
\ walks only one. A power of 2, at most 32: see
\ (thread) in prim.fs.
$10 SetValue word-threads
true SetValue does-jsr     \ DOES> uses a JSR stub
false SetValue new-input     \ disables object oriented input

\ The dictionary ends at $D000, where I/O
\ starts. c64-cold switches BASIC ROM out
\ (prim.fs), so $A000-$CFFF is RAM: 12 KB
\ more than stopping at $A000. unused
\ follows from this value by itself.
\ Something else that wants $C000-$CFFF
\ (some loaders and wedges do) would now
\ collide with a large dictionary.
$C801 Constant kernel-size   \ ends at $D000

16 KB		Constant stack-size
15 KB 512 +	Constant fstack-size
15 KB		Constant rstack-size
14 KB 512 +	Constant lstack-size
