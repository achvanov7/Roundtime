## Agent skills

### Issue tracker

Track issues and specs in GitHub Issues for `achvanov7/Roundtime`. See `docs/agents/issue-tracker.md`.

### Triage labels

Use the five default triage labels in `docs/agents/triage-labels.md`.

### Domain docs

Roundtime shares one glossary and one set of architecture decisions. See `docs/agents/domain.md`.

## Releases

Include a release in every major user-facing update. Follow the existing vX.Y sequence, bump both versions in `src/Roundtime.App/AssemblyInfo.cs` and the identity in `src/Roundtime.App/app.manifest` to X.Y.0.0, and add `releases/vX.Y.md` covering changes since the last release. Routine fixes and documentation edits keep the current version.

The Windows build publishes new versions from `main` after tests pass. After merging, verify that the latest GitHub release points to the tested commit and its `Roundtime-Windows.zip` matches the build artifact.
