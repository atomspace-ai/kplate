import json
from pathlib import Path

import pytest

import kplate
from kplate.cli import main

VECTORS = json.loads(
    (Path(__file__).resolve().parents[2] / "spec" / "vectors.json").read_text(encoding="utf-8")
)
FIELDS = ("text", "format", "region", "type_code", "usage_char", "serial", "vehicle_class", "usage")


@pytest.mark.parametrize("v", VECTORS["valid"], ids=lambda v: v["input"])
def test_valid(v):
    p = kplate.parse(v["input"])
    assert p is not None, kplate.validate(v["input"]).reason
    for f in FIELDS:
        assert getattr(p, f) == v[f], f
    assert list(p.warnings) == v.get("warnings", [])


@pytest.mark.parametrize("v", VECTORS["invalid"], ids=lambda v: v["input"] or "<empty>")
def test_invalid(v):
    r = kplate.validate(v["input"])
    assert not r.valid
    assert r.reason == v["reason"]


@pytest.mark.parametrize("v", VECTORS["ocr_fix"], ids=lambda v: v["input"])
def test_ocr_fix(v):
    assert kplate.fix_ocr(v["input"]) == v["fixed"]
    assert kplate.is_valid(v["input"], ocr=True)


@pytest.mark.parametrize("v", VECTORS["find_all"], ids=lambda v: v["input"][:20])
def test_find_all(v):
    assert [p.text for p in kplate.find_all(v["input"])] == v["found"]


def test_cli_check(capsys):
    assert main(["check", "123가4567"]) == 0
    out = json.loads(capsys.readouterr().out)
    assert out["valid"] and out["vehicle_class"] == "passenger"
    assert main(["check", "12카3456"]) == 1


def test_to_dict_roundtrip():
    d = kplate.parse("서울32바1234").to_dict()
    assert d["region"] == "서울" and d["warnings"] == []
