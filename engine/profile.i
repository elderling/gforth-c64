if (VM_IS_INST(*ip, 0)) {
  add_inst(b, "(docol)");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 1)) {
  add_inst(b, "(docon)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 2)) {
  add_inst(b, "(dovar)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 3)) {
  add_inst(b, "(douser)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 4)) {
  add_inst(b, "(dodefer)");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 5)) {
  add_inst(b, "(dofield)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 6)) {
  add_inst(b, "(dovalue)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 7)) {
  add_inst(b, "(dodoes)");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 8)) {
  add_inst(b, "(doabicode)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 9)) {
  add_inst(b, "(do;abicode)");
  ip += 1;
  goto _endif_;
}
GROUPADD(10)
GROUP( control, 10)
if (VM_IS_INST(*ip, 10)) {
  add_inst(b, "noop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 11)) {
  add_inst(b, "call");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 12)) {
  add_inst(b, "execute");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 13)) {
  add_inst(b, "perform");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 14)) {
  add_inst(b, ";s");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 15)) {
  add_inst(b, "execute-;s");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 16)) {
  add_inst(b, "unloop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 17)) {
  add_inst(b, "lit-perform");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 18)) {
  add_inst(b, "does-xt");
  ip += 2;
  return;
}
GROUPADD(9)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 19)) {
  add_inst(b, "branch-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 20)) {
  add_inst(b, "branch");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 21)) {
  add_inst(b, "?branch");
  ip += 2;
  return;
}
GROUPADD(2)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 22)) {
  add_inst(b, "?branch-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
GROUPADD(0)
#ifdef HAS_XCONDS
if (VM_IS_INST(*ip, 23)) {
  add_inst(b, "?dup-?branch");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 24)) {
  add_inst(b, "?dup-0=-?branch");
  ip += 2;
  return;
}
GROUPADD(2)
#endif
if (VM_IS_INST(*ip, 25)) {
  add_inst(b, "(next)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 26)) {
  add_inst(b, "(next)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 27)) {
  add_inst(b, "(loop)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 28)) {
  add_inst(b, "(loop)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 29)) {
  add_inst(b, "(+loop)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 30)) {
  add_inst(b, "(+loop)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
GROUPADD(0)
#ifdef HAS_XCONDS
if (VM_IS_INST(*ip, 31)) {
  add_inst(b, "(-loop)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 32)) {
  add_inst(b, "(-loop)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 33)) {
  add_inst(b, "(/loop)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 34)) {
  add_inst(b, "(/loop)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 35)) {
  add_inst(b, "(s+loop)");
  ip += 2;
  return;
}
GROUPADD(1)
#ifdef HAS_GLOCALS
if (VM_IS_INST(*ip, 36)) {
  add_inst(b, "(s+loop)-lp+!#");
  ip += 3;
  return;
}
GROUPADD(1)
#endif
GROUPADD(0)
#endif
if (VM_IS_INST(*ip, 37)) {
  add_inst(b, "(for)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 38)) {
  add_inst(b, "(do)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 39)) {
  add_inst(b, "(?do)");
  ip += 2;
  return;
}
GROUPADD(3)
#ifdef HAS_XCONDS
if (VM_IS_INST(*ip, 40)) {
  add_inst(b, "(+do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 41)) {
  add_inst(b, "(u+do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 42)) {
  add_inst(b, "(-do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 43)) {
  add_inst(b, "(u-do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 44)) {
  add_inst(b, "(-[do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 45)) {
  add_inst(b, "(u-[do)");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 46)) {
  add_inst(b, "(try)");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 47)) {
  add_inst(b, "uncatch");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 48)) {
  add_inst(b, "fast-throw");
  ip += 1;
  return;
}
GROUPADD(9)
#endif
if (VM_IS_INST(*ip, 49)) {
  add_inst(b, "i");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 50)) {
  add_inst(b, "i'");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 51)) {
  add_inst(b, "j");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 52)) {
  add_inst(b, "k");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 53)) {
  add_inst(b, "bounds");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 54)) {
  add_inst(b, "delta-i");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 55)) {
  add_inst(b, "r'@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 56)) {
  add_inst(b, "rpick#");
  ip += 2;
  goto _endif_;
}
GROUPADD(8)
GROUP( strings, 57)
if (VM_IS_INST(*ip, 57)) {
  add_inst(b, "move");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 58)) {
  add_inst(b, "cmove");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 59)) {
  add_inst(b, "cmove>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 60)) {
  add_inst(b, "fill");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 61)) {
  add_inst(b, "compare");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 62)) {
  add_inst(b, "toupper");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 63)) {
  add_inst(b, "capscompare");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 64)) {
  add_inst(b, "/string");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 65)) {
  add_inst(b, "safe/string");
  ip += 1;
  goto _endif_;
}
GROUPADD(9)
GROUP( arith, 66)
if (VM_IS_INST(*ip, 66)) {
  add_inst(b, "lit");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 67)) {
  add_inst(b, "+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 68)) {
  add_inst(b, "lit+");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 69)) {
  add_inst(b, "under+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 70)) {
  add_inst(b, "-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 71)) {
  add_inst(b, "negate");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 72)) {
  add_inst(b, "1+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 73)) {
  add_inst(b, "1-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 74)) {
  add_inst(b, "max");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 75)) {
  add_inst(b, "min");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 76)) {
  add_inst(b, "abs");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 77)) {
  add_inst(b, "*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 78)) {
  add_inst(b, "/f");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 79)) {
  add_inst(b, "modf");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 80)) {
  add_inst(b, "/modf");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 81)) {
  add_inst(b, "*/modf");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 82)) {
  add_inst(b, "*/f");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 83)) {
  add_inst(b, "/s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 84)) {
  add_inst(b, "mods");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 85)) {
  add_inst(b, "/mods");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 86)) {
  add_inst(b, "*/mods");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 87)) {
  add_inst(b, "*/s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 88)) {
  add_inst(b, "2*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 89)) {
  add_inst(b, "2/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 90)) {
  add_inst(b, "fm/mod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 91)) {
  add_inst(b, "sm/rem");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 92)) {
  add_inst(b, "m*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 93)) {
  add_inst(b, "um*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 94)) {
  add_inst(b, "um/mod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 95)) {
  add_inst(b, "u/-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 96)) {
  add_inst(b, "umod-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 97)) {
  add_inst(b, "u/mod-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 98)) {
  add_inst(b, "/f-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 99)) {
  add_inst(b, "modf-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 100)) {
  add_inst(b, "/modf-stage2m");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 101)) {
  add_inst(b, "m+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 102)) {
  add_inst(b, "d+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 103)) {
  add_inst(b, "d-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 104)) {
  add_inst(b, "dnegate");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 105)) {
  add_inst(b, "d2*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 106)) {
  add_inst(b, "d2/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 107)) {
  add_inst(b, "and");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 108)) {
  add_inst(b, "or");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 109)) {
  add_inst(b, "xor");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 110)) {
  add_inst(b, "invert");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 111)) {
  add_inst(b, "rshift");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 112)) {
  add_inst(b, "lshift");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 113)) {
  add_inst(b, "umax");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 114)) {
  add_inst(b, "umin");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 115)) {
  add_inst(b, "mux");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 116)) {
  add_inst(b, "select");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 117)) {
  add_inst(b, "dlshift");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 118)) {
  add_inst(b, "drshift");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 119)) {
  add_inst(b, "rol");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 120)) {
  add_inst(b, "ror");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 121)) {
  add_inst(b, "wrol");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 122)) {
  add_inst(b, "wror");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 123)) {
  add_inst(b, "lrol");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 124)) {
  add_inst(b, "lror");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 125)) {
  add_inst(b, "drol");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 126)) {
  add_inst(b, "dror");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 127)) {
  add_inst(b, "du/mod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 128)) {
  add_inst(b, "u/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 129)) {
  add_inst(b, "umod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 130)) {
  add_inst(b, "u/mod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 131)) {
  add_inst(b, "u*/mod");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 132)) {
  add_inst(b, "u*/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 133)) {
  add_inst(b, "arshift");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 134)) {
  add_inst(b, "darshift");
  ip += 1;
  goto _endif_;
}
GROUPADD(69)
GROUP( compare, 135)
if (VM_IS_INST(*ip, 135)) {
  add_inst(b, "0=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 136)) {
  add_inst(b, "0<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 137)) {
  add_inst(b, "0<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 138)) {
  add_inst(b, "0>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 139)) {
  add_inst(b, "0<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 140)) {
  add_inst(b, "0>=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 141)) {
  add_inst(b, "=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 142)) {
  add_inst(b, "<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 143)) {
  add_inst(b, "<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 144)) {
  add_inst(b, ">");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 145)) {
  add_inst(b, "<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 146)) {
  add_inst(b, ">=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 147)) {
  add_inst(b, "u=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 148)) {
  add_inst(b, "u<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 149)) {
  add_inst(b, "u<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 150)) {
  add_inst(b, "u>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 151)) {
  add_inst(b, "u<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 152)) {
  add_inst(b, "u>=");
  ip += 1;
  goto _endif_;
}
GROUPADD(18)
#ifdef HAS_DCOMPS
if (VM_IS_INST(*ip, 153)) {
  add_inst(b, "d=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 154)) {
  add_inst(b, "d<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 155)) {
  add_inst(b, "d<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 156)) {
  add_inst(b, "d>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 157)) {
  add_inst(b, "d<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 158)) {
  add_inst(b, "d>=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 159)) {
  add_inst(b, "d0=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 160)) {
  add_inst(b, "d0<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 161)) {
  add_inst(b, "d0<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 162)) {
  add_inst(b, "d0>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 163)) {
  add_inst(b, "d0<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 164)) {
  add_inst(b, "d0>=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 165)) {
  add_inst(b, "du=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 166)) {
  add_inst(b, "du<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 167)) {
  add_inst(b, "du<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 168)) {
  add_inst(b, "du>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 169)) {
  add_inst(b, "du<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 170)) {
  add_inst(b, "du>=");
  ip += 1;
  goto _endif_;
}
GROUPADD(18)
#endif
if (VM_IS_INST(*ip, 171)) {
  add_inst(b, "within");
  ip += 1;
  goto _endif_;
}
GROUPADD(1)
GROUP( stack, 172)
if (VM_IS_INST(*ip, 172)) {
  add_inst(b, "up!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 173)) {
  add_inst(b, "sp@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 174)) {
  add_inst(b, "sp!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 175)) {
  add_inst(b, "rp@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 176)) {
  add_inst(b, "rp!");
  ip += 1;
  goto _endif_;
}
GROUPADD(5)
#ifdef HAS_FLOATING
if (VM_IS_INST(*ip, 177)) {
  add_inst(b, "fp@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 178)) {
  add_inst(b, "fp!");
  ip += 1;
  goto _endif_;
}
GROUPADD(2)
#endif
if (VM_IS_INST(*ip, 179)) {
  add_inst(b, ">r");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 180)) {
  add_inst(b, "r>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 181)) {
  add_inst(b, "rdrop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 182)) {
  add_inst(b, "2>r");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 183)) {
  add_inst(b, "2r>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 184)) {
  add_inst(b, "2r@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 185)) {
  add_inst(b, "2rdrop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 186)) {
  add_inst(b, "f>r");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 187)) {
  add_inst(b, "fr>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 188)) {
  add_inst(b, "fr@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 189)) {
  add_inst(b, "over");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 190)) {
  add_inst(b, "drop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 191)) {
  add_inst(b, "swap");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 192)) {
  add_inst(b, "dup");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 193)) {
  add_inst(b, "rot");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 194)) {
  add_inst(b, "-rot");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 195)) {
  add_inst(b, "nip");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 196)) {
  add_inst(b, "tuck");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 197)) {
  add_inst(b, "?dup");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 198)) {
  add_inst(b, "pick");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 199)) {
  add_inst(b, "third");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 200)) {
  add_inst(b, "fourth");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 201)) {
  add_inst(b, "2drop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 202)) {
  add_inst(b, "2dup");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 203)) {
  add_inst(b, "2over");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 204)) {
  add_inst(b, "2swap");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 205)) {
  add_inst(b, "2rot");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 206)) {
  add_inst(b, "2nip");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 207)) {
  add_inst(b, "2tuck");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 208)) {
  add_inst(b, "sps@");
  ip += 1;
  goto _endif_;
}
GROUPADD(30)
GROUP( memory, 209)
if (VM_IS_INST(*ip, 209)) {
  add_inst(b, "@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 210)) {
  add_inst(b, "lit@");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 211)) {
  add_inst(b, "!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 212)) {
  add_inst(b, "+!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 213)) {
  add_inst(b, "c@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 214)) {
  add_inst(b, "c!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 215)) {
  add_inst(b, "2!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 216)) {
  add_inst(b, "2@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 217)) {
  add_inst(b, "cell+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 218)) {
  add_inst(b, "cells");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 219)) {
  add_inst(b, "char+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 220)) {
  add_inst(b, "count");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 221)) {
  add_inst(b, "cell/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 222)) {
  add_inst(b, "cell-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 223)) {
  add_inst(b, "inc#");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 224)) {
  add_inst(b, "th");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 225)) {
  add_inst(b, "th@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 226)) {
  add_inst(b, "th!");
  ip += 1;
  goto _endif_;
}
GROUPADD(18)
GROUP( compiler, 227)
GROUPADD(0)
#ifdef HAS_F83HEADERSTRING
if (VM_IS_INST(*ip, 227)) {
  add_inst(b, "(f83find)");
  ip += 1;
  goto _endif_;
}
GROUPADD(1)
#else /* 228 */
if (VM_IS_INST(*ip, 228)) {
  add_inst(b, "(listlfind)");
  ip += 1;
  goto _endif_;
}
GROUPADD(1)
#ifdef HAS_HASH
if (VM_IS_INST(*ip, 229)) {
  add_inst(b, "(hashlfind)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 230)) {
  add_inst(b, "(tablelfind)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 231)) {
  add_inst(b, "(hashkey1)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 232)) {
  add_inst(b, "(hashkey2)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 233)) {
  add_inst(b, "hashkey2");
  ip += 1;
  goto _endif_;
}
GROUPADD(5)
#endif
GROUPADD(0)
#endif
if (VM_IS_INST(*ip, 234)) {
  add_inst(b, "(parse-white)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 235)) {
  add_inst(b, "scan");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 236)) {
  add_inst(b, "skip");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 237)) {
  add_inst(b, "aligned");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 238)) {
  add_inst(b, "faligned");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 239)) {
  add_inst(b, "threading-method");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 240)) {
  add_inst(b, "debugging-method");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 241)) {
  add_inst(b, "die-on-signal");
  ip += 1;
  goto _endif_;
}
GROUPADD(8)
GROUP( hostos, 242)
if (VM_IS_INST(*ip, 242)) {
  add_inst(b, "(key-file)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 243)) {
  add_inst(b, "key?-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 244)) {
  add_inst(b, "stdin");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 245)) {
  add_inst(b, "stdout");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 246)) {
  add_inst(b, "stderr");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 247)) {
  add_inst(b, "term-prep?");
  ip += 1;
  goto _endif_;
}
GROUPADD(6)
#ifdef HAS_OS
if (VM_IS_INST(*ip, 248)) {
  add_inst(b, "(form)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 249)) {
  add_inst(b, "isatty");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 250)) {
  add_inst(b, "isfg");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 251)) {
  add_inst(b, "wcwidth");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 252)) {
  add_inst(b, "flush-icache");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 253)) {
  add_inst(b, "(bye)");
  ip += 1;
  return;
}
if (VM_IS_INST(*ip, 254)) {
  add_inst(b, "(system)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 255)) {
  add_inst(b, "getenv");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 256)) {
  add_inst(b, "open-pipe");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 257)) {
  add_inst(b, "close-pipe");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 258)) {
  add_inst(b, ">time&date&tz");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 259)) {
  add_inst(b, "(ms)");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 260)) {
  add_inst(b, "heap-allocate");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 261)) {
  add_inst(b, "heap-free");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 262)) {
  add_inst(b, "heap-resize");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 263)) {
  add_inst(b, "strerror");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 264)) {
  add_inst(b, "strsignal");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 265)) {
  add_inst(b, "call-c");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 266)) {
  add_inst(b, "call-c#");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 267)) {
  add_inst(b, "call-c@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 268)) {
  add_inst(b, "gforth-pointers");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 269)) {
  add_inst(b, "winch?");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 270)) {
  add_inst(b, "alloc-mmap");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 271)) {
  add_inst(b, "pagesize");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 272)) {
  add_inst(b, "guardpage");
  ip += 1;
  goto _endif_;
}
GROUPADD(25)
#endif
GROUPADD(0)
#ifdef HAS_FILE
if (VM_IS_INST(*ip, 273)) {
  add_inst(b, "close-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 274)) {
  add_inst(b, "open-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 275)) {
  add_inst(b, "create-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 276)) {
  add_inst(b, "delete-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 277)) {
  add_inst(b, "rename-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 278)) {
  add_inst(b, "file-position");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 279)) {
  add_inst(b, "reposition-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 280)) {
  add_inst(b, "file-size");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 281)) {
  add_inst(b, "resize-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 282)) {
  add_inst(b, "read-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 283)) {
  add_inst(b, "(read-line)");
  ip += 1;
  goto _endif_;
}
GROUPADD(11)
#endif
if (VM_IS_INST(*ip, 284)) {
  add_inst(b, "write-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 285)) {
  add_inst(b, "emit-file");
  ip += 1;
  goto _endif_;
}
GROUPADD(2)
#ifdef HAS_FILE
if (VM_IS_INST(*ip, 286)) {
  add_inst(b, "flush-file");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 287)) {
  add_inst(b, "file-status");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 288)) {
  add_inst(b, "file-eof?");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 289)) {
  add_inst(b, "open-dir");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 290)) {
  add_inst(b, "read-dir");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 291)) {
  add_inst(b, "close-dir");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 292)) {
  add_inst(b, "filename-match");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 293)) {
  add_inst(b, "set-dir");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 294)) {
  add_inst(b, "get-dir");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 295)) {
  add_inst(b, "=mkdir");
  ip += 1;
  goto _endif_;
}
GROUPADD(10)
#endif
if (VM_IS_INST(*ip, 296)) {
  add_inst(b, "newline");
  ip += 1;
  goto _endif_;
}
GROUPADD(1)
#ifdef HAS_OS
if (VM_IS_INST(*ip, 297)) {
  add_inst(b, "utime");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 298)) {
  add_inst(b, "cputime");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 299)) {
  add_inst(b, "ntime");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 300)) {
  add_inst(b, "(ns)");
  ip += 1;
  goto _endif_;
}
GROUPADD(4)
#endif
GROUPADD(0)
#ifdef HAS_FLOATING
GROUPADD(0)
GROUP( floating, 301)
if (VM_IS_INST(*ip, 301)) {
  add_inst(b, "f=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 302)) {
  add_inst(b, "f<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 303)) {
  add_inst(b, "f<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 304)) {
  add_inst(b, "f>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 305)) {
  add_inst(b, "f<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 306)) {
  add_inst(b, "f>=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 307)) {
  add_inst(b, "f0=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 308)) {
  add_inst(b, "f0<>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 309)) {
  add_inst(b, "f0<");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 310)) {
  add_inst(b, "f0>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 311)) {
  add_inst(b, "f0<=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 312)) {
  add_inst(b, "f0>=");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 313)) {
  add_inst(b, "s>f");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 314)) {
  add_inst(b, "d>f");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 315)) {
  add_inst(b, "f>d");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 316)) {
  add_inst(b, "f>s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 317)) {
  add_inst(b, "f!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 318)) {
  add_inst(b, "f@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 319)) {
  add_inst(b, "df@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 320)) {
  add_inst(b, "df!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 321)) {
  add_inst(b, "sf@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 322)) {
  add_inst(b, "sf!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 323)) {
  add_inst(b, "f+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 324)) {
  add_inst(b, "f-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 325)) {
  add_inst(b, "f*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 326)) {
  add_inst(b, "f*+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 327)) {
  add_inst(b, "f/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 328)) {
  add_inst(b, "f**");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 329)) {
  add_inst(b, "fm*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 330)) {
  add_inst(b, "fm/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 331)) {
  add_inst(b, "fm*/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 332)) {
  add_inst(b, "f**2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 333)) {
  add_inst(b, "fnegate");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 334)) {
  add_inst(b, "fdrop");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 335)) {
  add_inst(b, "fdup");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 336)) {
  add_inst(b, "fswap");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 337)) {
  add_inst(b, "fover");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 338)) {
  add_inst(b, "frot");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 339)) {
  add_inst(b, "fnip");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 340)) {
  add_inst(b, "ftuck");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 341)) {
  add_inst(b, "float+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 342)) {
  add_inst(b, "floats");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 343)) {
  add_inst(b, "floor");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 344)) {
  add_inst(b, "fround");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 345)) {
  add_inst(b, "fmax");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 346)) {
  add_inst(b, "fmin");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 347)) {
  add_inst(b, "represent");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 348)) {
  add_inst(b, ">float");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 349)) {
  add_inst(b, "fabs");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 350)) {
  add_inst(b, "facos");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 351)) {
  add_inst(b, "fasin");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 352)) {
  add_inst(b, "fatan");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 353)) {
  add_inst(b, "fatan2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 354)) {
  add_inst(b, "fcos");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 355)) {
  add_inst(b, "fexp");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 356)) {
  add_inst(b, "fexpm1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 357)) {
  add_inst(b, "fln");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 358)) {
  add_inst(b, "flnp1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 359)) {
  add_inst(b, "flog");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 360)) {
  add_inst(b, "falog");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 361)) {
  add_inst(b, "fsin");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 362)) {
  add_inst(b, "fsincos");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 363)) {
  add_inst(b, "fsqrt");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 364)) {
  add_inst(b, "ftan");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 365)) {
  add_inst(b, "fsinh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 366)) {
  add_inst(b, "fcosh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 367)) {
  add_inst(b, "ftanh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 368)) {
  add_inst(b, "fasinh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 369)) {
  add_inst(b, "facosh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 370)) {
  add_inst(b, "fatanh");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 371)) {
  add_inst(b, "sfloats");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 372)) {
  add_inst(b, "dfloats");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 373)) {
  add_inst(b, "sfaligned");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 374)) {
  add_inst(b, "dfaligned");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 375)) {
  add_inst(b, "v*");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 376)) {
  add_inst(b, "faxpy");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 377)) {
  add_inst(b, ">float1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 378)) {
  add_inst(b, "float/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 379)) {
  add_inst(b, "dfloat/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 380)) {
  add_inst(b, "sfloat/");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 381)) {
  add_inst(b, "f-rot");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 382)) {
  add_inst(b, "flit");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 383)) {
  add_inst(b, "flit0");
  ip += 3;
  goto _endif_;
}
if (VM_IS_INST(*ip, 384)) {
  add_inst(b, "flit1");
  ip += 4;
  goto _endif_;
}
GROUPADD(84)
#endif
GROUPADD(0)
#ifdef HAS_GLOCALS
GROUPADD(0)
GROUP( locals, 385)
if (VM_IS_INST(*ip, 385)) {
  add_inst(b, "@localn");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 386)) {
  add_inst(b, "@local0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 387)) {
  add_inst(b, "@local1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 388)) {
  add_inst(b, "@local2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 389)) {
  add_inst(b, "@local3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 390)) {
  add_inst(b, "@local4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 391)) {
  add_inst(b, "@local5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 392)) {
  add_inst(b, "@local6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 393)) {
  add_inst(b, "@local7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 394)) {
  add_inst(b, "!localn");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 395)) {
  add_inst(b, "!local0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 396)) {
  add_inst(b, "!local1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 397)) {
  add_inst(b, "!local2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 398)) {
  add_inst(b, "!local3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 399)) {
  add_inst(b, "!local4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 400)) {
  add_inst(b, "!local5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 401)) {
  add_inst(b, "!local6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 402)) {
  add_inst(b, "!local7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 403)) {
  add_inst(b, "+!localn");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 404)) {
  add_inst(b, "lp+n");
  ip += 1;
  goto _endif_;
}
GROUPADD(20)
#ifdef HAS_FLOATING
if (VM_IS_INST(*ip, 405)) {
  add_inst(b, "f@localn");
  ip += 1;
  goto _endif_;
}
GROUPADD(1)
#endif
if (VM_IS_INST(*ip, 406)) {
  add_inst(b, "lp@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 407)) {
  add_inst(b, "lp+!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 408)) {
  add_inst(b, "lp-");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 409)) {
  add_inst(b, "lp+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 410)) {
  add_inst(b, "lp+2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 411)) {
  add_inst(b, "lp!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 412)) {
  add_inst(b, ">l");
  ip += 1;
  goto _endif_;
}
GROUPADD(7)
#ifdef HAS_FLOATING
if (VM_IS_INST(*ip, 413)) {
  add_inst(b, "f>l");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 414)) {
  add_inst(b, "fpick");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 415)) {
  add_inst(b, "fthird");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 416)) {
  add_inst(b, "ffourth");
  ip += 1;
  goto _endif_;
}
GROUPADD(4)
#endif
GROUPADD(0)
#endif
GROUPADD(0)
#ifdef HAS_OS
GROUPADD(0)
GROUP( syslib, 417)
if (VM_IS_INST(*ip, 417)) {
  add_inst(b, "open-lib");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 418)) {
  add_inst(b, "open-lib2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 419)) {
  add_inst(b, "lib-sym");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 420)) {
  add_inst(b, "lib-sym2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 421)) {
  add_inst(b, "wcall");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 422)) {
  add_inst(b, "w@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 423)) {
  add_inst(b, "w!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 424)) {
  add_inst(b, "l@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 425)) {
  add_inst(b, "l!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 426)) {
  add_inst(b, "lib-error");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 427)) {
  add_inst(b, "close-lib");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 428)) {
  add_inst(b, "close-lib2");
  ip += 1;
  goto _endif_;
}
GROUPADD(12)
#endif
GROUPADD(0)
GROUP( 64bit, 429)
GROUPADD(0)
#ifdef HAS_64BIT
if (VM_IS_INST(*ip, 429)) {
  add_inst(b, "x!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 430)) {
  add_inst(b, "x@");
  ip += 1;
  goto _endif_;
}
GROUPADD(2)
#endif
GROUPADD(0)
GROUP( memory, 431)
if (VM_IS_INST(*ip, 431)) {
  add_inst(b, "xd!");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 432)) {
  add_inst(b, "xd@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 433)) {
  add_inst(b, "w><");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 434)) {
  add_inst(b, "l><");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 435)) {
  add_inst(b, "x><");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 436)) {
  add_inst(b, "xd><");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 437)) {
  add_inst(b, "c>s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 438)) {
  add_inst(b, "w>s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 439)) {
  add_inst(b, "l>s");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 440)) {
  add_inst(b, ">pow2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 441)) {
  add_inst(b, "log2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 442)) {
  add_inst(b, "u8@+?");
  ip += 1;
  goto _endif_;
}
GROUPADD(12)
GROUP( atomic, 443)
if (VM_IS_INST(*ip, 443)) {
  add_inst(b, "atomic!@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 444)) {
  add_inst(b, "atomic+!@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 445)) {
  add_inst(b, "atomic?!@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 446)) {
  add_inst(b, "barrier");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 447)) {
  add_inst(b, "!@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 448)) {
  add_inst(b, "+!@");
  ip += 1;
  goto _endif_;
}
GROUPADD(6)
GROUP( peephole, 449)
GROUPADD(0)
#ifdef HAS_PEEPHOLE
if (VM_IS_INST(*ip, 449)) {
  add_inst(b, "forget-dyncode3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 450)) {
  add_inst(b, "decompile-prim3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 451)) {
  add_inst(b, "@decompile-prim");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 452)) {
  add_inst(b, "tag-offsets");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 453)) {
  add_inst(b, "compile-prims");
  ip += 1;
  goto _endif_;
}
GROUPADD(5)
#endif
GROUPADD(0)
GROUP( primitive_centric, 454)
if (VM_IS_INST(*ip, 454)) {
  add_inst(b, "abi-call");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 455)) {
  add_inst(b, ";abi-code-exec");
  ip += 2;
  goto _endif_;
}
if (VM_IS_INST(*ip, 456)) {
  add_inst(b, "lit-execute");
  ip += 2;
  return;
}
GROUPADD(3)
GROUP( object_pointer, 457)
GROUPADD(0)
#ifdef HAS_OBJECTS
if (VM_IS_INST(*ip, 457)) {
  add_inst(b, ">o");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 458)) {
  add_inst(b, "o>");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 459)) {
  add_inst(b, "o#exec");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 460)) {
  add_inst(b, "x#exec");
  ip += 2;
  return;
}
if (VM_IS_INST(*ip, 461)) {
  add_inst(b, "u#exec");
  ip += 3;
  return;
}
if (VM_IS_INST(*ip, 462)) {
  add_inst(b, "u#+");
  ip += 3;
  goto _endif_;
}
if (VM_IS_INST(*ip, 463)) {
  add_inst(b, "up@");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 464)) {
  add_inst(b, "o");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 465)) {
  add_inst(b, "o+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 466)) {
  add_inst(b, "!o+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 467)) {
  add_inst(b, "@o+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 468)) {
  add_inst(b, "sf!o+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 469)) {
  add_inst(b, "sf@o+");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 470)) {
  add_inst(b, "o0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 471)) {
  add_inst(b, "o1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 472)) {
  add_inst(b, "o2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 473)) {
  add_inst(b, "o3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 474)) {
  add_inst(b, "o4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 475)) {
  add_inst(b, "o5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 476)) {
  add_inst(b, "o6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 477)) {
  add_inst(b, "o7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 478)) {
  add_inst(b, "o8");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 479)) {
  add_inst(b, "o9");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 480)) {
  add_inst(b, "o10");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 481)) {
  add_inst(b, "o11");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 482)) {
  add_inst(b, "o12");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 483)) {
  add_inst(b, "o13");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 484)) {
  add_inst(b, "o14");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 485)) {
  add_inst(b, "o15");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 486)) {
  add_inst(b, "o16");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 487)) {
  add_inst(b, "o17");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 488)) {
  add_inst(b, "o18");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 489)) {
  add_inst(b, "o19");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 490)) {
  add_inst(b, "o20");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 491)) {
  add_inst(b, "o21");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 492)) {
  add_inst(b, "o22");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 493)) {
  add_inst(b, "o23");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 494)) {
  add_inst(b, "o24");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 495)) {
  add_inst(b, "o25");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 496)) {
  add_inst(b, "o26");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 497)) {
  add_inst(b, "o27");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 498)) {
  add_inst(b, "o28");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 499)) {
  add_inst(b, "o29");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 500)) {
  add_inst(b, "o30");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 501)) {
  add_inst(b, "o31");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 502)) {
  add_inst(b, "!o0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 503)) {
  add_inst(b, "!o1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 504)) {
  add_inst(b, "!o2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 505)) {
  add_inst(b, "!o3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 506)) {
  add_inst(b, "!o4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 507)) {
  add_inst(b, "!o5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 508)) {
  add_inst(b, "!o6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 509)) {
  add_inst(b, "!o7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 510)) {
  add_inst(b, "!o8");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 511)) {
  add_inst(b, "!o9");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 512)) {
  add_inst(b, "!o10");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 513)) {
  add_inst(b, "!o11");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 514)) {
  add_inst(b, "!o12");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 515)) {
  add_inst(b, "!o13");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 516)) {
  add_inst(b, "!o14");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 517)) {
  add_inst(b, "!o15");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 518)) {
  add_inst(b, "@o0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 519)) {
  add_inst(b, "@o1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 520)) {
  add_inst(b, "@o2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 521)) {
  add_inst(b, "@o3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 522)) {
  add_inst(b, "@o4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 523)) {
  add_inst(b, "@o5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 524)) {
  add_inst(b, "@o6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 525)) {
  add_inst(b, "@o7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 526)) {
  add_inst(b, "@o8");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 527)) {
  add_inst(b, "@o9");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 528)) {
  add_inst(b, "@o10");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 529)) {
  add_inst(b, "@o11");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 530)) {
  add_inst(b, "@o12");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 531)) {
  add_inst(b, "@o13");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 532)) {
  add_inst(b, "@o14");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 533)) {
  add_inst(b, "@o15");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 534)) {
  add_inst(b, "sf!o0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 535)) {
  add_inst(b, "sf!o1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 536)) {
  add_inst(b, "sf!o2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 537)) {
  add_inst(b, "sf!o3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 538)) {
  add_inst(b, "sf!o4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 539)) {
  add_inst(b, "sf!o5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 540)) {
  add_inst(b, "sf!o6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 541)) {
  add_inst(b, "sf!o7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 542)) {
  add_inst(b, "sf!o8");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 543)) {
  add_inst(b, "sf!o9");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 544)) {
  add_inst(b, "sf!o10");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 545)) {
  add_inst(b, "sf!o11");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 546)) {
  add_inst(b, "sf!o12");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 547)) {
  add_inst(b, "sf!o13");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 548)) {
  add_inst(b, "sf!o14");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 549)) {
  add_inst(b, "sf!o15");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 550)) {
  add_inst(b, "sf!o16");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 551)) {
  add_inst(b, "sf!o17");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 552)) {
  add_inst(b, "sf!o18");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 553)) {
  add_inst(b, "sf!o19");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 554)) {
  add_inst(b, "sf!o20");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 555)) {
  add_inst(b, "sf!o21");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 556)) {
  add_inst(b, "sf!o22");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 557)) {
  add_inst(b, "sf!o23");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 558)) {
  add_inst(b, "sf!o24");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 559)) {
  add_inst(b, "sf!o25");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 560)) {
  add_inst(b, "sf!o26");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 561)) {
  add_inst(b, "sf!o27");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 562)) {
  add_inst(b, "sf!o28");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 563)) {
  add_inst(b, "sf!o29");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 564)) {
  add_inst(b, "sf!o30");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 565)) {
  add_inst(b, "sf!o31");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 566)) {
  add_inst(b, "sf@o0");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 567)) {
  add_inst(b, "sf@o1");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 568)) {
  add_inst(b, "sf@o2");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 569)) {
  add_inst(b, "sf@o3");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 570)) {
  add_inst(b, "sf@o4");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 571)) {
  add_inst(b, "sf@o5");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 572)) {
  add_inst(b, "sf@o6");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 573)) {
  add_inst(b, "sf@o7");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 574)) {
  add_inst(b, "sf@o8");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 575)) {
  add_inst(b, "sf@o9");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 576)) {
  add_inst(b, "sf@o10");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 577)) {
  add_inst(b, "sf@o11");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 578)) {
  add_inst(b, "sf@o12");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 579)) {
  add_inst(b, "sf@o13");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 580)) {
  add_inst(b, "sf@o14");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 581)) {
  add_inst(b, "sf@o15");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 582)) {
  add_inst(b, "sf@o16");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 583)) {
  add_inst(b, "sf@o17");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 584)) {
  add_inst(b, "sf@o18");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 585)) {
  add_inst(b, "sf@o19");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 586)) {
  add_inst(b, "sf@o20");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 587)) {
  add_inst(b, "sf@o21");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 588)) {
  add_inst(b, "sf@o22");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 589)) {
  add_inst(b, "sf@o23");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 590)) {
  add_inst(b, "sf@o24");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 591)) {
  add_inst(b, "sf@o25");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 592)) {
  add_inst(b, "sf@o26");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 593)) {
  add_inst(b, "sf@o27");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 594)) {
  add_inst(b, "sf@o28");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 595)) {
  add_inst(b, "sf@o29");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 596)) {
  add_inst(b, "sf@o30");
  ip += 1;
  goto _endif_;
}
if (VM_IS_INST(*ip, 597)) {
  add_inst(b, "sf@o31");
  ip += 1;
  goto _endif_;
}
GROUPADD(141)
#endif
GROUPADD(0)
GROUP( static_super, 598)
GROUPADD(0)
GROUP( end, 598)
