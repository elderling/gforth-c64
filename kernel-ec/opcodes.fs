\ OPCODES.FS  6510 instruction table
\
\ Shared by asm.fs and disasm.fs, which each load it
\ with REQUIRE. The assembler runs these words; the
\ disassembler searches them for an opcode and prints
\ the name it finds.
\
\ The mnemonics go in their own word list, ASM-LIST,
\ so that they hide no names and ASSEMBLER (asm.fs)
\ has a list to switch to. The list is made here
\ without order.fs, so SEE does not have to load it.

\ An empty list: the threads, then the cell that
\ chains it onto WORDLISTS, as WORDLIST in order.fs
\ does. MARKER needs that chain.
align here  #threads cells allot
dup #threads cells 0 fill
here wordlists @ ,  wordlists !
constant asm-list

\ One-byte instructions: the word holds the opcode.
: op1 ( opcode "name" -- ) create c,  does> c@ c, ;

\ Instructions with an operand. The 6510 numbers
\ their opcodes as base + 4 * slot, where the slot
\ (0-7) stands for an addressing mode:
\   0 x) or #.   1 zero page   2 #. or a.
\   3 address    4 )y          5 zero page ,x
\   6 ,y         7 address ,x
\ Each word holds three bytes: the base opcode, a
\ mask with a bit for each slot it has, and flags.
\ Flag 1: #. is slot 0, and slot 2 is a. (all but
\ the arithmetic group). Flag 2: the index register
\ is Y, not X (LDX and STX).
\ What an instruction with an operand does when run.
\ The assembler fills this in (asm.fs); without it
\ these words are only data for the disassembler.
defer op8-run ( data -- )

: op8 ( base mask flags "name" -- )
  create rot c, swap c, c,  does> op8-run ;

\ One of each kind stays outside the list. The
\ disassembler compares code fields with theirs.
0 op1 (op1)
0 0 0 op8 (op8)

\ The mnemonics. The old current list stays on the
\ stack until the end of the file.
current @  asm-list current !
$00 op1 brk,  $08 op1 php,  $18 op1 clc,  $28 op1 plp,
$38 op1 sec,  $40 op1 rti,  $48 op1 pha,  $58 op1 cli,
$60 op1 rts,  $68 op1 pla,  $78 op1 sei,  $88 op1 dey,
$8a op1 txa,  $98 op1 tya,  $9a op1 txs,  $a8 op1 tay,
$aa op1 tax,  $b8 op1 clv,  $ba op1 tsx,  $c8 op1 iny,
$ca op1 dex,  $d8 op1 cld,  $e8 op1 inx,  $ea op1 nop,
$f8 op1 sed,

$01 $ff 0 op8 ora,   $21 $ff 0 op8 and,
$41 $ff 0 op8 eor,   $61 $ff 0 op8 adc,
$81 $fb 0 op8 sta,   $a1 $ff 0 op8 lda,
$c1 $ff 0 op8 cmp,   $e1 $ff 0 op8 sbc,
$02 $ae 1 op8 asl,   $22 $ae 1 op8 rol,
$42 $ae 1 op8 lsr,   $62 $ae 1 op8 ror,
$82 $2a 3 op8 stx,   $a2 $ab 3 op8 ldx,
$c2 $aa 1 op8 dec,   $e2 $aa 1 op8 inc,
$20 $0a 1 op8 bit,   $80 $2a 1 op8 sty,
$a0 $ab 1 op8 ldy,   $c0 $0b 1 op8 cpy,
$e0 $0b 1 op8 cpx,
current !
