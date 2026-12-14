"""Example: post-process LPR/OCR output with kplate.

Typical pipeline: detector (e.g. YOLO) -> crop -> OCR returns several candidate
strings with confidences.  Pick the best candidate that is a *valid* Korean plate,
fix Latin look-alikes, and flag results that need a second look.

Run:  python examples/python/lpr_postprocess.py
"""

from typing import List, Optional, Tuple

import kplate


def pick_plate(candidates: List[Tuple[str, float]], min_conf: float = 0.5) -> Optional[dict]:
    """Return the highest-confidence valid plate among OCR candidates."""
    for text, conf in sorted(candidates, key=lambda c: c[1], reverse=True):
        if conf < min_conf:
            break
        r = kplate.validate(text, ocr=True)
        if r.valid:
            p = r.plate
            return {
                "plate": p.text,
                "confidence": conf,
                "vehicle_class": p.vehicle_class,
                "usage": p.usage,
                # e.g. "missing_region": the upper row of a commercial plate was cropped
                "needs_review": bool(p.warnings),
                "warnings": list(p.warnings),
            }
    return None


if __name__ == "__main__":
    frames = {
        "cam1": [("I23가4S67", 0.93), ("123가4567", 0.90)],       # look-alikes fixed -> 123가4567
        "cam2": [("12카3456", 0.88), ("12가3456", 0.81)],         # first is invalid usage char
        "cam3": [("32바1234", 0.95)],                            # valid but region row missing
        "cam4": [("1234가5678", 0.97), ("abc", 0.40)],           # nothing usable
    }
    for cam, cands in frames.items():
        print(cam, pick_plate(cands))
