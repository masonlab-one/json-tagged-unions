# Contributing

Thanks for helping. A few rules keep the package small and dependable:

1. **Small and dependency-light.** MasonLab.Json.TaggedUnions depends only on System.Text.Json and must stay trim- and
   AOT-safe (the `AotSample` is published and run in CI). MasonLab.Json.TaggedUnions.OpenApi adds only
   Microsoft.AspNetCore.OpenApi. The source generator builds against the compiler of the .NET 11.0.1xx
   SDK (Roslyn 5.12), so do not raise `Microsoft.CodeAnalysis.*` past it. Open an issue before adding a dependency.
2. **Tests first.** Every behaviour change comes with a test in `tests/`: a round trip for the converter, an analyzer
   test for a new diagnostic.
3. **Public API.** Each package tracks its public surface in `src/<package>/PublicAPI.Shipped.txt` and
   `PublicAPI.Unshipped.txt`. A build fails if you add, change or remove a public member without updating them (run
   `dotnet format analyzers src/<package> --diagnostics RS0016` to add new entries). Removing or changing a shipped
   entry is a breaking change.
4. **Changelog.** Add a line under `[Unreleased]` in `CHANGELOG.md`.
5. **Link the issue.** Write `For #16` on its own line in the pull request, not `Fixes #16`: an issue closes when the
   release with its fix is published, not at merge.

No contributor licence agreement is needed: contributions are accepted under the project's MIT OR Apache-2.0 licence.

## Reporting security issues

See [SECURITY.md](SECURITY.md). Please don't open a public issue.

## Build and test

You need the .NET 11 SDK.

```sh
dotnet test
```

The build treats warnings as errors, and `dotnet format --verify-no-changes` must be clean.

## Releasing (maintainers)

The full release flow, with the checks each step runs, is in [RELEASING.md](https://github.com/masonlab-one/json-tagged-unions/blob/main/RELEASING.md).

1. In every package, move every line from `PublicAPI.Unshipped.txt` into `PublicAPI.Shipped.txt` (keep the
   `#nullable enable` header in both). Previews before 1.0.0 may keep them unshipped.
2. Rename `[Unreleased]` in `CHANGELOG.md` to the new version and date, and add a fresh `[Unreleased]` section.
3. Merge to `main`, then create a release with a tag `vX.Y.Z` on `main`. The `release` workflow tests and packs,
   then publishes every package to nuget.org after the `nuget` environment approval. All packages share the version in
   `Directory.Build.props`.
