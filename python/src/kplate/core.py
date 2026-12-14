"""Parsing and validation of South Korean vehicle registration plates.

Rules follow the Ministry of Land, Infrastructure and Transport notice
"자동차 등록번호판 등의 기준에 관한 고시". See spec/RULES.md in the repository.
"""

from __future__ import annotations

import re
import unicodedata
from dataclasses import asdict, dataclass, field
from typing import List, Optional, Tuple

__all__ = [
    "Plate",
    "ValidationResult",
    "REGIONS",
    "PRIVATE_CHARS",
    "COMMERCIAL_CHARS",
    "DELIVERY_CHARS",
    "RENTAL_CHARS",
    "DIPLOMATIC_PREFIXES",
    "normalize",
    "fix_ocr",
    "parse",
    "validate",
    "is_valid",
    "find_all",
]

#: Province/metropolitan names printed on regional (mostly commercial) plates.
REGIONS: Tuple[str, ...] = (
    "서울", "부산", "대구", "인천", "광주", "대전", "울산", "세종",
    "경기", "강원", "충북", "충남", "전북", "전남", "경북", "경남", "제주",
)

#: 비사업용 (private, incl. government) usage characters.
PRIVATE_CHARS = "가나다라마거너더러머버서어저고노도로모보소오조구누두루무부수우주"
#: 사업용 (passenger / freight transport business).
COMMERCIAL_CHARS = "바사아자"
#: 택배 (parcel delivery business).
DELIVERY_CHARS = "배"
#: 대여사업용 (rental cars).
RENTAL_CHARS = "하허호"
#: Diplomatic and similar plates: prefix + 3 digits + 3 digits.
DIPLOMATIC_PREFIXES: Tuple[str, ...] = ("외교", "영사", "준외", "준영", "국기", "협정", "대표")

_USAGE_BY_CHAR = {}
for _chars, _usage in (
    (PRIVATE_CHARS, "private"),
    (COMMERCIAL_CHARS, "commercial"),
    (DELIVERY_CHARS, "delivery"),
    (RENTAL_CHARS, "rental"),
):
    for _c in _chars:
        _USAGE_BY_CHAR[_c] = _usage

_SEPARATORS = re.compile(r"[\s\-_.·ㆍ]+")
_DIPLOMATIC_RE = re.compile(
    r"^(?P<kind>" + "|".join(DIPLOMATIC_PREFIXES) + r")(?P<a>\d{3})(?P<b>\d{3})$"
)
_LOOSE_RE = re.compile(
    r"^(?P<prefix>[가-힣]*)(?P<type>\d*)(?P<use>[가-힣]?)(?P<serial>\d*)(?P<rest>.*)$"
)
_ALL_USAGE = PRIVATE_CHARS + COMMERCIAL_CHARS + DELIVERY_CHARS + RENTAL_CHARS
_FIND_RE = re.compile(
    r"(?<![0-9가-힣])(?:(?P<region>" + "|".join(REGIONS) + r")\s?)?"
    r"(?P<type>\d{2,3})\s?(?P<use>[" + _ALL_USAGE + r"])\s?(?P<serial>\d{4})(?!\d)"
)

# Characters that OCR engines commonly emit instead of digits.
_OCR_DIGIT_MAP = {
    "O": "0", "o": "0", "D": "0", "Q": "0",
    "I": "1", "l": "1", "i": "1", "|": "1", "!": "1",
    "Z": "2", "z": "2",
    "S": "5", "s": "5",
    "G": "6", "b": "6",
    "T": "7",
    "B": "8",
    "g": "9", "q": "9",
}


@dataclass(frozen=True)
class Plate:
    """A parsed plate. ``text`` is the canonical form (no spaces)."""

    text: str
    format: str  # "standard" | "regional" | "diplomatic"
    region: Optional[str]
    type_code: str
    usage_char: str
    serial: str
    vehicle_class: Optional[str]  # passenger | van | truck | special | emergency
    usage: str  # private | commercial | delivery | rental | diplomatic
    warnings: Tuple[str, ...] = field(default_factory=tuple)

    def to_dict(self) -> dict:
        d = asdict(self)
        d["warnings"] = list(self.warnings)
        return d

    def __str__(self) -> str:  # pragma: no cover - trivial
        return self.text


@dataclass(frozen=True)
class ValidationResult:
    valid: bool
    reason: Optional[str]
    plate: Optional[Plate]

    def __bool__(self) -> bool:
        return self.valid


