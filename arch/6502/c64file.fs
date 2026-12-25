\ C64 KERNAL File I/O 6502 primitives for GForth 1.0.0 (arch/6502)
require ./softuart.fs

hex

8 constant default-drive
variable drive
variable next-lfn
variable inc-fid

0 constant r/o
1 constant w/o

create fname-buf 64 allot
has? file-line constant /file-line
\ The loader (kernel-ec/c64io.fs) keeps one
\ line buffer per nesting level, indexed
\ by depth, so an outer file's current
\ line is not overwritten by an inner
\ include. Both sizes come from mach.fs.
has? file-depth constant /file-depth
\ One buffer per INCLUDED level, each
\ with 2 extra, as READ-LINE requires
create line-buf
has? file-line 2 + has? file-depth * allot

\ KERNAL SETLFS ( lfn dev sa -- )
code k-setlfs
  BOT- 2+  ,X LDA,
  N           STA,   \ N = dev
  BOT-     ,X LDY,   \ Y = sa
  BOT- 4 + ,X LDA,   \ A = lfn
  wpshd       STX,
  N           LDX,   \ X = dev
  $FFBA       JSR,   \ KERNAL SETLFS
  wpshd       LDX,
  INX, INX, INX, INX, INX, INX,
  Next,
end-code

\ KERNAL SETNAM ( addr u -- )
code k-setnam
  BOT- 2+ ,X LDA,
  N          STA,    \ N = addr lo
  BOT- 3 + ,X LDA,
  N 1+       STA,    \ N+1 = addr hi
  BOT-    ,X LDA,    \ A = len
  wpshd      STX,
  N          LDX,    \ X = addr lo
  N 1+       LDY,    \ Y = addr hi
  $FFBD      JSR,    \ KERNAL SETNAM
  wpshd      LDX,
  INX, INX, INX, INX,
  Next,
end-code

\ KERNAL OPEN ( -- ior )  0 = ok, non-zero = KERNAL error code
code k-open
  wpshd      STX,
  $FFC0      JSR,    \ KERNAL OPEN (Carry=1 -> error in A)
  wpshd      LDX,
  DEX, DEX,
  1 $        BCS,
  0 #.       LDA,
1 $:
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ KERNAL CLOSE ( lfn -- )
code k-close
  BOT-    ,X LDA,
  INX, INX,
  wpshd      STX,
  $FFC3      JSR,    \ KERNAL CLOSE
  wpshd      LDX,
  Next,
end-code

\ KERNAL CHKIN ( lfn -- ior )  KERNAL CHKIN takes LFN in X
code k-chkin
  BOT-    ,X LDA,
  N          STA,
  wpshd      STX,
  N          LDX,
  $FFC6      JSR,    \ KERNAL CHKIN (X = lfn)
  wpshd      LDX,
  1 $        BCS,
  0 #.       LDA,
1 $:
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ KERNAL CHKOUT ( lfn -- ior )  KERNAL CHKOUT takes LFN in X
code k-chkout
  BOT-    ,X LDA,
  N          STA,
  wpshd      STX,
  N          LDX,
  $FFC9      JSR,    \ KERNAL CHKOUT (X = lfn)
  wpshd      LDX,
  1 $        BCS,
  0 #.       LDA,
1 $:
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ KERNAL CLRCHN ( -- )
code k-clrchn
  wpshd      STX,
  $FFCC      JSR,    \ KERNAL CLRCHN
  wpshd      LDX,
  Next,
end-code

\ KERNAL CHRIN ( -- byte )
code k-chrin
  wpshd      STX,
  $FFCF      JSR,    \ KERNAL CHRIN
  wpshd      LDX,
  DEX, DEX,
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ The byte loop of READ-LINE (kernel-ec/c64io.fs),
\ in machine code: in Forth it cost about 3400
\ cycles a byte, several times the disk transfer.
\ Reads from the CHKIN channel into c-addr until
\ LF, u1 bytes, or a nonzero status. LF is not
\ stored. u2 bytes were stored. st is nonzero if
\ the file ended.
\ N = next free byte, N+2 = byte just read. The
\ u1 cell becomes the end address. KERNAL calls
\ clobber X and may clobber Y.
code k-line ( c-addr u1 -- u2 st )
  BOT- 2+ ,X LDA,
  N          STA,
  BOT- 3 + ,X LDA,
  N 1+       STA,
  CLC,
  BOT-    ,X LDA,
  N          ADC,
  BOT-    ,X STA,
  BOT- 1+ ,X LDA,
  N 1+       ADC,
  BOT- 1+ ,X STA,
  wpshd      STX,
