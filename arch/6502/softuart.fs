require ./zero.fs

hex

label a-out
        $0A #. CMP,         \ Forth #lf ($0A)?
        2 $ BNE,
        $0D #. LDA,         \ Map to C64 newline ($0D)
        $FFD2 JMP,
2 $:    $08 #. CMP,         \ Forth #bs ($08)?
        3 $ BNE,
        $9D #. LDA,         \ Map to C64 CRSR-LEFT ($9D)
        $FFD2 JMP,
3 $:    $61 #. CMP,         \ < 'a'?
        1 $ BCC,
        $7B #. CMP,         \ >= 'z'+1?
        1 $ BCS,
        $DF #. AND,         \ Convert ASCII a-z ($61-$7A) to PETSCII A-Z ($41-$5A)
1 $:    $FFD2 JSR,          \ C64 KERNAL CHROUT
        RTS,
end-label

\ KERNAL cursor blink, C64/VIC-20 addresses:
\ $CC enable (0=blink), $CD countdown,
\ $CF 1=character currently reversed
label a-raw-in
        0 #. LDA,
        CC STA,             \ cursor on
0 $:    $FFE4 JSR,          \ C64 KERNAL GETIN
        0 #. CMP,
        0 $ BEQ,
        1 #. LDX,
        CD STX,             \ next phase at next IRQ
3 $:    CLI,
        SEI,
        CF LDX,             \ wait until un-reversed
        3 $ BNE,
        CC INC,             \ cursor off
        CLI,
        RTS,
end-label

label a-in
        a-raw-in JSR,
        $14 #. CMP,         \ C64 DEL key?
        2 $ BNE,
        $08 #. LDA,         \ Map to Forth #bs ($08)
        RTS,
2 $:    $41 #. CMP,         \ < 'A'?
        1 $ BCC,
        $5B #. CMP,         \ >= 'Z'+1?
        1 $ BCS,
        $20 #. ORA,         \ Convert PETSCII A-Z ($41-$5A) to ASCII a-z ($61-$7A)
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
: ascii-mode
  ['] ascii-emit is emit
  ['] ascii-key is key ;
: petscii-mode
  ['] raw-emit is emit
  ['] raw-key is key ;
