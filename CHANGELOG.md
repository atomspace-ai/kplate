# Changelog

## 0.1.1 — 2026-12-14

- First release published to PyPI (`pip install kplate`) via Trusted Publishing; nuget.org publishing prepared in the release workflow.
- No library behaviour changes.

## 0.1.0 — 2026-12-14

- Initial release: Python package `kplate` and C# library `KPlate`.
- Standard (2/3-digit), regional, legacy and diplomatic plate formats.
- Vehicle class and usage interpretation, warnings, failure reason codes.
- OCR look-alike correction, NFKC normalisation, `find_all` text extraction, CLI.
- Shared test vectors in `spec/vectors.json` (type-code boundaries, every region and usage character, OCR and log-extraction cases).
- `find_all` also finds plates glued to Korean text, e.g. `차량번호123가4567입차`.
- Examples for Python and C# LPR pipelines; release workflow that attaches the wheel and `.nupkg` to each GitHub Release.
