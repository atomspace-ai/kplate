# 기여 안내

## 규칙이나 버그 제보

번호판 규칙이 틀렸거나 실제 번호판이 거부된다면 이슈에 다음을 적어 주세요.

- 입력 문자열과 기대한 결과
- 가능하면 근거(고시·법령 조문, 실물 번호판 사례 — 실제 차량번호는 일부를 가려 주세요)

## 코드 기여

1. 동작을 바꿀 때는 먼저 `spec/vectors.json`에 테스트 벡터를 추가하세요. 이 파일이 모든 구현의 기준입니다.
2. Python과 C# 구현을 함께 고쳐 두 쪽 테스트를 모두 통과시켜 주세요.

```bash
# Python
cd python && pip install -e ".[test]" && pytest -q

# C#
dotnet run --project dotnet/tests/KPlate.Tests
```

## 새 언어 포팅

Rust, Java, Go, JavaScript 등 포팅을 환영합니다. 새 디렉터리(예: `rust/`)를 만들고 `spec/vectors.json`을 읽는 테스트를 넣어 주세요. 공개 API 이름은 각 언어 관례를 따르되 의미(필드, 사유 코드, 경고 코드)는 같게 유지해 주세요.
