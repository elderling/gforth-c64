#!/usr/bin/env python3
"""Fail if a kernel word's code field points straight at :dodoes.

:dodoes finds its DOES> thread from a JSR return address, so only a stub
("JSR :dodoes") may refer to it. cross.fs builds no such stub reference
for children it makes itself (field, Value, ...): they crash when run.
The helper (does-dummy) and the constant dodoes: are how the kernel learns
the address, so they are the two allowed exceptions.
"""
import sys

JSR = 0x20
data = open(sys.argv[1], "rb").read()
base, image = int.from_bytes(data[:2], "little"), data[2:]


def cell(i):
    return int.from_bytes(image[i:i + 2], "little")


def body(name):
    """Index of the code field of the word called name."""
    i = image.index(bytes([0x80 | len(name)]) + name) + 1 + len(name)
    return i + (base + i) % 2


def is_stub(i):
    # Stubs start on an even address; the space that pads a header name
    # (also $20) is on an odd one.
    return image[i - 1] == JSR and (base + i - 1) % 2 == 0


helper = body(b"(does-dummy)")
dodoes = cell(helper)
allowed = {helper, body(b"dodoes:") + 2}
bad = [base + i for i in range(1, len(image) - 1)
       if cell(i) == dodoes and i not in allowed and not is_stub(i)]
if bad:
    sys.exit("check_image: code field is :dodoes at "
             + " ".join(f"${a:04x}" for a in bad))
