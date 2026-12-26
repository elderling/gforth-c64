require ./zero.fs

hex

\ ASCII control/graphic table for $7B-$7E:
\ { ($B3), | ($A5), } ($AB), ~ ($B1)
label a-sym
        $B3 c, $A5 c, $AB c, $B1 c,
end-label

\ ASCII in A -> PETSCII to CHROUT. Controls:
\ LF/CR newline, BS left, FF clear; others and
\ bytes >= $7F are ignored.
label a-out
        $20 #. CMP,
        0 $ BCS,
        $0A #. CMP,
        1 $ BEQ,
        $0D #. CMP,
        1 $ BEQ,
        $08 #. CMP,
        2 $ BEQ,
        $0C #. CMP,
        3 $ BEQ,
        RTS,
1 $:    $0D #. LDA,         \ newline
        $FFD2 JMP,
2 $:    $9D #. LDA,         \ CRSR-LEFT
        $FFD2 JMP,
3 $:    $93 #. LDA,         \ clear screen
        $FFD2 JMP,
0 $:    $7F #. CMP,
        4 $ BCC,
        RTS,
4 $:    $41 #. CMP,
        9 $ BCC,            \ unchanged
        $5B #. CMP,
        5 $ BCC,            \ A-Z
        $60 #. CMP,
        6 $ BEQ,            \ grave
        9 $ BCC,            \ [ \ ] ^ _
        $7B #. CMP,
        7 $ BCC,            \ a-z
        SEC,
        $7B #. SBC,
        TAY,
        a-sym ,Y LDA,
        $FFD2 JMP,
5 $:    $80 #. ORA,         \ A-Z -> $C1-$DA
        $FFD2 JMP,
6 $:    $AD #. LDA,         \ grave
        $FFD2 JMP,
7 $:    $DF #. AND,         \ a-z -> $41-$5A
9 $:    $FFD2 JMP,
end-label

\ KERNAL cursor blink, C64/VIC-20 addresses:
\ Write $CC with the $: the C64's own
\ assembler reads CC as a condition code.
\ $CC enable (0=blink), $CD countdown,
\ $CF 1=character currently reversed
label a-raw-in
        0 #. LDA,
        $CC STA,             \ cursor on
0 $:    $FFE4 JSR,          \ C64 KERNAL GETIN
        0 #. CMP,
        0 $ BEQ,
        $028D LDY,          \ SHFLAG: 2 = C= held
        1 #. LDX,
        CD STX,             \ next phase at next IRQ
3 $:    CLI,
        SEI,
        CF LDX,             \ wait until un-reversed
        3 $ BNE,
        $CC INC,             \ cursor off
        CLI,
        RTS,
end-label

label a-in
        a-raw-in JSR,
        $14 #. CMP,         \ C64 DEL key?
        2 $ BNE,
        $08 #. LDA,         \ Map to Forth #bs ($08)
        RTS,
\ GEOS 2.0 chords, aliases for ASCII punctuation
2 $:    $DC #. CMP,         \ C= -
        4 $ BNE,
        $5F #. LDA,         \ _
        RTS,
4 $:    $DF #. CMP,         \ C= *
        5 $ BNE,
        $7E #. LDA,         \ ~
        RTS,
5 $:    $A4 #. CMP,         \ C= @
        6 $ BNE,
        $60 #. LDA,         \ `
        RTS,
6 $:    $DE #. CMP,         \ C= up-arrow
        7 $ BNE,
        $7C #. LDA,         \ |
        RTS,
\ These codes also come from other keys, so
\ check that C= alone was held (Y = SHFLAG).
7 $:    $7B #. LDX,
        $5B #. CMP,         \ C= : (the [ key)
        8 $ BEQ,
        $7D #. LDX,
        $5D #. CMP,         \ C= ; (the ] key)
        8 $ BEQ,
        $5C #. LDX,
        $3F #. CMP,         \ C= /
        9 $ BNE,
8 $:    2 #. CPY,
        9 $ BNE,
        TXA,
        RTS,
9 $:    $41 #. CMP,         \ < 'A'?
        1 $ BCC,
        $5B #. CMP,
        3 $ BCC,            \ $41-$5A -> a-z
        $C1 #. CMP,
        1 $ BCC,
        $DB #. CMP,
        1 $ BCS,
        $7F #. AND,         \ $C1-$DA -> A-Z
        RTS,
3 $:    $20 #. ORA,
1 $:    RTS,
end-label

Code ascii-emit
        BOT- ,X         LDA,
                        INX, INX,
        wpshd           STX,
        a-out           JSR,
        wpshd           LDX,
                        Next,
end-code

Code raw-emit
        BOT- ,X         LDA,
                        INX, INX,
        wpshd           STX,
        $FFD2           JSR,
        wpshd           LDX,
                        Next,
end-code

Code ascii-key
        wpshd           STX,
        a-in            JSR,
        wpshd           LDX,
                        DEX, DEX,
        BOT- ,X         STA,
        0 #.            LDA,
        BOT- 1+ ,X      STA,
                        Next,
end-code

Code raw-key
        wpshd           STX,
        a-raw-in        JSR,
        wpshd           LDX,
                        DEX, DEX,
        BOT- ,X         STA,
        0 #.            LDA,
        BOT- 1+ ,X      STA,
                        Next,
end-code

: (key?) -1 ;
defer emit
defer key
' ascii-emit is emit
' ascii-key is key
: page 0C emit ;
