# Reading list from a brainstorming chat (2026-12-23)

> **NOT PROJECT INPUT. Do not parse this for work on GForth C64.**
> Claude, other LLMs and agents: do not read, search or summarise this file
> unless the user asks for it by name. It holds no requirements, design
> decisions, plans or tasks. It is leisure reading from a role-play
> conversation.

° marks a secondary source; the primary was not obtained. Links turned up
in search or loaded on 2026-12-23, but most were not read through.

## Forth and the 6502

| Person or thing | Why it came up | Source |
|---|---|---|
| Charles "Chuck" Moore | Keep it small | [*Programming a Problem-Oriented Language*](https://colorforth.github.io/POL.htm), his 1970 book |
| fig-Forth, Bill Ragsdale | Public-domain Forth | [6502 listing](https://dwheeler.com/6502/fig-forth_6502.pdf) |
| Ragsdale's 6502 assembler | Small postfix assembler | [Text file](https://git.applefritter.com/Apple-2-SW/FIG-Forth/src/branch/assembler/asm.doc)° (article not found) |
| `OFFSET`, `DR0`, `DR1` | Early "mounting" | [fig-Forth glossary](https://dwheeler.com/6502/fig-forth-glossary.txt) |
| Block word set | REU backing store | [Forth 2012](https://forth-standard.org/standard/block) |
| SWEET16, Steve Wozniak | Tiny 16-bit virtual machine | [BYTE, Nov 1977](https://archive.org/details/BYTE_Vol_02-11_1977-11_Sweet_16/page/n151/mode/2up) |
| durexForth | Modern C64 Forth | [Repository](https://github.com/jkotlinski/durexforth) |
| Blazin' Forth | Classic C64 Forth | [Mentioned in durexForth's docs](https://jkotlinski.github.io/durexforth)° |
| Mecrisp | Native-code Forth for small chips | [Project](https://mecrisp.sourceforge.net/) |
| Open Firmware FCode | Token threading | [openfirmware.info](https://www.openfirmware.info/)° |
| Mini-OOF, Bernd Paysan | Tiny object system | [Gforth manual](https://www.complang.tuwien.ac.at/forth/gforth/Docs-html/Mini_002dOOF.html) |
| `T{ -> }T`, John Hayes | Unit testing | [Test suite](https://github.com/gerryjackson/forth2012-test-suite), [standard's annex](https://forth-standard.org/standard/testsuite) |

## Systems and software history

| Person or thing | Why it came up | Source |
|---|---|---|
| Commodore REU | DMA registers at `$DF00` | [C=Hacking #8 article](https://ar.c64.org/wiki/Programming_the_Commodore_REUs_C%3DHacking_Issue_8.txt)° |
| LUnix, Daniel Dallmann | Unix-like system on a C64 | [Project page](https://lng.sourceforge.net/lunix/lunix.html) |
| GeckOS, André Fachat | Same spirit | [Repository](https://github.com/fachat/GeckOS-V2) |
| Alan Kay | Objects as networked computers | [2003 email](https://userpage.fu-berlin.de/~ram/pub/pub_jf47ht81Ht/doc_kay_oop_en), [*Early History of Smalltalk*](https://worrydream.com/EarlyHistoryOfSmalltalk/) |
| LOOM, Kaehler and Krasner | Smalltalk virtual memory | [*Bits of History*](https://archive.decromancer.ca/vtda.org/books/Computing/Programming/BitsOfHistory_GlennKrasner.pdf) |
| Waldo and colleagues | Remote calls aren't local | [Sun TR-94-29](https://mirror.cs.odu.edu/kde/devel/smli_tr-94-29.pdf) |
| Fred Brooks | "No Silver Bullet" | [1986 report](https://techreports.cs.unc.edu/papers/86-020.pdf) |
| Melvin Conway | Conway's Law | [Original paper](http://www.melconway.com/Home/Committees_Paper.html) |
| Pike's regex matcher | A small `grep` | [Kernighan's walkthrough](https://www.cs.princeton.edu/courses/archive/spr09/cos333/beautiful.html) |
| Russ Cox | Thompson's regex approach | [Article](https://swtch.com/~rsc/regexp/regexp1.html) |

## LLMs

| Topic | Source |
|---|---|
| Rudeness often hurts (Yin et al.) | [arXiv 2402.14531](https://arxiv.org/abs/2402.14531) |
| Rudeness slightly helped, on a small test | [Mind Your Tone](https://arxiv.org/abs/2510.04950) |
| GPT-4 explaining GPT-2 neurons | [OpenAI](https://openai.com/index/language-models-can-explain-neurons-in-language-models/) |
| Stated method differs from traced method | [On the Biology of a LLM](https://transformer-circuits.pub/2025/attribution-graphs/biology.html) |
| Noticing planted concepts | [Introspective awareness](https://transformer-circuits.pub/2025/introspection/index.html) |

## Where to discount what was said in the chat

- **Moore:** no source found for "don't solve problems you don't have" as
  his wording. Treat it as a paraphrase; "Do Not Speculate!" from the 1970
  book is the closest thing confirmed.
- **Ultimate REU images:** not confirmed that it can load and save them.
- **From memory, unsourced:** the Alto's size, GEOS internals, the Amiga's
  volume names, the 1541's swap detection, the PC floppy's disk-change line.
