Build the kernel on the C64
(needs a 1581 and a 512 KB REU)

1. Load the compiler:
     include setup

2. Compile the kernel into the REU.
   Takes about 14 minutes (10 with
   JiffyDOS) and prints nothing:
     build

3. Save it to this disk as "out":
     torg @ tp @ torg @ - s" out" tsave

Do step 3 before any reset.
