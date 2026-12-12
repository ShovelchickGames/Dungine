Dungine: Development interation prompts

## Starting a new development iteration

> Switch to Haiku 5.5 for this prompt.

```text
We are starting a new development iteration.

- Update the project version to %VERSION_NUMBER%
- Start a new "Making of..." at `Dungine/docs/making-of/%VERSION_NUMBER%
- Let's also give this versoin an informal "codename" that can be used on the title screen and making-of contents: "%VERSION_NUMBER%: %IternationName%".
```

## Ending a new development iteration (basic)

> Switch to Haiku 5.5 for this prompt.

```text
We are coming the end of this development iteration.

- Confirm the project version is %VERSION_NUMBER%
- Update the following documentation/information:
  - `Dungine/README.md`
  - `Dungine/docs/making-of/%VERSION_NUMBER%/*`
  - `Dungine/docs/rn/rn$VERSION_NUMBER%.md`
  - `Dungine/docs/CHANGELOG.md`
  - `Dungine/docs/KNOWN-ISSUES.md`
```

## Ending a new development iteration (detailed)

> Switch to Haiku 5.5 for this prompt.

```text
We are coming the end of this development iteration.

- Confirm the project version is %VERSION_NUMBER%
- Review the following files and suggest changes/updates, if needed:
  - `Dungine/AGENTS.md`
  - `Dungine/CLAUDE.md`
  - `Dungine/.github/agents/*`
- Update the following documentation/information:
  - `Dungine/README.md`
  - `Dungine/docs/making-of/%VERSION_NUMBER%/*`
  - `Dungine/docs/man/*`
  - `Dungine/docs/rn/rn$VERSION_NUMBER%.md`
  - `Dungine/docs/CHANGELOG.md`
  - `Dungine/docs/KNOWN-ISSUES.md`
```

## Code review

> Switch to Opus 5.5 for this prompt when finalizing a major version (e.g., "0.4.0")

```text
Let's do a code review!

- Ensure DRY principles are adhered to
- Ensure that classes and methods are focused and manageable
- Ensure .NET 11 and C# best practices are adhered to
- Ensure MonoGame best practices are adhered to
- Ensure that the source code is performant
- Make sure that all classes/methods/variables/etc. have detailed names
- Make sure that the source code is formatted correctly, is easily understandable, and maintainable
- Create necessary/missing tests
- Verify all XML documentation is complete and accurate
- Remove any unnecessary/unused code
```

> Eventually we should have formatting be part of refactoring.

## Engine -vs- AppData

```text
I want to make sure we are keeping any game-specific resources/data/information in `AppData/*`, and any engine-specific resources/data/information in the source code.

Please review the source code and make sure that's the case.
```

## Efficiency pass

```
Memory use and ways to have better memory use
```