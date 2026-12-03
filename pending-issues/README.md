# Pending ModRouter issues

Draft issues from three app conversions, written against `0.1.0-preview.6`. The others of the original 18 are resolved (code, tests and docs; see
`ModRouter/CHANGELOG.md` under Unreleased). Each file below ends with a **Resolution** section saying what was done and what is left.

| # | Issue | Left to do |
|---|---|---|
| 03 | [`Cause` and collection-friendly updates](03-cause-and-collection-friendly-updates.md) | `Cause` is done. Not built: a grid reconcile helper (a docs recipe if asked) and `Patch<T>`. |
| 13 | [Deferred values as a first-class API](13-deferred-values-first-class.md) | Optional stale-completion watcher helper. |
| 14 | [Title precedence and loader-derived titles](14-title-precedence-and-loader-titles.md) | A title that reads loader data: needs a state-only title separate from the breadcrumb label. |
