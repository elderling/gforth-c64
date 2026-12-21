# Deferred: not current goals

Kept only so they are not forgotten. Do not plan or work on these,
or read this file, unless the user asks.

## VICE setup for other contributors

Testing uses a locally patched headless VICE 3.10 (terminal
monitor, Ctrl-C break-in). A newer 3.10 pull still lacks it
(checked 2026-12-21). Others cannot easily reproduce this setup;
address it before asking them to contribute.

- Source: `~/src/vice-3.10`, the only copy of the patch
- Patched: `arch/headless/uimon.c`, `console.c`,
  `arch/shared/console_unix.c` (originals saved as `.orig`)
- Build: `~/vice-headless-build`, `make && make install`
