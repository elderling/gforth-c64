10 rem jiffydos + turbo serial read test
20 w$="abcdefghijklmnopqrstuvwxyz0123456789"
30 for i=0 to 28:read b:poke 49152+i,b:next
40 data 162,1,32,198,255,169,0,133,251
41 data 32,207,255,164,251,153,0,193
42 data 230,251,165,251,201,36,208,240
43 data 32,204,255,96
44 rem same loop, printing "." after each byte
45 for i=0 to 33:read b:poke 49200+i,b:next
46 data 162,1,32,198,255,169,0,133,251
47 data 32,207,255,164,251,153,0,193
48 data 169,46,32,210,255
49 data 230,251,165,251,201,36,208,235
50 data 32,204,255,96
51 rem same loop, only pausing after each byte
52 for i=0 to 38:read b:poke 49250+i,b:next
53 data 162,1,32,198,255,169,0,133,251
54 data 32,207,255,164,251,153,0,193
55 data 160,20,162,0,202,208,253,136,208,248
56 data 230,251,165,251,201,36,208,230
57 data 32,204,255,96
58 m=49152:print "turbo off, then press a key":gosub 900
60 open 15,8,15,"s0:turbotest":close 15
61 open 1,8,2,"turbotest,s,w":print#1,w$:close 1
62 rem directory reference, read with turbo off
63 gosub 850:gosub 600:r$=a$
70 print "turbo on, then press a key":gosub 900
100 print "1 get#  (stops after each byte)"
110 gosub 800:a$=""
120 for i=1 to 36:get#1,c$:a$=a$+c$:next
130 close 1:gosub 700
200 print "2 input# (continuous)"
210 gosub 800:a$="":input#1,a$
220 close 1:gosub 700
300 print "3 chrin loop (continuous)"
310 gosub 800:gosub 600:gosub 700
400 print "4 directory, get#"
410 gosub 850:a$=""
420 for i=1 to 36:get#1,c$:a$=a$+left$(c$+chr$(0),1):next
430 close 1:w$=r$:gosub 700
500 print "5 directory, chrin loop"
510 gosub 850:gosub 600:gosub 700
520 m=49200
530 print "6 directory, chrin loop + print"
540 gosub 850:gosub 600:print:gosub 700
550 print "7 file, chrin loop + print"
560 w$="abcdefghijklmnopqrstuvwxyz0123456789"
570 gosub 800:gosub 600:print:gosub 700
580 m=49250
581 print "8 directory, chrin loop + pause"
582 gosub 850:gosub 600:t$=w$:w$=r$:gosub 700
583 print "9 file, chrin loop + pause"
584 w$=t$:gosub 800:gosub 600:gosub 700
585 end
600 for i=0 to 35:poke 49408+i,0:next
610 sys m:close 1:a$=""
620 for i=0 to 35:a$=a$+chr$(peek(49408+i)):next
630 return
700 if a$=w$ then print " pass":return
710 print " fail, got:"
720 for i=1 to len(a$):print asc(mid$(a$,i,1));:next
730 print:return
800 open 1,8,2,"turbotest,s,r":return
850 open 1,8,0,"$":return
900 get k$:if k$="" then 900
910 return
