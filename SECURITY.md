# Security policy

## Supported versions

Only the latest released version on nuget.org gets security fixes. Before 1.0.0, that is the latest 0.x release.

## Reporting a vulnerability

Please **don't** open a public issue. Report it privately through GitHub's
[private vulnerability reporting](https://github.com/masonlab-one/json-tagged-unions/security/advisories/new).

Include what you found, how to reproduce it, and which version it affects. We aim to reply within 5 working days and to
agree a disclosure date with you.

## Scope

In scope: the `MasonLab.Json.TaggedUnions` package in this repository.

## Handling untrusted JSON

The converters read only the tag property and hand the rest of the object to System.Text.Json, so the serializer's own
limits (`MaxDepth`, buffer sizes) apply. A tag that names no case is rejected with a `JsonException`; no type is ever
loaded by name from the JSON.
