# kplate

**한국 차량 번호판 파서 · 검증기 · OCR 후처리 라이브러리** (Python / C#)

[![CI](https://github.com/atomspace-ai/kplate/actions/workflows/ci.yml/badge.svg)](https://github.com/atomspace-ai/kplate/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/atomspace-ai/kplate/blob/main/LICENSE)

번호인식(LPR/ANPR) 시스템을 만들다 보면 OCR 결과 문자열을 검증하는 코드를 매번 새로 짜게 됩니다. `kplate`는 그 부분을 한 번에 해결합니다.

- **형식 검증**: 신형 2자리(`12가3456`), 3자리(`123가4567`), 지역 표기 사업용(`서울32바1234`), 구형 지역 번호판, 외교 번호판(`외교012-034`)
- **의미 해석**: 차종(승용·승합·화물·특수·긴급), 용도(비사업용·사업용·택배·렌터카·외교)
- **실패 사유 반환**: `bad_type_code`, `unknown_usage_char` 같은 코드로 OCR 오류의 원인을 바로 확인
- **OCR 보정**: `O→0`, `I→1`, `S→5`, `B→8` 등 숫자 자리의 라틴 문자 오인식, 전각 숫자, 분해된 한글(NFD), 공백·하이픈 정리
- **경고**: 지역이 잘린 사업용 번호판(`missing_region`), 구형 녹색 번호판(`legacy_regional_private`)
- **로그·텍스트에서 추출**: `find_all()`로 로그 속 번호판을 모두 찾아냄
- **Python과 C#이 같은 결과**: 두 구현 모두 같은 테스트 벡터([`spec/vectors.json`](spec/vectors.json))를 통과합니다
- **외부 의존성 없음**

## 설치

```bash
# 최신 릴리스
pip install https://github.com/atomspace-ai/kplate/releases/download/v0.1.0/kplate-0.1.0-py3-none-any.whl
# 또는 main 브랜치
pip install "git+https://github.com/atomspace-ai/kplate.git#subdirectory=python"
```

C#: [Releases](https://github.com/atomspace-ai/kplate/releases)에서 `KPlate.<버전>.nupkg`를 내려받아 로컬 NuGet 피드에 추가하거나, `dotnet/src/KPlate` 프로젝트를 직접 참조하세요 (`netstandard2.0` / `net8.0`, .NET Framework 4.6.1 이상 WinForms에서도 사용 가능). PyPI·NuGet.org 배포는 준비 중입니다.

## Python

```python
import kplate

p = kplate.parse("123가4567")
p.vehicle_class   # 'passenger'  (승용)
p.usage           # 'private'    (비사업용)

kplate.validate("12카3456").reason        # 'unknown_usage_char'
kplate.parse("I23가4S67", ocr=True).text  # '123가4567'  (OCR 보정)
kplate.parse("32바1234").warnings          # ('missing_region',)

[p.text for p in kplate.find_all("cam1 plate=123가4567; cam2 plate=서울32바1234")]
# ['123가4567', '서울32바1234']
```

CLI:

```bash
$ kplate check 123가4567 "서울 32 바 1234"
{"input": "123가4567", "valid": true, "reason": null, "text": "123가4567", "format": "standard", ...}
$ kplate check --ocr "l23가O5B7"
$ kplate find lpr.log
```

## C#

```csharp
using KPlate;

var r = KoreanPlate.Validate(ocrText, ocr: true);
if (r.IsValid)
    Console.WriteLine($"{r.Plate!.Text} {r.Plate.VehicleClass} {r.Plate.Usage}");
else
    Console.WriteLine($"rejected: {r.Reason}");

if (KoreanPlate.TryParse("서울32바1234", out var plate))
    Console.WriteLine(plate!.Region);   // 서울
```

## 예제

- [`examples/python/lpr_postprocess.py`](https://github.com/atomspace-ai/kplate/blob/main/examples/python/lpr_postprocess.py): OCR 후보 여러 개 중 신뢰도가 가장 높은 **유효한** 번호판 고르기, 검토 필요 표시
- [`examples/csharp/LprExample`](https://github.com/atomspace-ai/kplate/blob/main/examples/csharp/LprExample/Program.cs): C# 주차·LPR 파이프라인에서 오인식 거부 사유 기록, 긴급차량(998/999) 자동 통과 처리

## 반환 값

| 필드 | 예 | 설명 |
|---|---|---|
| `text` | `서울32바1234` | 공백 없는 정규형 |
| `format` | `standard` / `regional` / `diplomatic` | 번호판 형식 |
| `region` | `서울` | 지역 표기 (없으면 null) |
| `type_code` | `32` | 차종 기호 |
| `usage_char` | `바` | 용도 기호 |
| `serial` | `1234` | 일련번호 |
| `vehicle_class` | `passenger` / `van` / `truck` / `special` / `emergency` | 승용 / 승합 / 화물 / 특수 / 긴급 |
| `usage` | `private` / `commercial` / `delivery` / `rental` / `diplomatic` | 비사업용 / 사업용 / 택배 / 렌터카 / 외교 |
| `warnings` | `missing_region` 등 | 형식은 맞지만 확인이 필요한 경우 |

적용 규칙과 출처는 [`spec/RULES.md`](https://github.com/atomspace-ai/kplate/blob/main/spec/RULES.md)에 정리했습니다.

## 범위

지원하지 않는 번호판: 이륜차, 건설기계, 임시운행, 군용. 필요하면 이슈로 알려 주세요.

## 사용 중이신가요?

kplate를 제품이나 프로젝트에서 쓰고 계시면 [이슈](https://github.com/atomspace-ai/kplate/issues)로 알려 주세요. 이 README에 소개하겠습니다.

## 기여

규칙 오류 제보, 실제 현장에서 나온 OCR 오인식 사례, 다른 언어 포팅(Rust, Java, Go …) 모두 환영합니다. 새 구현은 `spec/vectors.json`을 통과하면 됩니다. [CONTRIBUTING.md](https://github.com/atomspace-ai/kplate/blob/main/CONTRIBUTING.md)를 참고하세요.

---

## English

`kplate` parses and validates South Korean vehicle registration plates and cleans up OCR output for LPR/ANPR pipelines. It ships identical Python and C# implementations, both verified against the shared vectors in `spec/vectors.json`, and has no dependencies.

```python
import kplate
kplate.parse("123가4567").vehicle_class        # 'passenger'
kplate.validate("12카3456").reason             # 'unknown_usage_char'
kplate.parse("I23가4S67", ocr=True).text       # '123가4567'
```

MIT licensed. Maintained by [AtomSpace](https://atomspace.co.kr).