1 $:                  \ next byte
  wpshd      LDX,
  N          LDA,
  BOT-    ,X CMP,
  2 $        BNE,
  N 1+       LDA,
  BOT- 1+ ,X CMP,
  4 $        BEQ,     \ buffer full
2 $:
  $FFCF      JSR,     \ KERNAL CHRIN
  N 2+       STA,
  $FFB7      JSR,     \ KERNAL READST
  TAY,
  5 $        BNE,     \ last byte of file
  N 2+       LDA,
  0A #.      CMP,
  4 $        BEQ,     \ end of line
  0 #.       LDY,
  N )Y       STA,
  N          INC,
  1 $        BNE,
  N 1+       INC,
  1 $        JMP,
4 $:                  \ line or buffer done
  wpshd      LDX,
  0 #.       LDA,     \ st = 0
  BOT-    ,X STA,
  6 $        JMP,
5 $:                  \ file ended; Y = status
  wpshd      LDX,
  BOT-    ,X STY,     \ st, nonzero
  N 2+       LDA,
  0A #.      CMP,
  6 $        BEQ,
  0 #.       LDY,
  N )Y       STA,
  N          INC,
  6 $        BNE,
  N 1+       INC,
6 $:                  \ u2 = N - c-addr
  SEC,
  N          LDA,
  BOT- 2+ ,X SBC,
  BOT- 2+ ,X STA,
  N 1+       LDA,
  BOT- 3 + ,X SBC,
  BOT- 3 + ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ KERNAL GETIN ( -- byte )  0 = no key
code k-getin
  wpshd      STX,
  $FFE4      JSR,    \ KERNAL GETIN
  wpshd      LDX,
  DEX, DEX,
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ KERNAL CHROUT ( byte -- )
code k-chrout
  BOT-    ,X LDA,
  INX, INX,
  wpshd      STX,
  $FFD2      JSR,    \ KERNAL CHROUT
  wpshd      LDX,
  Next,
end-code

\ KERNAL READST ( -- status )
code k-readst
  wpshd      STX,
  $FFB7      JSR,    \ KERNAL READST
  wpshd      LDX,
  DEX, DEX,
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ N, N+1, N+2 ($08-$0A, zero.fs) are scratch
\ here, only for the length of this word.
\ KERNAL LOAD ( addr verify -- end-addr ior )  verify: 0=load, 1=verify
code k-load
  BOT-    ,X LDA,    \ A = verify flag
  N          STA,
  BOT- 2+ ,X LDA,    \ X = load addr lo
  N 1+       STA,
  BOT- 3 + ,X LDA,   \ Y = load addr hi
  N 2+       STA,
  wpshd      STX,
  N          LDA,
  N 1+       LDX,
  N 2+       LDY,
  $FFD5      JSR,    \ KERNAL LOAD -> Carry=1 err in A, Carry=0 end in X/Y
  N 1+       STX,
  N 2+       STY,
  wpshd      LDX,
  1 $        BCS,
  N 1+       LDA,
  BOT- 2+ ,X STA,
  N 2+       LDA,
  BOT- 3 + ,X STA,
  0 #.       LDA,
  BOT-    ,X STA,
  BOT- 1+ ,X STA,
  Next,
1 $:
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

\ The KERNAL SAVE call takes the address of a
\ zero page pointer to the start address. We
\ use $08/$09, which is N (zero.fs). The end
\ address goes straight to X/Y: it must not be
\ parked in N, which would overwrite the start
\ and save no data. end-addr is one past the
\ last byte. The result is a PRG file: the
\ start address, then the bytes.
\ KERNAL SAVE ( start-addr end-addr -- ior )
code k-save
  BOT- 2+ ,X LDA,    \ start lo -> ZP $08
  $08        STA,
  BOT- 3 + ,X LDA,   \ start hi -> ZP $09
  $09        STA,
  BOT- 1+ ,X LDY,    \ Y = end hi
  BOT-    ,X LDA,    \ A = end lo
  INX, INX,
  wpshd      STX,    \ before X is reused
  TAX,               \ X = end lo
  $08 #.     LDA,    \ ZP pointer address ($08)
  $FFD8      JSR,    \ KERNAL SAVE
  wpshd      LDX,
  1 $        BCS,
  0 #.       LDA,
1 $:
  BOT-    ,X STA,
  0 #.       LDA,
  BOT- 1+ ,X STA,
  Next,
end-code

decimal

\ Reset the machine, as the reset line would
\ (BYE). The drive is not reset: a file left
\ open for writing is not closed.
Code c64-reset
        $FFFC ). JMP,
end-code
