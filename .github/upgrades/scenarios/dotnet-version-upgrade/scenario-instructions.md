# .NET Version Upgrade

## Confirmed Parameters

- Target framework: `net10.0`
- Input mode: `projects`
- Project path: `/Users/csullivan/Projects/FizzAndFelony/FizzAndFelony.csproj`
- Flow mode: automatic
- Working branch: stay on the existing `main` branch
- Commit strategy: commit upgrade changes only; preserve pre-existing uncommitted changes

## User Preferences

- Prefer the .NET 10 LTS target over .NET 11 STS.
- Keep pre-existing worktree edits intact and out of upgrade commits.
