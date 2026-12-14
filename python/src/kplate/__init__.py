"""kplate — South Korean vehicle licence plate parser / validator for LPR & OCR pipelines."""

from .core import (
    COMMERCIAL_CHARS,
    DELIVERY_CHARS,
    DIPLOMATIC_PREFIXES,
    PRIVATE_CHARS,
    REGIONS,
    RENTAL_CHARS,
    Plate,
    ValidationResult,
    find_all,
    fix_ocr,
    is_valid,
    normalize,
    parse,
    validate,
)

__version__ = "0.1.0"

__all__ = [
    "COMMERCIAL_CHARS",
    "DELIVERY_CHARS",
    "DIPLOMATIC_PREFIXES",
    "PRIVATE_CHARS",
    "REGIONS",
    "RENTAL_CHARS",
    "Plate",
    "ValidationResult",
    "find_all",
    "fix_ocr",
    "is_valid",
    "normalize",
    "parse",
    "validate",
    "__version__",
]
