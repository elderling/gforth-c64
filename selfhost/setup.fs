\ Loads the compiler for a whole-kernel build: "include setup",
\ then "build" (readme.txt). The disk is made by vicetest.py.
\ build is not called here: only 3 source files can be open, and
\ the kernel sources already nest that deep.
include order
include treu            \ the target is in the REU
include meta            \ the compiler
include asm
include metaasm         \ Code words
include syms            \ generated: empty symbol lists
include load            \ defines build
