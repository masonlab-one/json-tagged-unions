# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.1.0] - 2026-12-20

### Added

- `[JsonUnionTag]` and `[JsonUnionCase]`: a tag property for the object cases of a C# union, and per-case tag names.
- `JsonTaggedUnionConverter<TUnion>`: base class of a partial converter whose `Read` and `Write` methods the source
  generator writes. Works with reflection-based and source-generated serialization and under Native AOT.
- `JsonUnionTagClassifier`: reads tags through System.Text.Json's own union converter, for read-only use.
- Analyzer diagnostics MLJU001 to MLJU009 and MLJU100.

[Unreleased]: https://github.com/masonlab-one/json-tagged-unions/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/masonlab-one/json-tagged-unions/releases/tag/v0.1.0
