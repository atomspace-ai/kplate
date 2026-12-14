"""Command line interface: ``kplate check 123가4567`` / ``kplate find log.txt``."""

from __future__ import annotations

import argparse
import json
import sys

from . import __version__, find_all, validate


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(prog="kplate", description="Korean licence plate validator")
    ap.add_argument("--version", action="version", version=f"kplate {__version__}")
    sub = ap.add_subparsers(dest="cmd", required=True)

    c = sub.add_parser("check", help="validate one or more plates (or stdin lines)")
    c.add_argument("plates", nargs="*")
    c.add_argument("--ocr", action="store_true", help="fix OCR look-alikes (O→0, I→1 …) first")

    f = sub.add_parser("find", help="extract plates from text files (or stdin)")
    f.add_argument("files", nargs="*")

    args = ap.parse_args(argv)

    if args.cmd == "check":
        items = args.plates or [ln.rstrip("\n") for ln in sys.stdin if ln.strip()]
        ok = True
        for item in items:
            r = validate(item, ocr=args.ocr)
            ok &= r.valid
            out = {"input": item, "valid": r.valid, "reason": r.reason}
            if r.plate:
                out.update(r.plate.to_dict())
            print(json.dumps(out, ensure_ascii=False))
        return 0 if ok else 1

    texts = [open(p, encoding="utf-8", errors="replace").read() for p in args.files] or [sys.stdin.read()]
    for t in texts:
        for p in find_all(t):
            print(p.text)
    return 0


if __name__ == "__main__":  # pragma: no cover
    sys.exit(main())
