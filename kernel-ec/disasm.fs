\ DISASM.FS  Show machine code as 6510 instructions
\
\ Loaded from disk on the C64:  include disasm
\
\ disasm ( addr u -- ) \ tools
\ Show the instructions that start in the u bytes at
\ addr, written the way asm.fs takes them: operand,
\ addressing mode, instruction. To look at the code
\ of a CODE word or a primitive:
\
\   ' dup @ 12 disasm
\
\ Differences from asm.fs source:
\ - Branches have no words there, so they are shown
\   with their usual names and the target address.
\ - A jump to Next is shown as NEXT, .
\ - A byte that is no instruction is shown as C, .
\ Numbers are in hex whatever BASE is: two digits
\ for a zero page address or a byte, else four.

require opcodes

\ .HEX shows u as n hex digits, leaving BASE alone.
: .hex ( u n -- )
  base @ >r hex
  >r 0 <# r> 0 ?do # loop #> type
  r> base ! ;
: .$ ( u n -- )  [char] $ emit .hex space ;

variable dis-p   \ address of the instruction
: .byte-arg ( -- )  dis-p @ 1+ c@ 2 .$ ;
: word-arg ( -- u )  dis-p @ 1+ @ ;
: .word-arg ( -- )  word-arg 4 .$ ;

\ Finding the mnemonic. All words made by one
\ defining word have the same code field, which is
\ how OP1 and OP8 words are told from others.
: op1? ( xt -- f )  @ ['] brk, @ = ;

\ Does this opcode come from the OP8 word whose
\ data (base, mask, flags) is at body? Bits 2-4 are
\ the addressing slot, the rest must equal the base.
: op8? ( byte body -- f )
  2dup c@ xor $e3 and if 2drop false exit then
  1+ c@ swap 2 rshift 7 and rshift 1 and 0<> ;
: op-match? ( byte xt -- f )
  dup op1? if >body c@ = exit then
  dup @ ['] lda, @ = if >body op8? exit then
  2drop false ;

\ Search one thread of the word list, newest first.
: op-thread ( byte slot -- byte nt|0 )
  begin @ dup ['] op1 u> while
    2dup name>string + cfaligned op-match?
    if exit then
  repeat drop 0 ;
: find-op ( byte -- nt|0 )
  forth-wordlist #threads 0 ?do   ( byte slot )
    2dup op-thread nip ?dup
    if nip nip unloop exit then
    cell+
  loop
  2drop 0 ;

\ Operand and mode of an OP8 instruction. Flags are
\ described in opcodes.fs. Returns the length.
variable dis-flags
: index. ( flag -- )
  dis-flags @ and if ." ,y " else ." ,x " then ;
: .operand ( slot -- len )
  case
    0 of .byte-arg
         dis-flags @ 1 and if ." #. " else ." x) " then
         2 endof
    1 of .byte-arg 2 endof
    2 of dis-flags @ 1 and if ." a. " 1
         else .byte-arg ." #. " 2 then endof
    3 of .word-arg 3 endof
    4 of .byte-arg ." )y " 2 endof
    5 of .byte-arg 2 index. 2 endof
    6 of .word-arg ." ,y " 3 endof
    7 of .word-arg 2 index. 3 endof
  endcase ;

\ Branches have $10 in the low five bits, and the
\ top three bits say which of the eight it is.
: .branch ( byte -- len )
  dis-p @ 1+ c@  dup $80 and if $100 - then
  dis-p @ 2 + +  4 .$
  5 rshift 3 *  s" bplbmibvcbvsbccbcsbnebeq"
  drop + 3 type ." , " 2 ;

: .jmp ( -- len )
  word-arg ['] noop @ 1+ @ =  \ as NEXT, in asm.fs
  if ." next, " else .word-arg ." jmp, " then 3 ;

: .table-op ( byte -- len )
  dup find-op dup 0= if drop 2 .$ ." c, " 1 exit then
  name>string 2dup + cfaligned   ( byte c-addr u xt )
  dup op1? if drop type drop space 1 exit then
  >body 2 + c@ dis-flags !
  rot 2 rshift 7 and .operand >r  type space  r> ;

: dis-insn ( addr -- len )
  dup dis-p !  c@
  dup $1f and $10 = if .branch exit then
  case
    $4c of .jmp endof
    $6c of .word-arg ." ). jmp, " 3 endof
    $20 of .word-arg ." jsr, " 3 endof
    dup .table-op swap
  endcase ;

: disasm ( addr u -- ) \ tools
  begin dup 0> while   ( addr u )
    cr over 4 .hex ." : "
    over dis-insn      ( addr u len )
    rot over +  -rot -
  repeat 2drop ;
