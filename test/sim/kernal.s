; Stand-in C64 KERNAL for running the unmodified image on mos-sim.
;
; The Forth reaches devices through the KERNAL jump table, so
; providing those addresses is enough; no Forth source changes.
; This is a test double, not an emulator: no screen, IRQ, timing
; or ROM banking. Those still need VICE.
;
; Chunk 1: console only. File calls abort the simulator, so a
; test that needs them fails loudly instead of seeing fake success.

; mos-sim memory-mapped I/O
SIM_IN   = 0xfff5      ; read: next byte of stdin
SIM_EOF  = 0xfff6      ; read: 1 if that read hit end of input
SIM_ABRT = 0xfff7
SIM_EXIT = 0xfff8
SIM_OUT  = 0xfff9

; Start of c64-cold: the SYS 2065 in the image's BASIC stub
COLD     = 2065
SHFLAG   = 0x028d

        .section .text,"ax"

; Reset: set the KERNAL variables the Forth reads directly
; (see arch/6502/zero.fs and softuart.fs), then start it.
        .global reset
reset:  cld
        lda #0
        sta 0x90       ; ST, I/O status
        sta 0x98       ; number of open files
        sta 0xc6       ; keys waiting
        sta 0xcf       ; cursor not reversed, or KEY waits forever
        sta SHFLAG     ; no shift keys held
        jmp COLD

; CHROUT: A is PETSCII, written to stdout as ASCII.
; Keeps A, X, Y and returns carry clear, as the KERNAL does.
chrout: pha
        cmp #13
        bne 1f
        lda #10
        bne put
1:      cmp #0x20
        bcc drop       ; other controls (charset switch etc.)
        cmp #0x41
        bcc put        ; space, digits, punctuation
        cmp #0x5b
        bcs 2f
        ora #0x20      ; $41-$5A -> a-z
        bne put
2:      cmp #0x61
        bcc put        ; [ \ ] ^ _
        cmp #0x80
        bcc put
        cmp #0x9d      ; cursor left -> backspace
        bne 3f
        lda #8
        bne put
3:      cmp #0xc1
        bcc symbol
        cmp #0xdb
        bcs symbol
        and #0x7f      ; $C1-$DA -> A-Z
        bne put
; The graphics characters the Forth uses for ASCII symbols
; (inverse of a-sym in softuart.fs).
symbol: stx save
        ldx #4
4:      cmp petsym,x
        beq 5f
        dex
        bpl 4b
        ldx save       ; anything else has no ASCII form
        jmp drop
5:      lda ascsym,x
        ldx save
put:    sta SIM_OUT
drop:   pla
        clc
        rts

petsym: .byte 0xb3, 0xa5, 0xab, 0xb1, 0xad
ascsym: .byte '{', '|', '}', '~', 0x60

; GETIN: next stdin byte, as the C64 keyboard would report it
; (a-in in softuart.fs turns that back into ASCII). LF becomes
; RETURN. The symbols with no C64 key are typed as C= chords,
; which a-in tells apart by SHFLAG ($028D), so set both.
; The real GETIN returns 0 when no key is waiting; this one
; blocks instead, and ends the simulation at end of input.
; Keeps X and Y.
getin:  lda SIM_IN
        pha
        lda SIM_EOF
        beq 1f
        lda #0
        sta SIM_EXIT
1:      lda #0
        sta SHFLAG
        pla
        cmp #10
        bne 2f
        lda #13
        rts
2:      cmp #0x41
        bcc done
        cmp #0x5b
        bcs 3f
        ora #0x80      ; A-Z -> $C1-$DA
        rts
3:      stx save
        ldx #4         ; { | } ~ grave
4:      cmp ascsym,x
        beq 6f
        dex
        bpl 4b
        ldx save
        cmp #0x61
        bcc done
        cmp #0x7b
        bcs done
        and #0xdf      ; a-z -> $41-$5A
done:   clc
        rts
6:      lda #2         ; C= held
        sta SHFLAG
        lda chord,x
        ldx save
        rts

; Key codes of the chords, in ascsym order
chord:  .byte 0x5b, 0xde, 0x5d, 0xdf, 0xa4

unimplemented:
        sta SIM_ABRT

        .section .bss
save:   .byte 0

; The jump table, at the real KERNAL addresses. .org is an
; offset from $FFB7, where sim.py's linker script puts this.
        .macro entry addr, target
        .org \addr - 0xffb7
        jmp \target
        .endm

        .section .kernal,"ax"
        entry 0xffb7, unimplemented   ; READST
        entry 0xffba, unimplemented   ; SETLFS
        entry 0xffbd, unimplemented   ; SETNAM
        entry 0xffc0, unimplemented   ; OPEN
        entry 0xffc3, unimplemented   ; CLOSE
        entry 0xffc6, unimplemented   ; CHKIN
        entry 0xffc9, unimplemented   ; CHKOUT
        entry 0xffcc, unimplemented   ; CLRCHN
        entry 0xffcf, unimplemented   ; CHRIN
        entry 0xffd2, chrout
        entry 0xffd5, unimplemented   ; LOAD
        entry 0xffd8, unimplemented   ; SAVE
        entry 0xffe4, getin

        .section .vectors,"a"
        .word reset
