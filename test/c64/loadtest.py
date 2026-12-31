#!/usr/bin/env python3
"""Check how the C64 build loads source, in headless VICE.

Run from the project root after ./c64.sh:
    python3 test/c64/loadtest.py [--sim] [-j N] [name ...]
Needs tmux, c1541 and a headless x64sc (set X64SC to override).
Each case gets a fresh boot. Test files are generated here
because several depend on exact bytes (TAB, CR, no final LF).
Cases run in parallel, one emulator each; -j sets how many.

--sim runs the same cases on llvm-mos's mos-sim instead (see
test/sim/), in seconds. It needs no VICE, tmux or c1541, but
does not test the C64 itself, so VICE remains the final check.
"""
import argparse
import itertools
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "sim"))
import sim  # noqa: E402

X64SC = os.environ.get(
    "X64SC", os.path.expanduser("~/opt/vice-headless/bin/x64sc"))


def pad(a, b, n):
    return a + " " * (n - len(a) - len(b)) + b + "\n"


NAME = "n" * 30

# Shared file, printed by cases that include it.
B = "22 .\n"
# Extra files that cases may include.
MORE = {
    "l2": "include l3\n2 .\n",
    "l3": "3 .\n",
    "m2": "include m3\n2 .\n",
    "m3": "include b\n3 .\n",
    "p": "( open\n1 .\n",
    "deep": "include m2\n",
    "bad": "1 drop\nnosuchword\n",
    "dat": "abcdefg",
    "rf": ": t refill . ;\nt\n8 .\n",
    "many": "include b\n" * 16 + "99 .\n",
    "q": "1 .\nquit\n2 .\n",
    "q2": "include q\n9 .\n",
    "inc": "skip\nsource-id 0> .\n4 .\n",
    "int-tester": open("test/int-tester.fs").read(),
}
D = ".\n"

# Bytes in banks 0 and 1 must survive REU-BANKS.
REUSIZE = ("include reu\n"
           "create a 1 allot : t swap a c! a 0 rot 1 reu-stash ;\n"
           ": u a 0 rot 1 reu-fetch a c@ . ;\n"
           "11 0 t 22 1 t reu-banks . 0 u 1 u depth .\n")
# include alloc on a pretend directory in C64 RAM.
# R claims a region by name and prints its unit.
ALLOC = ("create fake 1024 allot fake 1024 255 fill\n"
         ": dir-read >r fake + swap r> move ;\n"
         ": dir-write >r fake + r> move ;\n"
         "include alloc\n"
         ': a s" aa" region . ; : b s" bbbbbbbb" region . ;\n')
# include ramfs on a pretend store in C64 RAM, 512 bytes
# of data. W makes a file, R prints it line by line.
RAMFS = ("include file\n"
         "create fake 1536 allot fake 1536 255 fill\n"
         ": rd-fetch >r fake + swap r> move ;\n"
         ": rd-stash >r fake + r> move ;\n"
         "include ramfs 1536 rd-open\n"
         "variable f create buf 82 allot\n"
         ": mk w/o create-file throw f ! ;\n"
         ": wl f @ write-line throw ;\n"
         ": cl f @ close-file throw ;\n"
         ": pr r/o open-file throw f ! begin buf 80 f @ read-line "
         "throw while buf swap type space repeat drop cl ;\n")
# MK writes a file of N lines, N counts a file's lines.
MKN = ("variable f create buf 82 allot\n"
       ": mk w/o create-file throw f ! 0 do\n"
       '  s" 123456789" f @ write-line throw loop\n'
       "  f @ close-file throw ;\n"
       ": n r/o open-file throw f ! 0\n"
       "  begin buf 80 f @ read-line throw while drop 1+ repeat\n"
       "  drop f @ close-file throw . ;\n")
# Cases run on a disk with only this many blocks free.
FREE = {"rdfull": 4}
# Cases run with an REU of this many KB (the rest have none).
REU = {"reuxfer": 512, "reuregions": 512, "rdisk": 512, "rdkeep": 512,
       "rdsave": 512, "rdfull": 512,
       **{f"reu{kb}": kb for kb in (128, 256, 512, 2048, 16384)}}


def coretest_slice(heading):
    """int-tester.fs plus one coretest.fs section and the constants it uses.

    Built from the real files so nothing is copied by hand. TESTING is
    redefined quietly, as ttester does when VERBOSE is off.
    """
    lines = open("test/coretest.fs").read().split("\n")
    const = [ln for ln in lines if re.search(
        r"CONSTANT (0S|1S|MAX-UINT|MAX-INT|MIN-INT|MID-UINT\+?1?"
        r"|<FALSE>|<TRUE>)\s*$", ln)]
    start = next(i for i, ln in enumerate(lines)
                 if ln.startswith("TESTING " + heading))
    end = next(i for i in range(start + 1, len(lines))
               if lines[i].startswith("TESTING "))
    return ("include int-tester\n: testing source >in ! drop ;\n"
            + "\n".join(const) + "\n"
            + "\n".join(lines[start:end]) + "\n.errors\n")

