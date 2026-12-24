#!/usr/bin/env python3
"""Charge a load's cycles to Forth words, from a mos-sim trace.

    python3 test/sim/prof.py kernel-ec/string.fs [-n 25]

Only the time inside the include is counted. For each colon word:
  self   its own threaded steps: the primitives it runs, not the
         colon words it calls
  total  self plus everything it calls
Words the loaded file defines itself show as $xxxx.

How it works: NEXT ends in a JMP (W) at $0005, so each trace line at
that address names the word being run. A colon word's frame lasts
while the 6502 stack is at least as deep as at its first step, which
also copes with EXIT tricks and THROW. The trace has no cycle counts,
so they come from the opcode table below; page-crossing penalties are
not known, and the printed total is checked against mos-sim's.
"""
import collections
import os
import subprocess
import sys
import tempfile

import sim

HZ = 985248
ROW1 = "2 5 0 8 4 4 6 6 2 4 2 7 4 4 7 7"
CYCLES = [int(c) for row in (
    "7 6 0 8 3 3 5 5 3 2 2 2 4 4 6 6", ROW1,
    "6 6 0 8 3 3 5 5 4 2 2 2 4 4 6 6", ROW1,
    "6 6 0 8 3 3 5 5 3 2 2 2 3 4 6 6", ROW1,
    "6 6 0 8 3 3 5 5 4 2 2 2 5 4 6 6", ROW1,
    "2 6 2 6 3 3 3 3 2 2 2 2 4 4 4 4",
    "2 6 0 6 4 4 4 4 2 5 2 5 5 5 5 5",
    "2 6 2 6 3 3 3 3 2 2 2 2 4 4 4 4",
    "2 5 0 5 4 4 4 4 2 4 2 4 4 4 4 4",
    "2 6 2 8 3 3 5 5 2 2 2 2 4 4 6 6", ROW1,
    "2 6 2 8 3 3 5 5 2 2 2 2 4 4 6 6", ROW1) for c in row.split()]


class Names:
    """Word names from the headers in the built image."""

    def __init__(self, path):
        with open(path, "rb") as f:
            data = f.read()
        base, m = data[0] | data[1] << 8, data[2:]
        self.head, self.alias, self.body = {}, {}, {}
        for i in range(2, len(m) - 40):
            n = m[i] & 0x1f
            name = m[i + 1:i + 1 + n]
            if not (m[i] & 0x80 and n and len(name) == n
                    and all(33 <= c < 127 for c in name)):
                continue
            cfa = base + i + 1 + n
            cfa += cfa & 1
            value = m[cfa - base] | m[cfa - base + 1] << 8
            name = name.decode()
            self.head.setdefault(cfa, name)
            self.alias.setdefault(value, name)
        cfa = next(c for c, w in self.head.items() if w == "find-name")
        self.docol = m[cfa - base] | m[cfa - base + 1] << 8

    def of(self, cfa):
        return self.head.get(cfa) or self.alias.get(cfa) or f"${cfa:04x}"


def main():
    args, top = sys.argv[1:], 25
    if "-n" in args:
        i = args.index("-n")
        top = int(args[i + 1])
        del args[i:i + 2]
    path = args[0]
    lib = os.path.basename(path).removesuffix(".fs")
    with open(path, "rb") as f:
        source = f.read()
    names = Names(sim.IMAGE)

    self_t = collections.Counter()
    total_t = collections.Counter()
    prim_t = collections.Counter()
    calls = collections.Counter()
    stack = []          # (stack pointer at first step, name)
    pending = leaf = None
    done = False
    count = whole = 0

    with tempfile.TemporaryDirectory() as work:
        image = sim.build(work, {lib: source})
        cmd = os.path.join(work, "in")
        with open(cmd, "w") as f:
            f.write(f"include {lib}\n")
        with open(cmd) as stdin:
            run = subprocess.Popen(
                [os.path.join(sim.BIN, "mos-sim"), "--trace", "--cycles",
                 image], stdin=stdin, stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT)
        prev = None         # (pc, opcode)
        reported = 0
        dispatch = None     # word whose code is about to start
        for line in run.stdout:
            if len(line) < 50 or line[4:7] != b" a:":
                if line.rstrip().endswith(b" cycles"):
                    reported = int(line.split()[-2])
                continue
            pc = int(line[:4], 16)
            op = int(line[-9:-7], 16)
            if prev is not None:
                cost = CYCLES[prev[1]]
                if prev[1] & 0x1f == 0x10 and pc != prev[0] + 2:
                    cost += 1
                whole += cost
                if stack and not done:
                    count += cost
                    prim_t[leaf] += cost
                    self_t[stack[-1][1]] += cost
                    for name in {n for _, n in stack}:
                        total_t[name] += cost
            prev = pc, op
            if dispatch is not None:
                cfa, dispatch = dispatch, None
                name = names.of(cfa)
                leaf = name
                if pc == names.docol:
                    pending = name
            if pc == 5 and op == 0x6c and not done:
                sp = int(line[line.index(b" s:") + 3:][:2], 16)
                lo, hi = line[-6:-4], line[-3:-1]
                dispatch = int(hi + lo, 16)
                if stack:
                    while stack and sp > stack[-1][0]:
                        stack.pop()
                    done = not stack
                if pending and not done:
                    if stack or pending == "included":
                        stack.append((sp, pending))
                        calls[pending] += 1
                    pending = None
        run.wait()

    if not count:
        sys.exit("the include was never seen")
    print(f"include {lib}: {count / HZ:.2f} s "
          f"(cycle table vs mos-sim: {100 * whole / reported - 100:+.1f}%)")
    print(f"\n{'colon word':22}{'calls':>7}{'self':>8}{'total':>8}")
    for name, t in self_t.most_common(top):
        print(f"{name:22}{calls[name]:7}{100 * t / count:7.1f}%"
              f"{100 * total_t[name] / count:7.1f}%")
    print(f"\n{'step (code run)':22}{'':7}{'time':>8}")
    for name, t in prim_t.most_common(12):
        print(f"{name:22}{'':7}{100 * t / count:7.1f}%")


if __name__ == "__main__":
    main()
