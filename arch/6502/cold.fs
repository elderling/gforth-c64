hex

\ 12-byte C64 BASIC stub at $0801: "10 SYS 2061"
080b ,          \ Next BASIC line pointer ($080B)
000a ,          \ Line number 10
9e c,           \ SYS token
char 2 c, char 0 c, char 6 c, char 1 c,
00 c,           \ End of BASIC line
0000 ,          \ End of BASIC program (current target address is now $080D = 2061)

label cpu-cold
    F7 #. LDX,
          TXS,
          CLD,             \ Decimal mode off (keep IRQs enabled for C64 KERNAL)
    IntoForth JMP,
end-label