# name: (source, expected output, keyboard commands or None)
# A source of None means the case only uses keyboard commands.
CASES = {
    "divide": (coretest_slice("DIVIDE"), "errors: 0", None),
    "len128": (pad("111", "222 + .", 128), "333", None),
    "nest": ("include b\n88 .\n", "22 88", None),
    "missing": ("include nothere\n77 .\n", "#-38", None),
    "reinc": (None, "22", ["include b"] * 16),
    "recover": ("nosuchword\n", "22",
                ["include recover", "include b"]),
    "quiteval": (None, "5", ['s" quit" evaluate', "5 ."]),
    "quitnest": (None, "1", ["include q2"]),
    # Each QUIT must close its file and level.
    "quitmany": (None, "22", ["include q"] * 8 + ["include b"]),
    # At the keyboard QUIT keeps the data stack.
    "quitstack": (None, "3", ["1 2 3 quit", "depth ."]),
    "ctrld": (None, "3", ["\x04", "1 2 + ."]),
    "byereset": (None, "?basic v2", ["bye"]),
    "paren": ("( one\ntwo )\n5 .\n", "5", None),
    "bslash": ("\\ 9 .\n7 .\n", "7", None),
    "tab": ("1\t2 + .\n", "3", None),
    "crlf": ("1 2 + .\r\n4 .\r\n", "3 4", None),
    "cronly": ("1 2 + .\r4 .\r", "3 4", None),
    "noeol": ("5 .", "5", None),
    "empty": ("\n\n6 .\n", "6", None),
    "multidef": (": t\n 1\n 2 + . ;\nt\n", "3", None),
    "eval": (': t s" 4 ." evaluate ;\nt 5 .\n', "4 5", None),
    "dotparen": (".( hi) 3 .\n", "hi3", None),
    "cquote": (': t c" abc" count type ;\nt\n', "abc", None),
    "cquote100": (': t c" ' + "a" * 100 + '" c@ ;\nt .\n', "100", None),
    "bcompile": (': t 1 [compile] if 5 . [compile] then ;\nt\n',
                 "5", None),
    "word": (": t bl word count swap c@ . . ;\nt hello\nt\n",
             "104 5 32 0", None),
    "wordq": (': t [char] " word count swap c@ ;\nt bye" . .\n',
              "98 3", None),
    "cquotelong": ("create b 300 allot b 300 97 fill\n"
                   "58 b c! 32 b 1+ c! 120 b 2 + c!\n"
                   "32 b 3 + c! 99 b 4 + c!\n"
                   "34 b 5 + c! 32 b 6 + c! 34 b 299 + c!\n"
                   ": t b 300 evaluate ;\n"
                   "' t catch [ .\n", "-18", None),
    "erase": (": t pad 8 88 fill pad 2 + 3 erase\n"
              " 8 0 do pad i + c@ . loop ;\nt\n",
              "88 88 0 0 0 88 88 88", None),
    "erase0": ("pad 1 88 fill pad 0 erase pad c@ .\n", "88", None),
    "does": (": k create , does> @ . ;\n7 k q 9 k r\nq r q\n",
             "7 9 7", None),
    "doesbody": (": k create 7 , does> ;\nk q\nq @ . ' q >body @ .\n",
                 "7 7", None),
    "doesstate": (": c create 0 , does> 1 over +! @ . ;\n"
                  "c a c b a a b\n", "1 2 1", None),
    "doesnow": ("create z 3 , does> @ . ;\nz\n", "3", None),
    "value": ("5 value v v . 6 to v v .\n8 constant e e .\n",
              "5 6 8", None),
    # up is the zero page user pointer; no other word may hide it
    "userptr": ("up @ main-task = . main-task up! up @ main-task = .\n",
                "-1 -1", None),
    # -32768 is its own negation
    "zerocmp": ("-32768 0> . -32768 0<= . -32768 0>= . 1 0> . 0 0>= .\n",
                "0 -1 0 -1 -1", None),
    "marker": (": a 1 . ;\nhere marker m\n: b 2 . ;\nm here = . a\n",
               "-1 1", None),
    "markerword": ("marker m\n: b ;\nm\nb\n", "?line 4: b", None),
    "markerself": ("marker m\nm\nm\n", "?line 3: m", None),
    "wordlists": ("include order\n"
                  "wordlist constant w\n"
                  "w set-current : dup 5 ; immediate\n"
                  "forth-wordlist set-current\n"
                  's" dup" w search-wordlist . drop\n'
                  "1 dup . .\n"
                  "forth-wordlist w 2 set-order dup .\n"
                  "get-order . w = . forth-wordlist = .\n"
                  "definitions get-current w = .\n"
                  "-1 set-order definitions 9 dup . .\n"
                  ": o 9 0 do forth-wordlist loop 9 set-order ;\n"
                  "' o catch .\n",
                  "1 1 1 5 2 -1 -1 -1 9 9 -49", None),
    "orderext": ("include order\n"
                 "wordlist constant w\n"
                 "also get-order . = .\n"
                 "previous get-order . drop\n"
                 "forth-wordlist w 2 set-order forth get-order . = .\n"
                 "order\n"
                 ": p 0 set-order ['] previous catch\n"
                 "  only ;\np .\n",
                 "2 -1 1 2 -1 forth forth forth -50", None),
    "ordermark": ("marker a include order a 1 .\n"
                  "include order\n"
                  "wordlist constant w\n"
                  "marker m\n"
                  "w set-current : x ; forth-wordlist set-current\n"
                  "wordlist forth-wordlist 2 set-order definitions\n"
                  "m get-order . forth-wordlist = .\n"
                  "get-current forth-wordlist = .\n"
                  's" x" w search-wordlist .\n',
                  "1 1 -1 -1 0", None),
    "orderwords": ("include order\ninclude tools\n"
                   "wordlist constant w\n"
                   "w set-current : zz ; forth-wordlist set-current\n"
                   "also get-order nip w swap set-order words previous\n",
                   "zz", None),
    "ordersee": ("include order\ninclude see\n"
                 "wordlist constant w\n"
                 "w set-current : zz ; forth-wordlist set-current\n"
                 "forth-wordlist w 2 set-order\n"
                 ": t zz ; see t\n",
                 "?: t 0 zz", None),
    "actionof": ("defer d ' dup is d\n"
                 "action-of d ' dup = .\n"
                 ": t action-of d ;\n' drop is d\n"
                 "t ' drop = .\n", "-1 -1", None),
    "envq": (': n s" max-n" environment? . u. ;\n'
             ': d s" MAX-D" environment? . u. u. ;\n'
             ': f s" floored" environment? . . ;\n'
             ': x s" MAX-NN" environment? . ;\n'
             ': s s" STACK-CELLS" environment? . . ;\n'
             ': h s" /HOLD" environment? . . ;\n'
             ': p s" /PAD" environment? . . ;\n'
             "n d f x s h p\n",
             "-1 32767 -1 32767 65535 -1 -1 0 -1 57 -1 66 -1 84", None),
    "sourceid": (': t s" source-id ." evaluate ;\n'
                 "source-id 0> . t source-id 0> .\n", "-1 -1 -1", None),
    "sourcekb": (None, "0", ["source-id ."]),
    "esc": (': t s\\" a\\tb\\x41\\"\\z\\q\\\\\\m"\n'
            " 0 do dup i + c@ . loop drop ;\nt\n",
            "97 9 98 65 34 0 34 92 13 10", None),
    "esctwo": ('s\\" ab" s\\" cd\\x21" type type\n', "cd!ab", None),
    "refill": (": t refill . ;\nt 1 .\n2 .\n3 .\n", "-1 2 3", None),
    "refilleof": (": t refill . ;\nt\n", "0", None),
    "refilleval": (': t s" refill ." evaluate ;\nt 5 .\n',
                   "0 5", None),
    "refillnest": ("include rf\n7 .\n", "-1 8 7", None),
    "refillline": (": t refill drop ;\nt\n\nnosuch\n",
                   "?line 4: nosuch", None),
    "refillkb": (None, "-1 5", [": t refill . ;", "t", "5 ."]),
    "squote": ('s" abc" type\n', "abc", None),
    "squote2": ('s" abc" s" xyz" type type\n', "xyzabc", None),
    "squote80": ('s" ' + "a" * 80 + '" nip .\n', "80", None),
    "name31": (f": {NAME}a 1 . ;\n: {NAME}b 2 . ;\n{NAME}a\n",
               "1", None),
    "hold34": (": t 0 0 <# 34 0 do 88 hold loop\n"
               " #> nip . ;\nt\n", "34", None),
    "pad84": (": t pad 84 88 fill\n pad 83 + c@ . ;\nt\n",
              "88", None),
    "dstack32": ("".join(f"{i}\n" for i in range(1, 33))
                 + "depth .\n: s 31 0 do + loop ; s .\n",
                 "32 528", None),
    "rstack24": (": t\n" + "".join(f" {i} >r\n" for i in range(1, 25))
                 + " 0\n" + " r> +\n" * 24 + " . ;\nt\n",
                 "300", None),
    "depth0": (None, "0", ["depth ."]),
    "depthfile": ("depth .\n", "0", None),
    "nofile": (None, "#-38", ["include nothere"]),
    "openfail": (None, "-1", [
        's" nothere" r/o open-file 0<> . drop']),
    "depthafter": (None, "22 0", ["include b depth ."]),
    "passarg": (None, "5", ["5 include d"]),
    "nest3": ("include l2\n1 .\n", "3 2 1", None),
    "nest4": ("include m2\n1 .\n",
              "?nested too deeply", None),
    "nestlast": ("include l3", "3", None),
    "nestmany": ("include many\n88 .\n",
                 "22 " * 16 + "99 88", None),
    "nesterr": ("include bad\n",
                "?line 2: nosuchword line 1: include bad", None),
    "afterdeep": (None, "22 3 2",
                  ["include deep", "include m2"]),
    "parenin": ("include p\n7 .\n", "7", None),
    "parenclose": ("( a\n b ) 5 .\n( c ) 6 .\n", "5 6", None),
    "pareneval": (': t s" ( x" evaluate ;\nt\n8 .\n', "8", None),
    "parencolon": (": t ( a\n -- ) 4 . ;\nt\n", "4", None),
    "dots": ("include tools\n.s\n1 2 3 .s\n", "<0> <3> 1 2 3",
             None),
    "quest": ("include tools\ncreate x 42 ,\nx ?\n", "42", None),
    "dump": ("include tools\ncreate x 65 c, 66 c, 1 c,\n"
             "x 3 dump\n", "?41 42 01 ab.", None),
    "dump10": ("include tools\ncreate x 10 allot\n"
               "x 10 97 fill x 10 dump\n", "?61 61 aa", None),
    "toolsbase": ("hex\ninclude tools\n1f .s decimal .\n",
                  "<1> 1f 31", None),
    # A negative ALLOT releases; too big a one still throws.
    "allotneg": ("here 10 allot -10 allot here swap - .\n"
                 ": t 32000 allot ; ' t catch .\n", "0 -8", None),
    # asm-shift moves the addresses that ELSE, and AGAIN, store.
    "asmshift": ("include asm\n256 asm-shift !\nvariable a\n"
                 "code x here a ! begin, again, end-code\n"
                 "a @ 1+ @ a @ - .\n"
                 "code y here a ! eq if, else, then, end-code\n"
                 "a @ 3 + @ a @ - .\n", "256 261", None),
    # CODE words: a store that leaves the stack alone,
    # then one that changes the top of the stack.
    "codewords": ("include asm\n"
                  "variable v\n"
                  "code set $a9 c, #42 c, $8d c, v , next, end-code\n"
                  "code 1up $f6 c, 0 c, $d0 c, 2 c, $f6 c, 1 c,\n"
                  "next, end-code\n"
                  "7 set v c@ . . $12ff 1up hex . decimal\n",
                  "42 7 1300", None),
    # Mnemonics: add 5 to a zero page cell on the
    # stack, copy a byte absolute to absolute; then a
    # mode the instruction lacks must be rejected.
    "asmops": ("include asm\n"
               "variable v  variable w2\n"
               "code 5+ clc, 0 ,x lda, 5 #. adc, 0 ,x sta,\n"
               "1 ,x lda, 0 #. adc, 1 ,x sta, next, end-code\n"
               "code v>w v lda, w2 sta, next, end-code\n"
               "$12fe 5+ hex . decimal 7 v ! v>w w2 @ .\n"
               "code bad 5 #. sta,\n",
               "1303 7 line 7: code bad 5 #. sta, "
               "include asmops<<< "
               "bad addressing mode", None),
    # The mnemonics have their own list: CC is a
    # number outside, CODE and END-CODE put the order
    # back, ASSEMBLER gives them by hand.
    "asmlist": ("include asm\n"
                "hex cc . decimal\n"
                "code a next, end-code\n"
                ": c2 create , ;code next, end-code\n"
                "get-order . forth-wordlist = .\n"
                "also assembler cc . previous cc\n",
                "?cc 1 -1 176 line 6: also assembler cc . previous cc",
                None),
    # A marker made before "include order" forgets
    # words added later to a list that stays.
    "asmmark": ("include see\nmarker m\ninclude asm\nm\n"
                "create j 3500 allot j 3500 255 fill\n"
                "create p $02 c, $60 c, p see-code\n",
                "?*: $02 c, *: rts, end-code", None),
    # DISASM loaded into another searched list.
    "disother": ("include order\n"
                 "also wordlist constant w\n"
                 "get-order nip w swap set-order definitions\n"
                 "include disasm\n"
                 "create p $18 c, p dis-insn drop\n", "?clc,", None),
    # Each structure once: a count-up loop, if/else on
    # zero, a while loop, and again left by a branch.
    "asmflow": ("include asm\n"
                "code 1up 0 ,x inc, eq if, 1 ,x inc, then,\n"
                "next, end-code\n"
                "code z? 0 ,x lda, eq if, 1 #. lda, else,\n"
                "0 #. lda, then, 0 ,x sta, next, end-code\n"
                "code n5 0 #. ldy, begin, iny, 5 #. cpy,\n"
                "eq until, 0 ,x sty, next, end-code\n"
                "code w5 0 #. ldy, begin, 5 #. cpy, ne while,\n"
                "iny, repeat, 0 ,x sty, next, end-code\n"
                "code a5 0 #. ldy, begin, iny, 5 #. cpy,\n"
                "eq if, 0 ,x sty, next, then, again, end-code\n"
                "$12ff 1up hex . decimal 0 z? . 7 z? .\n"
                "9 n5 . 9 w5 . 9 a5 .\n", "1300 1 0 5 5 5", None),
    # ;CODE: two children of one defining word read
    # their own data, one of them from inside a colon
    # definition; then an ordinary word still works.
    "asmsemi": ("include asm\n"
                ": con create , ;code 2 #. ldy, w )y lda,\n"
                "dex, dex, 0 ,x sta, iny, w )y lda,\n"
                "1 ,x sta, next, end-code\n"
                "$1234 con a  7 con b\n"
                ": t a b ;\n"
                "t . hex . decimal depth .\n", "7 1234 0", None),
    # One of each operand form, a byte that is no
    # instruction, and a primitive (DUP). DIS-INSN is
    # used alone to leave out addresses, which vary.
    "disinsn": ("include disasm\n"
                "create p  $18 c, $0a c, $a9 c, 5 c,\n"
                "$a1 c, 2 c, $91 c, 2 c, $b6 c, 2 c,\n"
                "$fe c, $34 c, $12 c, $6c c, $34 c, $12 c,\n"
                "$20 c, $d2 c, $ff c, 2 c,\n"
                ": d 0 do dup dis-insn + loop drop ;\n"
                "p 10 d ' dup @ 7 d\n",
                "?clc, a. asl, $05 #. lda, $02 x) lda, $02 )y sta, "
                "$02 ,y ldx, $1234 ,x inc, $1234 ). jmp, "
                "$ffd2 jsr, $02 c, $00 ,x ldy, $01 ,x lda, dex, "
                "dex, $00 ,x sty, $01 ,x sta, next,", None),
    "bracketif": ("include toolsext\n0 [if]\n1 .\n[then]\n2 .\n",
                  "2", None),
    "bracketelse": ("include toolsext\n"
                    "1 [IF] 1 . [ELSE] 2 . [THEN]\n"
                    "0 [if]\n[if] 3 . [else] 4 . [then]\n"
                    "[Else]\n5 .\n[then] 6 .\n", "1 5 6", None),
    "defined": ("include toolsext\n"
                "[defined] dup . [defined] nosuch .\n"
                ": t [undefined] nosuch [if] 7 [else] 8 [then] . ;\n"
                "t\n", "-1 0 7", None),
    # depth is 0 only if the skipped "1" was not run.
    "bracketkb": (None, "0", ["include toolsext", "0 [if]", "1",
                              "[then] depth ."]),
    # The second REQUIRE must add nothing, and a
    # MARKER must forget the names loaded after it.
    "require": ("marker m\nrequire string\nhere require string\n"
                "here = .\n"
                's" string" included? . m\n'
                's" string" included? .\n', "-1 -1 0", None),
    "2rfetch": (": t 1 2 2>r 2r@ . . 2r> . . ;\nt\n",
                "2 1 2 1", None),
    # "!" marks where the trimmed string ends.
    "trailing": ('include string\n'
                 ': t s" ab  " -trailing type ." !" ;\nt\n'
                 's"    " -trailing nip .\n'
                 's" " -trailing nip .\n', "ab!0 0", None),
    "blank": ("include string\ncreate x 65 c, 66 c, 67 c,\n"
              "x 2 blank x c@ . x 1+ c@ . x 2 + c@ .\n",
              "32 32 67", None),
    # CMOVE> moves a block up over itself by 3. T prints the
    # number of wrong bytes in the whole buffer, so it also
    # catches writes outside the destination. The counts sit
    # on and around page boundaries.
    "cmoveup": ("decimal create b 700 allot\n"
                ": f 7 * 255 and ;\n"
                ": ini 700 0 do i f b i + c! loop ;\n"
                ": t ini b b 3 + 2 pick cmove> 0 700 0 do\n"
                "  over i 3 - swap u< if i 3 - else i then\n"
                "  f b i + c@ <> - loop nip . ;\n"
                "0 t 1 t 255 t 256 t 257 t 512 t 600 t depth .\n",
                "0 0 0 0 0 0 0 0", None),
    # found in the middle and at the end, not found, longer
    # than the text, and an empty string to look for.
    "search": ('include string\n'
               ': a s" hello" s" ll" search . type ;\na\n'
               ': b s" hello" s" o" search . type ;\nb\n'
               ': c s" hello" s" lx" search . type ;\nc\n'
               ': d s" ab" s" abc" search . type ;\nd\n'
               ': e s" ab" s" " search . type ;\ne depth .\n',
               "-1 llo-1 o0 hello0 ab-1 ab0", None),
    # The String-Ext tests of Forth 2012. Each prints the
    # count and whether the result matched (0 = same).
    "subst": ('include substitute\ncreate o 30 allot\n'
              ': hi s" hi" ; : wld s" wld" ;\n'
              ': s1 s" Start: %hi%,%wld%! :End" ;\n'
              ': t >r >r o 30 substitute rot rot\n'
              '  r> r> compare swap . . ;\n'
              's" hello" hi replaces\ns" world" wld replaces\n'
              's1 s" Start: hello,world! :End" t\n'
              's" world" hi replaces\ns" hello" wld replaces\n'
              's1 s" Start: world,hello! :End" t\n'
              's" aaa%bbb%ccc" s" aaa%bbb%ccc" t\n'
              's" aaa%%bbb" s" aaa%bbb" t\n',
              "2 0 2 0 0 0 0 0", None),
    # longer text, shorter text, case, text copied, lone %,
    # exact fit, too small, same address, bad name, MARKER.
    "replaces": ('include substitute\ncreate o 30 allot\n'
                 ': a s" %x%" o 30 substitute . type space ;\n'
                 's" ab" s" x" replaces a\n'
                 's" cdef" s" x" replaces a\n'
                 's" g" s" X" replaces a\n'
                 'create m char q c, m 1 s" x" replaces 0 m c! a\n'
                 's" 5%" o 30 substitute . type\n'
                 's" abc" o 3 substitute . type\n'
                 's" abcd" o 3 substitute . 2drop\n'
                 'o 3 o 30 substitute . nip .\n'
                 ': b s" y" s" a%b" replaces ;\n'
                 "' b catch .\n"
                 'marker z s" k" s" w" replaces z\n'
                 's" %w%" o 30 substitute . type\n',
                 "1 ab 1 cdef 1 g 1 q 0 5%0 abc-78 -78 0 -79 0 %w%",
                 None),
    "unescape": ('include substitute\ncreate o 30 allot\n'
                 'create p 30 allot\n'
                 ': t s" a%b%%" o unescape 2dup type space\n'
                 '  p 30 substitute . type ;\nt\n'
                 's" " o unescape . drop\n',
                 "a%%b%%%% 0 a%b%%0", None),
    # A double is typed low cell first: "1 0" is 1, "-1 -1" is -1,
    # "-1 0" is 65535 and "0 -32768" is the most negative.
    "dzero": ("include double\n0 0 d0= . 1 0 d0= . 0 1 d0= .\n"
              "0 -1 d0< . -1 0 d0< . 0 0 d0< .\n",
              "-1 0 0 -1 0 0", None),
    "dequal": ("include double\n5 7 5 7 d= . 5 7 6 7 d= .\n"
               "5 7 5 8 d= . -1 -1 -1 -1 d= .\n",
               "-1 0 0 -1", None),
    # High cells equal (low cells unsigned), then signed high cells.
    "dless": ("include double\n1 0 -1 0 d< . -1 0 1 0 d< .\n"
              "3 3 3 3 d< . -1 -1 0 0 d< . 0 0 -1 -1 d< .\n"
              "0 -32768 -1 32767 d< . -1 32767 0 -32768 d< .\n",
              "-1 0 0 -1 0 -1 0", None),
    "dminmax": ("include double\n-1 -1 1 0 dmin d. 1 0 -1 -1 dmin d.\n"
                "-1 -1 1 0 dmax d. 1 0 -1 -1 dmax d.\n"
                "-1 0 1 0 dmax d. 42 0 d>s . depth .\n",
                "-1 -1 1 1 65535 42 0", None),
    # 100000 is "-31072 1". The last two need more than 32 bits
    # on the way: 2000000000*1000/4000 and *-1000.
    "mstarslash": ("include double\n"
                   "7 0 1 2 m*/ d. -7 -1 1 2 m*/ d. 7 0 -1 2 m*/ d.\n"
                   "-7 -1 -1 2 m*/ d. -8 -1 1 2 m*/ d.\n"
                   "-31072 1 3 7 m*/ d.\n"
                   "-27648 30517 1000 4000 m*/ d.\n"
                   "-27648 30517 -1000 4000 m*/ d.\n",
                   "3 -4 -4 3 -4 42857 500000000 -500000000", None),
    # SEE of machine code loads the disassembler itself,
    # and must not stop at a JMP that a branch passes:
    # ELSE and WHILE, then a ;CODE child. Addresses
    # vary, so check() blanks them.
    "seecode": ("include see\ninclude asm\n"
                "code e eq if, iny, else, dey, then, next, end-code\n"
                "code w begin, eq while, iny, repeat, next, end-code\n"
                ": con create , ;code next, end-code 5 con f\n"
                "see e see w see f\n",
                "?code e *: $* bne, *: iny, *: $* jmp, *: dey, "
                "*: next, end-code "
                "code w *: $* bne, *: iny, *: $* jmp, *: next, end-code "
                "code f *: next, end-code", None),
    # (LOOP) ends in two opposite branches, no JMP.
    # Its listing is taller than the screen, so the
    # same pair is made by hand.
    "seeloop": ("include see\n"
                "create p  $b0 c, $fe c, $90 c, $fc c,\n"
                "p see-code\n",
                "?*: $* bcs, *: $* bcc, end-code", None),
    # Linear listing: offsets and jump targets.
    "seelist": ("include see\n: t if 1 then ;\nsee t\n",
                ": t 0 ?branch >8 4 1 8 ;", None),
    "seeitems": ('include see\n: t ." hi" s" yo" type c" c"\n'
                 ' abort" no" [char] a postpone dup postpone if ;\n'
                 "see t\n",
                 '?." yo" 32 c" c" 42 abort" no" 60 97 64 postpone dup '
                 "70 postpone if 72 ;", None),
    "seekinds": ("include see\n-5 constant c  variable v\n"
                 "defer f ' dup is f\n"
                 "see c see v see f\n",
                 "-5 constant c variable v defer f ' dup is f",
                 None),
    "seeif": ('include see-flow\n'
              ': t if ." a" else 2 then ;\nsee t\n',
              ': t if ." a" else 2 then ;', None),
    "seebegin": ("include see\ninclude see-flow\n"
                 ": t begin dup while 1- repeat\n"
                 "  begin dup until begin again ;\nsee t\n",
                 ": t begin dup while 1- repeat begin dup until "
                 "begin again ;", None),
    "seedo": ("include see\ninclude see-flow\n"
              ": t ?do if leave then i ?leave loop\n"
              "  do 2 +loop for next ;\nsee t\n",
              ": t ?do if leave then i ?leave loop do 2 +loop "
              "for next ;", None),
    "seenest": ("include see\ninclude see-flow\n"
                ": t if if 1 then then if exit then\n"
                "  if begin again then 4 ;\nsee t\n",
                ": t if if 1 then then if exit then "
                "if begin again then 4 ;", None),
    "seedoes": ("include see\ninclude see-flow\n"
                ": k create , does> @ . ;\n7 k q\nsee k see q\n",
                ": k create , does> @ . ; create q does> @ . ;", None),
    # Starts where READ-LINE stopped, and closes the file.
    "incfile": ('create buf 130 allot\n'
                's" inc" r/o open-file throw constant f\n'
                'buf 128 f read-line . . .\n'
                '152 c@ f include-file 152 c@ - . source-id 0> .\n',
                "0 -1 4 -1 4 1 -1", None),
    # Two channels on one file. Each prints ior flag u:
    # g must not inherit f's end, and f's end must still
    # be known after g reaches its own.
    "readend": ("create buf 16 allot\n"
                ": r buf 8 rot read-line . . . ;\n"
                's" dat" r/o open-file drop constant f\n'
                's" dat" r/o open-file drop constant g\n'
                "f r f r g r\ng r f r g r\n",
                "0 -1 7 0 0 0 0 -1 7 0 0 0 0 0 0 0 0 0", None),
    # A line longer than the buffer comes in pieces;
    # then end of file. Each prints ior flag u.
    "readfull": ("create buf 16 allot\n"
                 ": r buf 3 rot read-line . . . ;\n"
                 's" dat" r/o open-file drop constant f\n'
                 "f r f r f r f r\n",
                 "0 -1 3 0 -1 3 0 -1 1 0 0 0", None),
    # f and g are two channels on one file: g must not
    # inherit f's end, and f's lost end still reads as 0.
    "fread": ("include file\ncreate buf 16 allot\n"
              ": r buf swap rot read-file >r dup . buf swap type\n"
              '  ." /" r> . ;\n'
              's" dat" r/o bin open-file . constant f\n'
              's" dat" r/o open-file . constant g\n'
              "f 16 r g 4 r g 16 r g 4 r f 4 r\n"
              "f close-file . g close-file .\n"
              's" dat" file-status . . s" no" file-status . drop\n',
              "0 0 7 abcdefg/0 4 abcd/0 3 efg/0 0 /0 0 /0 0 0 0 0 -38",
              None),
    # A file opens as the type named only if it is that
    # type. Written files must be SEQ, BSAVE's PRG.
    "ftype": ('create d 65 c, 66 c, 67 c, 68 c,\n'
              'create e 5 allot e 5 0 fill\n'
              's" x" w/o create-file . close-file .\n'
              's" x,s" r/o open-file . close-file .\n'
              's" x,p" r/o open-file 0= . drop\n'
              'd d 4 + s" y" bsave .\n'
              's" y,p" r/o open-file . close-file .\n'
              'e s" y" bload . e - .\n'
              'e c@ . e 3 + c@ . e 4 + c@ .\n',
              "0 0 0 0 0 0 0 0 0 4 65 68 0", None),
    # Writes to the disk, so VICE only.
    "fdel": ("include file\n"
             ': mk w/o create-file throw dup s" x" rot write-file .\n'
             "  close-file . ;\n"
             's" one" mk\n'
             's" one" s" two" rename-file .\n'
             's" one" file-status . drop s" two" file-status . drop\n'
             's" two" s" dat" rename-file .\n'
             's" two" delete-file . s" two" delete-file .\n'
             's" d*" delete-file . s" dat" file-status . drop\n',
             "0 0 0 -38 0 -37 0 -38 -37 0", None),
    # The second create must replace "abc", not fail.
    "fcreate": ("include file\ncreate buf 16 allot\n"
                ': mk s" one" w/o create-file . dup >r write-file .\n'
                "  r> close-file . ;\n"
                's" abc" mk s" de" mk\n'
                's" one" r/o open-file . constant f\n'
                "buf 16 f read-file . buf swap type f close-file .\n"
                's" o*" w/o create-file . drop\n'
                's" one" file-status . drop\n',
                "0 0 0 0 0 0 0 0 de0 -37 0", None),
    "duless": ("include double\n1 0 1 0 du< . 0 0 1 0 du< .\n"
               "1 0 0 1 du< . 0 1 1 0 du< .\n"
               "-1 -1 0 0 du< . 0 0 -1 -1 du< .\n",
               "0 -1 -1 0 0 -1", None),
    # TO on a 2value, then on a value and a defer, both
    # typed and compiled.
    "2value": ("include double\n1 2 2value x 5 value v defer f\n"
               "x . . 3 4 to x x . .\n"
               ": t 7 8 to x 9 to v ['] dup to f ;\n"
               "t x . . v . 6 to v v .\n"
               "' drop to f action-of f ' drop = .\n",
               "2 1 4 3 8 7 9 6 -1", None),
    # Cases for include facility. 1909 is screen row 22,
    # column 5; screen code 24 is a small x. The " first
    # turns the KERNAL's quote mode on.
    "atxy": ('include facility\n34 emit 5 22 at-xy\n'
             'char x emit space 1909 c@ .\n', "?x 24", None),
    # Puts a PETSCII A in the KERNAL's keyboard buffer.
    "keyq": ("include facility\nkey? . 65 631 c! 1 198 c! "
             "key? . key . key? .\n", "0 -1 97 0", None),
    # 1000 ms against the 60 Hz jiffy clock at 162.
    "ms": ("include facility\n: t 162 c@ 1000 ms 162 c@ swap -\n"
           " 255 and dup . 59 63 within . ;\n0 ms t\n", "?-1", None),
    # Cases for include structure. The cfield: between
    # two field:s leaves a one-byte gap. Then fields of
    # two records are stored and read back, a field is
    # used in a definition, and a structure is nested.
    "struct": ("include structure\n"
               "begin-structure p\n field: p.x\n cfield: p.c\n"
               " field: p.y\n 3 +field p.s\nend-structure\n"
               "p . 0 p.x . 0 p.c . 0 p.y . 0 p.s .\n"
               "create a p allot create b p allot\n"
               "11 a p.x ! 12 a p.c c! 13 a p.y ! 14 b p.x !\n"
               "a p.x @ . a p.c c@ . a p.y @ . b p.x @ .\n"
               ": t p.y @ ; a t .\n"
               "begin-structure q\n cfield: q.c\n p +field q.p\n"
               "end-structure\n q . 0 q.p p.y .\n",
               "9 0 2 4 6 11 12 13 14 13 10 5", None),
    # Cases for include nametools. A plain, a compile-
    # only (i), an immediate (.( ) and an alias (drop)
    # word, each through a synonym.
    "synonym": ("include nametools\n"
                "synonym d2 dup 5 d2 . .\n"
                "synonym j2 i : t 3 0 do j2 . loop ; t\n"
                "synonym .p .( : q .p hi) ; synonym dr drop 1 2 dr .\n"
                "synonym dup dup 4 dup . .\n"
                "' d2 ' dup = .\n",
                "5 5 0 1 2 hi1 4 4 -1", None),
    # NAME>INTERPRET and NAME>COMPILE on a plain, a
    # compile-only and an immediate word, then
    # TRAVERSE-WORDLIST: stop at once, and run on
    # until a word is found.
    "names": ("include nametools\n"
              ": nt (') ;\n"
              "nt dup name>interpret ' dup = .\n"
              "nt if name>interpret .\n"
              ": x 9 . ; immediate\n"
              ": y [ nt x name>compile execute ] ;\n"
              ": z [ nt dup name>compile execute ] ; 3 z . .\n"
              ": one drop 1+ 0 ;\n"
              "0 ' one forth-wordlist traverse-wordlist .\n"
              "variable n\n"
              ": find-nt 1 n +! dup name>string s\" dup\" compare\n"
              "  0= if drop 0 else drop -1 then ;\n"
              ": u ['] find-nt forth-wordlist traverse-wordlist ;\n"
              "u n @ 50 > .\n"
              ": all drop 1+ -1 ; 0 ' all forth-wordlist "
              "traverse-wordlist 200 > .\n",
              "-1 0 9 3 3 1 -1 -1", None),
    # Cases for include stacktools. The second line
    # moves 0 items. ?again and both loops build
    # control structures with CS-PICK and CS-ROLL.
    "nr": ("include stacktools\n"
           ": t 1 2 3 3 n>r 9 . nr> . . . . ; t\n"
           ": u 7 0 n>r nr> . . ; u\n"
           ": ?go 0 cs-pick postpone until ; immediate\n"
           ": v 3 begin dup . 1- dup 0= ?go dup 0= until drop ; v\n"
           ": el postpone ahead 1 cs-roll postpone then ;"
           " immediate\n"
           ": w if 1 el 2 then . ; 0 w -1 w\n",
           "9 3 3 2 1 0 7 3 2 1 2 1", None),
    # BASIC ROM is switched out (c64-cold, prim.fs):
    # $A000-$CFFF is dictionary. n is compiled above
    # $A000, so the KERNAL reads its file name there.
    "highram": ("$1 c@ 7 and .\n"
                "$a000 here - allot\n"
                ': n s" b" included ;\n'
                "' n $a000 u< . n\n"
                "$ce00 here - allot\n"
                ": top 7 6 * . ; top\n"
                "165 $cfff c! $cfff c@ .\n"
                "unused here + $cf00 u> .\n"
                "unused here + $d000 u< .\n"
                ": o unused 1+ allot ; ' o catch .\n",
                "6 0 22 42 165 -1 -1 -8", None),
    # THROW leaves only the code: the depth is what it was
    # at CATCH without the xt, also through EVALUATE.
    "throw": (": t 1 throw ; 77 88 ' t catch . . . depth .\n"
              ": u 5 6 7 2 throw ; 11 ' u catch . . depth .\n"
              ': v s" 3 throw" evaluate ;\n'
              "22 ' v catch . . depth .\n"
              ": w ['] t catch . 4 throw ; 33 ' w catch . . depth .\n",
              "1 88 77 0 2 11 0 3 22 0 1 4 33 0", None),
    # ABORT is silent, also from an included file.
    "aborts": ("7 . : t abort ; 1 t\n", "7", None),
    # -2 THROW with no ABORT" text on this line shows
    # none, even after a caught ABORT".
    "abortq": (None, "<<<", [': v 1 abort" bad" ;', "' v catch . .",
                             "-2 throw"]),
    # Cases for include reu. "a 1000 0 4" is 4 bytes at
    # a, to or from REU address 1000.
    "reuxfer": ("include reu\n"
                "create a 4 allot create b 4 allot\n"
                "a 4 65 fill a 1000 0 4 reu-stash\n"
                "b 1000 0 4 reu-fetch b c@ . b 3 + c@ .\n"
                "a 4 67 fill a 1000 0 4 reu-swap a c@ .\n"
                "b 1000 0 4 reu-fetch b c@ .\n"
                "a 2 68 fill a 2 + 2 69 fill a $fffe 0 4 reu-stash\n"
                "b 0 1 2 reu-fetch b c@ . b 1+ c@ .\n"
                "b 4 70 fill b 1000 0 0 reu-fetch b c@ .\n"
                "a 4 0 fill a 1000 0 0 reu-stash\n"
                "b 1000 0 4 reu-fetch b c@ .\n",
                "65 65 65 67 69 69 70 67", None),
    "reunone": ("include reu\nreu-banks . depth .\n", "0 0", None),
    "reu128": (REUSIZE, "2 11 22 0", None),
    "reu256": (REUSIZE, "4 11 22 0", None),
    "reu512": (REUSIZE, "8 11 22 0", None),
    "reu2048": (REUSIZE, "32 11 22 0", None),
    "reu16384": (REUSIZE, "256 11 22 0", None),
    "rfwrite": (RAMFS + 's" r:a" mk s" one" wl s" two" wl cl\n'
                's" r:a" pr depth .\n', "one two 0", None),
    # A marker made before "include ramfs" removes it:
    # the File words must go back to the disk ones.
    "rfforget": ("marker m\n" + RAMFS + 'm\n'
                 "create junk 8000 allot junk 8000 0 fill\n"
                 's" nofile" r/o open-file nip .\nmarker n n 7 .\n',
                 "-38 7", None),
    # A marker made after it leaves it working.
    "rfkeep": (RAMFS + 'marker m\n: x ;\nm\n'
               's" r:a" mk s" kept" wl cl s" r:a" pr\n',
               "kept", None),
    # Deleting slides the later files down, also the one
    # open for reading and the one being written.
    "rfdelete": (RAMFS + 's" r:a" mk s" aaaa" wl cl\n'
                 's" r:b" mk s" bb" wl cl\n'
                 's" r:c" mk s" cc" wl cl\n'
                 'variable g s" r:c" r/o open-file throw g !\n'
                 's" r:d" mk s" d1" wl s" r:a" delete-file .\n'
                 's" d2" wl cl buf 80 g @ read-line throw drop\n'
                 'buf swap type space g @ close-file throw\n'
                 's" r:b" pr s" r:d" pr h.count @ . h.free @ 1024 - .\n',
                 "0 cc bb d1 d2 3 12", None),
    "rferrors": (RAMFS + ': o r/o open-file nip . ;\n'
                 ': d delete-file . ;\n'
                 's" r:zz" o s" r:zz" d\n'
                 's" r:a" mk s" r:a" o s" r:a" d\n'
                 's" r:b" w/o open-file nip . cl\n'
                 's" r:a" w/o open-file nip .\n'
                 's" r:a*" w/o open-file nip .\n'
                 's" x" 999 write-file . create big 600 allot\n'
                 's" r:b" mk big 600 f @ write-file . cl depth .\n',
                 "-38 -38 0 -37 -37 -37 -37 -37 -37 0", None),
    # Re-creating empties a file; rename; copy from disk.
    "rfother": (RAMFS + 's" r:a" mk s" old" wl cl\n'
                's" r:a" mk s" new" wl cl s" r:a" pr\n'
                's" r:a" s" r:e" rename-file . s" r:e" pr\n'
                's" r:e" s" e" rename-file .\n'
                's" r:e" file-status nip . s" r:a" file-status nip .\n'
                's" d" s" r:f" copy-file . s" r:f" pr\n'
                's" d" s" d" copy-file .\n'
                'ram-dir\n',
                "new 0 new -37 0 -38 0 . -37 e 4 f 2 506 bytes free", None),
    # INCLUDED reads from the RAM disk; a reopened store
    # keeps its files; a cut-off slide is noticed.
    "rfinclude": (RAMFS + 's" r:i" mk s" 1 2 + ." wl s" ( x" wl\n'
                  's" y ) 7 ." wl cl\n'
                  'include r:i\n'
                  '1536 rd-open h.count @ .\n'
                  '1 h.busy ! hdr! 1536 rd-open h.count @ .\n',
                  "3 7 1 ram disk damaged: reformatted 0", None),
    # Typed after include ramdisk, which needs all three
    # include levels itself.
    "rdisk": ('s" d" s" r:d" copy-file . 42 include r:d\n'
              'variable f s" r:g" w/o create-file . f !\n'
              's" 5 6 * ." f @ write-line . f @ close-file .\n'
              's" r:d" delete-file . include r:g\n',
              "0 42 0 0 0 0 30", ["include ramdisk", "include rdisk"]),
    # The files are still there after loading again.
    "rdkeep": ('s" r:k" w/o create-file throw dup s" 7 8 * ." rot\n'
               'write-line throw close-file throw\n', "56",
               ["include ramdisk", "include rdkeep",
                "include ramdisk", "include r:k"]),
    "rdnone": (None, "#-59", ["include ramdisk"]),
    # RAM disk to drive and back, more than one piece
    # long; save again over it; not onto itself.
    "rdsave": (MKN + '40 s" r:s" mk s" r:s" s" s" copy-file .\n'
               's" s" s" r:t" copy-file . s" r:t" n\n'
               '3 s" r:s" mk s" r:s" s" s" copy-file . s" s" n\n'
               's" s" s" s" copy-file . s" s" n\n',
               "0 0 40 0 3 -37 3", ["include ramdisk", "include rdsave"]),
    # A save that does not fit is reported, and the
    # RAM disk copy is still whole.
    "rdfull": (MKN + '200 s" r:s" mk s" r:s" s" s" copy-file .\n'
               's" r:s" n\n',
               "-37 200", ["include ramdisk", "include rdfull"]),
    # A new store is formatted; reopening keeps regions.
    "regions": (ALLOC + "12 alloc-open 2 a 3 b 2 a 3 b\n"
              "4 scratch . 12 alloc-open 2 a 3 b\n",
              "1 3 1 3 8 1 3", None),
    # -24 size differs, -19 long name, -59 no room.
    "allocerr": (ALLOC + "12 alloc-open 2 a\n"
                 ": t 3 a ; ' t catch .\n"
                 ': u 1 s" ccccccccc" region ; \' u catch .\n'
                 "6 scratch . : v 4 b ; ' v catch .\n"
                 "3 b : w 1 scratch ; ' w catch .\n",
                 "1 -24 -19 6 -59 3 -59", None),
    # A damaged directory is formatted; size 0 has no room.
    "allocbad": (ALLOC + "12 alloc-open 2 a 3 b\n"
                 "0 fake 8 + c! 12 alloc-open 3 b\n"
                 "0 alloc-open : t 1 scratch ; ' t catch .\n",
                 "1 3 1 -59", None),
    # More regions than the whole-copy version's 8.
    "allocmany": (ALLOC + "99 alloc-open create n 1 allot\n"
                  ": m 20 0 do i 65 + n c! 1 n 1 region drop loop ;\n"
                  "m 99 alloc-open m 1 a\n",
                  "21", None),
    "reuregions": ("include reualloc\n"
                 '2 s" blocks" region . 3 s" ram" region .\n'
                 "3 scratch . units @ . 3 unit>reu d.\n"
                 "reu-banks #64 * alloc-open\n"
                 '3 s" ram" region . 2 s" blocks" region .\n',
                 "1 3 509 512 3072 3 1", None),
    "noreuregions": ("include reualloc\n"
                   ': t 1 s" x" region ; \' t catch .\n',
                   "-59", None),
    # Save and load above $A000. Writes to the disk.
    "highsave": ("$b000 here - allot\n"
                 "here 4 65 fill\n"
                 'here here 4 + s" y" bsave .\n'
                 "here 4 0 fill\n"
                 'here s" y" bload . here - . here 3 + c@ .\n',
                 "0 0 4 65", None),
}
# mos-sim cannot write files or send drive commands,
# and has no screen, keyboard buffer or timers.
VICE_ONLY = {"fdel", "fcreate", "ftype", "atxy", "keyq", "ms",
             "highsave", "noreuregions", "rdnone", "byereset", *REU}
