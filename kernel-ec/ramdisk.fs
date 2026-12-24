\ RAMDISK.FS  A RAM disk in the REU

\ include ramdisk
\ Then names starting r: are on the RAM disk. It
\ includes FILE and REUALLOC itself, so do not
\ include those too. It nests three deep, the limit,
\ so load it from the keyboard.

\ The files survive a reset (include ramdisk again),
\ not power off.

include file
include reualloc

\ 64 units of the REU, claimed by name. The size
\ cannot be changed once claimed.
#64 s" ramdisk" region
\ A transfer wraps at the end of a 512 KB segment.
: ?rd-fits ( unit -- unit )
  dup #511 and #448 u> abort" ramdisk crosses 512 KB" ;
?rd-fits unit>reu
create rd-base 2 cells allot
rd-base cell+ !  rd-base !

: rd-addr ( off -- ud-reu )
  0 rd-base @ rd-base cell+ @ d+ ;
: rd-fetch ( c-addr off u -- )  >r rd-addr r> reu-fetch ;
: rd-stash ( c-addr off u -- )  >r rd-addr r> reu-stash ;

include ramfs

$FFFF rd-open
