; Stand-in C64 KERNAL for running the unmodified image on mos-sim.
;
; The Forth reaches devices through the KERNAL jump table, so
; providing those addresses is enough; no Forth source changes.
; This is a test double, not an emulator: no screen, IRQ, timing
; or ROM banking. Those still need VICE.
;
; Console, plus files read from a RAM disk that sim.py builds.
; Anything not modelled aborts the simulator, so a test that
; needs it fails loudly instead of seeing fake success. Not
; modelled: CHKOUT (all file writing), LOAD, SAVE, drive
; commands, the directory, devices other than 8, and a 1541
; closing every channel when channel 15 is closed.

; mos-sim memory-mapped I/O
SIM_IN   = 0xfff5      ; read: next byte of stdin
SIM_EOF  = 0xfff6      ; read: 1 if that read hit end of input
SIM_ABRT = 0xfff7
SIM_EXIT = 0xfff8
SIM_OUT  = 0xfff9

; Start of c64-cold: the SYS 2065 in the image's BASIC stub
COLD     = 2065

; KERNAL variables that the Forth reads directly (c64io.fs)
ST       = 0x90        ; I/O status of the last operation
NFILES   = 0x98        ; number of open files
LFNS     = 0x0259      ; logical file number per slot
DEVS     = 0x0263      ; device number per slot
SLOTS    = 10

; Zero page pointers for this shim. $FB-$FE are free on a real
; C64, and the Forth keeps off $90-$FF (zero.fs).
PTR      = 0xfb
NAME     = 0xfd
SHFLAG   = 0x028d

        .section .text,"ax"

; Reset: set the KERNAL variables the Forth reads directly
; (see arch/6502/zero.fs and softuart.fs), then start it.
        .global reset
reset:  cld
        lda #0x37      ; bank register at power-on; c64-cold
        sta 0x01       ; clears bit 0 (no banking here)
        lda #0
        sta ST
        sta NFILES
        sta status     ; drive status: OK
        sta 0xc6       ; keys waiting
        sta 0xcf       ; cursor not reversed, or KEY waits forever
        sta SHFLAG     ; no shift keys held
        lda #0xff
        sta cur        ; input is the keyboard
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

; ---- Files ----
;
; The disk, at DISK (set by sim.py), is a list of
;   name length, PETSCII name, data length (2), data
; ended by a zero name length.
;
; Each open file has a slot, the same index as in the KERNAL's
; own tables, holding the next byte's address and bytes left.
; Channel 15 is the drive's status channel: the KERNAL OPEN of a
; missing file succeeds, and only this text says it failed.

setlfs: sta lfn
        stx dev
        sty sa
        rts

setnam: sta namelen
        stx nameptr
        sty nameptr+1
        rts

; A = logical file number. Carry set and X = slot if open.
find:   ldx NFILES
1:      dex
        bmi 2f
        cmp LFNS,x
        bne 1b
        sec
        rts
2:      clc
        rts

; Carry set and A = KERNAL error code on failure.
open:   lda dev
        cmp #8
        bne 9f
        lda lfn
        jsr find
        bcc 1f
        lda #2         ; file already open (carry is set)
        rts
1:      ldx NFILES
        cpx #SLOTS
        bcc 2f
        lda #1         ; too many files (carry is set)
        rts
2:      lda lfn
        sta LFNS,x
        lda dev
        sta DEVS,x
        inc NFILES
        lda #0
        sta ST
        sta leftlo,x
        sta lefthi,x
        lda lfn
        cmp #15
        bne 3f
        lda namelen    ; a command string: not modelled
        bne 9f
        clc
        rts
3:      lda sa         ; open-file uses 1 to write: the disk
        cmp #1         ; is write protected
        bne 4f
        lda #2
        sta status
        clc
        rts
4:      jsr lookup
        clc
        rts
9:      jmp unimplemented

; Point slot X at the named file, and set the drive status.
lookup: lda nameptr
        sta NAME
        lda nameptr+1
        sta NAME+1
        ldy #0         ; the name ends at any ",s,r" suffix
1:      cpy namelen
        beq 2f
        lda (NAME),y
        cmp #0x2c      ; comma
        beq 2f
        iny
        bne 1b
2:      sty wanted
        lda #<DISK
        sta PTR
        lda #>DISK
        sta PTR+1
next:   ldy #0
        lda (PTR),y
        beq missing
        sta entlen
        lda #1
        jsr skip       ; PTR -> the entry's name
        lda entlen
        cmp wanted
        bne differ
        ldy #0
3:      lda (PTR),y
        cmp (NAME),y
        bne differ
        iny
        cpy wanted
        bne 3b
        jsr header
        lda PTR
        sta ptrlo,x
        lda PTR+1
        sta ptrhi,x
        lda size
        sta leftlo,x
        lda size+1
        sta lefthi,x
        lda #0
        sta status     ; 00, OK
        rts