# VICE's monitor cannot type this one.
SIM_ONLY = {"ctrld"}

# Typed commands that leave the C64 asking for more input, so
# they never print " ok": give these a fixed time instead. A
# new one not listed here still passes, but takes 180 s.
NO_OK = {"aborts": {"include aborts"}, "refillkb": {"t"}, "bracketkb": {"0 [if]", "1"},
         "quiteval": {'s" quit" evaluate'}, "quitnest": {"include q2"},
         "quitmany": {"include q"}, "quitstack": {"1 2 3 quit"}, "byereset": {"bye"}}

# Cases known to fail. They are not waited for, and one that
# starts passing is reported so it can be removed from here.
XFAIL = set()

# One per physical core, taking two hardware threads per core.
JOBS = max(1, (os.cpu_count() or 2) // 2)


def tmux(sock, *args):
    return subprocess.run(["tmux", "-S", sock, *args], check=True,
                          capture_output=True, text=True).stdout


PROMPT = r"\(C:\$[0-9a-f]{4}\)"
marks = itertools.count(0x1000)


def wait_for(sock, found, seconds=30):
    """Poll the VICE terminal until found(text) is not None."""
    end = time.time() + seconds
    while True:
        out = found(tmux(sock, "capture-pane", "-p", "-t", "v", "-S", "-"))
        if out is not None:
            return out
        if time.time() > end:
            raise subprocess.SubprocessError("VICE monitor timed out")
        time.sleep(0.05)


def mon(sock, command):
    """Run one monitor command and return what it printed.

    A numbered "~" command follows it; once that one has answered,
    the output of ours is complete.
    """
    mark = f"~ {next(marks):x}"
    tmux(sock, "send-keys", "-t", "v", command, "Enter")
    tmux(sock, "send-keys", "-t", "v", mark, "Enter")

    def found(text):
        head, sep, tail = text.rpartition(mark)
        if sep and re.search(PROMPT + r"\s*$", tail):
            return head.rpartition(command)[2]
    return wait_for(sock, found)


def screen(sock):
    """Break into the monitor and return the C64 screen as text."""
    tmux(sock, "send-keys", "-t", "v", "C-c")
    wait_for(sock, lambda t: re.search(PROMPT + r"\s*$", t))
    tmux(sock, "clear-history", "-t", "v")
    out = mon(sock, "screen")
    # Blank rows lose their trailing spaces, so those are optional.
    rows = re.findall(r"^\*C:[0-9a-f]{4}(?:  (.*))?$", out, re.M)
    return "".join(r.ljust(40)[:40] for r in rows[-25:]).lower()


def resume(sock, seconds):
    tmux(sock, "send-keys", "-t", "v", "x", "Enter")
    time.sleep(seconds)


def wait_screen(sock, done, seconds):
    """Let the C64 run until done(screen) holds on two looks in a row.

    Two, so that output caught half printed is not taken as final.
    Returns the last screen, also after the time is up.
    """
    end = time.time() + seconds
    last = None
    while True:
        resume(sock, 0.3)
        text = screen(sock)
        if (done(text) and text == last) or time.time() > end:
            return text
        last = text


def finished(cmd, text):
    """Has cmd ended, with " ok" or with an error report?"""
    after = text.partition(cmd)[2].rstrip()
    return after.endswith(" ok") or "<<<" in after


def run(name, work):
    source, want, cmds = CASES[name]
    disk = os.path.join(work, name + ".d64")
    shutil.copy("gforth-c64.d64", disk)
    files = {"b": B, "d": D, **MORE}
    if source is not None:
        files[name] = source
    for fname, text in files.items():
        path = os.path.join(work, fname + ".fs")
        with open(path, "w", newline="") as f:
            f.write(text)
        subprocess.run(["c1541", disk, "-write", path, fname + ",s"],
                       check=True, capture_output=True)
    if name in FREE:
        listing = subprocess.run(["c1541", disk, "-list"], check=True,
                                 capture_output=True, text=True).stdout
        blocks = int(re.search(r"(\d+) blocks free", listing)[1])
        path = os.path.join(work, "fill")
        with open(path, "wb") as f:
            f.write(bytes((blocks - FREE[name]) * 254))
        subprocess.run(["c1541", disk, "-write", path, "fill,s"],
                       check=True, capture_output=True)
    cmds = cmds or ["include " + name]
    reu = f"-reu -reusize {REU[name]} " if name in REU else ""
    sock = os.path.join(work, name + ".sock")
    tmux(sock, "new", "-d", "-s", "v", "-x", "100", "-y", "500",
         f"{X64SC} -config {work}/vicerc +sound -warp "
         f"{reu}-autostart {disk}")
    try:
        # Not at once: Ctrl-C would kill a VICE still starting up.
        time.sleep(3)
        text = wait_screen(sock, lambda t: "warranty" in t, 60)
        if "warranty" not in text:
            return "BOOT FAILED"
        for cmd in cmds:
            # Clear the screen, so an earlier " ok" cannot count.
            mon(sock, "f 0400 07e7 20")
            mon(sock, f"keybuf {cmd}\\x0d")
            if cmd in NO_OK.get(name, ()):
                resume(sock, 2)
                text = screen(sock)  # back into the monitor
                continue
            text = wait_screen(sock, lambda t: finished(cmd, t),
                               10 if name in XFAIL else 180)
    finally:
        subprocess.run(["tmux", "-S", sock, "kill-server"])
    # One command: keep everything, including "line N:" reports.
    cut = text.partition if len(cmds) == 1 else text.rpartition
    got = cut(cmds[-1])[2]
    if name == "byereset":
        got = text  # the reset clears the screen
    return " ".join(got.split())


def run_sim(name, work):
    source, want, cmds = CASES[name]
    files = {"b": B, "d": D, **MORE}
    if source is not None:
        files[name] = source
    if "int-tester" not in (source or ""):
        del files["int-tester"]  # the RAM disk is small
    files = {k: v.encode("ascii") for k, v in files.items()}
    # Libraries go on only when used: the RAM disk is small.
    used = (source or "") + " ".join(cmds or [])
    with open("arch/6502/manifest.fs") as f:
        entries = [line.split() for line in f]
    for _, lib, path in (e for e in entries if e[:1] == ["library-file"]):
        if re.search(rf"(?:include|require) {lib}(?![\w-])", used):
            with open(path, "rb") as f:
                files[lib] = f.read()  # c64.sh puts it on the d64
    # A library REQUIREs what it depends on.
    todo = list(files.values())
    for body in todo:  # grows: dependencies have their own
        for dep in re.findall(rb"^require ([\w-]+)", body, re.M):
            with open(f"kernel-ec/{dep.decode()}.fs", "rb") as f:
                files[dep.decode()] = f.read()
                todo.append(files[dep.decode()])
    cmds = cmds or ["include " + name]
    image = sim.build(work, files)
    r = subprocess.run(
        [os.path.join(sim.BIN, "mos-sim"), image], timeout=60,
        input="".join(c + "\n" for c in cmds).encode("ascii"),
        capture_output=True)
    text = r.stdout.decode("latin-1").lower()
    cut = text.partition if len(cmds) == 1 else text.rpartition
    got = " ".join(cut(cmds[-1])[2].split())
    if r.returncode:
        got += f" [mos-sim exit {r.returncode}]"
    return got


def check(name, runner=run):
    """Run one case in its own directory; return (passed, output)."""
    with tempfile.TemporaryDirectory() as work:
        try:
            got = runner(name, work)
        except (OSError, subprocess.SubprocessError) as e:
            return False, f"ERROR {e}"
    want = CASES[name][1]
    if name.startswith("see") or name == "asmmark":  # code addresses vary
        got = re.sub(r"\$[0-9a-f]{4}(?![0-9a-f])", "$*",
                     re.sub(r"\b[0-9a-f]{4}: ", "*: ", got))
    if want[0] in "#?":  # output must contain this
        return want.lstrip("?") in got, got
    return got.removesuffix("ok").strip() == want, got


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("-j", "--jobs", type=int, default=JOBS)
    ap.add_argument("--sim", action="store_true")
    ap.add_argument("names", nargs="*", metavar="name")
    args = ap.parse_args()
    names = args.names or list(CASES)
    if args.sim:
        names = [n for n in names if n not in VICE_ONLY]
    else:
        names = [n for n in names if n not in SIM_ONLY]
    start = time.time()
    failed = 0
    with ThreadPoolExecutor(args.jobs) as pool:
        runner = run_sim if args.sim else run
        results = pool.map(lambda n: check(n, runner), names)
        for name, (ok, got) in zip(names, results):
            xfail = name in XFAIL
            failed += ok == xfail
            label = (("XPASS" if ok else "xfail") if xfail
                     else ("pass" if ok else "FAIL"))
            print(f"{label:5} {name:10} "
                  f"want [{CASES[name][1]}] got [{got}]", flush=True)
    print(f"{len(names)} cases, {failed} unexpected, "
          f"{time.time() - start:.0f} s with {args.jobs} jobs")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
