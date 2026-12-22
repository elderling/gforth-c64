\ FACILITY.FS  AT-XY KEY? MS for the C64

\ Loaded from disk on the C64:  include facility
\ Not cross-compiled, to save image space.

\ The screen is 40 columns by 25 rows, 0 0 at the
\ top left. The cursor is moved with the KERNAL's
\ own cursor keys: home (19), then down (17) and
\ right (29).
\ After an odd number of " the KERNAL is in "quote
\ mode" and would print these as symbols. The flag
\ for that is at 212; clearing it ends the mode.
: at-xy ( u1 u2 -- )  \ column row
  0 #212 c!  #19 raw-emit
  0 ?do  #17 raw-emit  loop
  0 ?do  #29 raw-emit  loop ;

\ 198 is the KERNAL's count of typed keys that
\ are waiting to be read.
: key? ( -- flag )
  #198 c@ 0<> ;

\ MS uses the two timers of CIA chip 2, which only
\ the RS-232 routines use otherwise. Timer A runs
\ out once each millisecond; timer B counts those,
\ u of them, and then stops itself. So the time
\ does not depend on how fast Forth runs.
\ $DD04 A count   $DD0E A control
\ $DD06 B count   $DD0F B control
\ The clock differs between PAL and NTSC machines;
\ the KERNAL notes which at 678 (1 = PAL).
: ms ( u -- )
  ?dup 0= if exit then
  0 $DD0E c!                  \ stop A
  1- $DD06 !                  \ B: u times
  #678 c@ if  #985  else  #1022  then  $DD04 !
  $59 $DD0F c!                \ B: count A, once
  $11 $DD0E c!                \ A: start
  begin  $DD0F c@ 1 and 0=  until
  0 $DD0E c! ;