differ: jsr header
        clc
        lda PTR
        adc size
        sta PTR
        lda PTR+1
        adc size+1
        sta PTR+1
        jmp next
missing:
        lda #1
        sta status     ; 62, FILE NOT FOUND
        rts

; From an entry's name, read its size and move PTR to its data.
header: lda entlen
        jsr skip
        ldy #0
        lda (PTR),y
        sta size
        iny
        lda (PTR),y
        sta size+1
        lda #2
        ; fall through
skip:   clc            ; PTR += A
        adc PTR
        sta PTR
        bcc 1f
        inc PTR+1
1:      rts

; X = logical file number.
chkin:  txa
        jsr find
        bcs 1f
        lda #3         ; file not open
        sec
        rts
1:      stx cur
        lda #0
        sta ST
        lda LFNS,x
        cmp #15
        bne 2f
        lda leftlo,x   ; finished the last message?
        ora lefthi,x
        bne 2f
        ldy status     ; then start on the current one
        lda msglen,y
        sta leftlo,x
        tya
        asl            ; msgptr holds two bytes each
        tay
        lda msgptr,y
        sta ptrlo,x
        lda msgptr+1,y
        sta ptrhi,x
2:      clc
        rts

; Next byte of the input file in A. Keeps X and Y. ST gets $40
; together with the last byte, which is what read-line expects.
; Past the end: RETURN with $42, a timeout.
chrin:  stx savex
        sty savey
        ldx cur
        bmi 9f         ; keyboard CHRIN is not modelled
        lda leftlo,x
        ora lefthi,x
        bne 1f
        lda #0x42
        sta ST
        lda #13
        bne 4f
1:      lda ptrlo,x
        sta PTR
        lda ptrhi,x
        sta PTR+1
        ldy #0
        lda (PTR),y
        pha
        inc ptrlo,x
        bne 2f
        inc ptrhi,x
2:      lda leftlo,x
        bne 3f
        dec lefthi,x
3:      dec leftlo,x
        lda leftlo,x
        ora lefthi,x
        bne 5f
        lda #0x40
        sta ST
        lda LFNS,x
        cmp #15
        bne 5f
        lda #0         ; reading the status clears it
        sta status
5:      pla
4:      ldx savex
        ldy savey
        clc
        rts
9:      jmp unimplemented

clrchn: lda #0xff
        sta cur
        rts

readst: lda ST
        rts

; A = logical file number. Later slots move down one.
close:  jsr find
        bcc 3f
        lda #0xff
        sta cur
        dec NFILES
1:      cpx NFILES
        beq 3f
        lda LFNS+1,x
        sta LFNS,x
        lda DEVS+1,x
        sta DEVS,x
        lda ptrlo+1,x
        sta ptrlo,x
        lda ptrhi+1,x
        sta ptrhi,x
        lda leftlo+1,x
        sta leftlo,x
        lda lefthi+1,x
        sta lefthi,x
        inx
        bne 1b
3:      clc
        rts

unimplemented:
        sta SIM_ABRT

; Drive status messages, in PETSCII (ASCII capitals are the
; unshifted letters).
msg0:   .ascii "00, OK,00,00\r"
msg1:   .ascii "62, FILE NOT FOUND,00,00\r"
msg2:   .ascii "26, WRITE PROTECT ON,00,00\r"
msgend:
msgptr: .word msg0, msg1, msg2
msglen: .byte msg1-msg0, msg2-msg1, msgend-msg2

        .section .bss
save:   .byte 0
savex:  .byte 0
savey:  .byte 0
lfn:    .byte 0
dev:    .byte 0
sa:     .byte 0
namelen: .byte 0
nameptr: .word 0
wanted: .byte 0
entlen: .byte 0
size:   .word 0
status: .byte 0
cur:    .byte 0        ; input slot, $FF = keyboard
ptrlo:  .fill SLOTS
ptrhi:  .fill SLOTS
leftlo: .fill SLOTS
lefthi: .fill SLOTS

; The jump table, at the real KERNAL addresses. .org is an
; offset from $FFB7, where sim.py's linker script puts this.
        .macro entry addr, target
        .org \addr - 0xffb7
        jmp \target
        .endm

        .section .kernal,"ax"
        entry 0xffb7, readst
        entry 0xffba, setlfs
        entry 0xffbd, setnam
        entry 0xffc0, open
        entry 0xffc3, close
        entry 0xffc6, chkin
        entry 0xffc9, unimplemented   ; CHKOUT
        entry 0xffcc, clrchn
        entry 0xffcf, chrin
        entry 0xffd2, chrout
        entry 0xffd5, unimplemented   ; LOAD
        entry 0xffd8, unimplemented   ; SAVE
        entry 0xffe4, getin

        .section .vectors,"a"
        .word reset