def normalize(text: str) -> str:
    """Unicode-normalise (NFKC: full-width digits, decomposed Hangul) and drop separators."""
    if text is None:
        return ""
    s = unicodedata.normalize("NFKC", str(text))
    return _SEPARATORS.sub("", s)


def fix_ocr(text: str) -> str:
    """Normalise and replace Latin look-alikes (O→0, I→1, S→5, B→8 …) with digits.

    Latin letters never occur on Korean plates, so this is safe to apply to raw
    OCR output before :func:`parse`.
    """
    s = normalize(text)
    return "".join(_OCR_DIGIT_MAP.get(ch, ch) for ch in s)


def _vehicle_class(type_code: str) -> Optional[str]:
    n = int(type_code)
    if len(type_code) == 2:
        if 1 <= n <= 69:
            return "passenger"
        if n <= 79:
            return "van"
        if n <= 97:
            return "truck"
        return "special"
    if 100 <= n <= 699:
        return "passenger"
    if n <= 799:
        return "van"
    if n <= 979:
        return "truck"
    if n <= 997:
        return "special"
    return "emergency"


def validate(text: str, *, ocr: bool = False) -> ValidationResult:
    """Validate ``text`` and explain why it fails.

    Reason codes: ``empty``, ``not_a_plate``, ``unknown_region``, ``bad_type_code``,
    ``unknown_usage_char``, ``serial_must_be_4_digits``, ``trailing_garbage``.
    """
    s = fix_ocr(text) if ocr else normalize(text)
    if not s:
        return ValidationResult(False, "empty", None)

    m = _DIPLOMATIC_RE.match(s)
    if m:
        kind, a, b = m.group("kind"), m.group("a"), m.group("b")
        plate = Plate(
            text=f"{kind}{a}-{b}", format="diplomatic", region=None, type_code=a,
            usage_char=kind, serial=b, vehicle_class=None, usage="diplomatic",
        )
        return ValidationResult(True, None, plate)

    m = _LOOSE_RE.match(s)
    prefix, type_code, use, serial, rest = (
        m.group("prefix"), m.group("type"), m.group("use"), m.group("serial"), m.group("rest"),
    )
    if prefix and prefix not in REGIONS:
        return ValidationResult(False, "unknown_region" if len(prefix) == 2 else "not_a_plate", None)
    if not type_code or not use:
        return ValidationResult(False, "not_a_plate", None)
    if rest:
        return ValidationResult(False, "trailing_garbage", None)
    if (
        len(type_code) not in (2, 3)
        or (len(type_code) == 2 and type_code == "00")
        or (len(type_code) == 3 and type_code[0] == "0")
    ):
        return ValidationResult(False, "bad_type_code", None)
    if use not in _USAGE_BY_CHAR:
        return ValidationResult(False, "unknown_usage_char", None)
    if len(serial) != 4:
        return ValidationResult(False, "serial_must_be_4_digits", None)

    usage = _USAGE_BY_CHAR[use]
    region = prefix or None
    warnings: List[str] = []
    if region and usage == "private":
        warnings.append("legacy_regional_private")  # green pre-2006 plates
    if region and len(type_code) == 3:
        warnings.append("regional_with_3digit_type")
    if not region and usage in ("commercial", "delivery"):
        warnings.append("missing_region")  # region row probably cropped / not read

    plate = Plate(
        text=f"{region or ''}{type_code}{use}{serial}",
        format="regional" if region else "standard",
        region=region,
        type_code=type_code,
        usage_char=use,
        serial=serial,
        vehicle_class=_vehicle_class(type_code),
        usage=usage,
        warnings=tuple(warnings),
    )
    return ValidationResult(True, None, plate)


def parse(text: str, *, ocr: bool = False) -> Optional[Plate]:
    """Return a :class:`Plate` or ``None`` if ``text`` is not a valid plate."""
    return validate(text, ocr=ocr).plate


def is_valid(text: str, *, ocr: bool = False) -> bool:
    return validate(text, ocr=ocr).valid


def find_all(text: str) -> List[Plate]:
    """Find every valid plate inside free text such as logs or OCR dumps."""
    found: List[Plate] = []
    for m in _FIND_RE.finditer(unicodedata.normalize("NFKC", text or "")):
        p = parse(m.group(0))
        if p is not None:
            found.append(p)
    return found
