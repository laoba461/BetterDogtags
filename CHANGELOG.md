# Changelog

All notable changes to BetterDogtags are documented here. The format follows Keep a Changelog and the project uses Semantic Versioning.

## [1.0.0] - 2026-12-26

### Added

- Standalone, original SPT 5.0.0 server mod implementing the author's configurable PMC dogtag weight feature.
- Automatic discovery of all 61 vanilla PMC dogtag variants in SPT 5.0.0 (29 BEAR, 29 USEC, 3 Black Division).
- Configurable weight via `weightReductionKg` (default `10.0`, final weight `-10 kg` per dogtag).
- Master switch and separate BEAR / USEC / special-variant toggles.
- Tolerant `config.json` loader with defaults and warnings for missing/invalid config.
- Unit test runner against the real SPT 5.0.0 `items.json` data set.
- Build script that produces an SPT-root-ready release archive.
