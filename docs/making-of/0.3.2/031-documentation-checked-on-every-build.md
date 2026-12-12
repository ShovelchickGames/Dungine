<!-- 261211_code -->
<!-- 261211_documentation -->

# 031: Documentation checked on every build

- **Date:** 2026-12-11
- **Status:** Done
- **Area:** build

## The goal

The code review ([chapters 022 to 030](030-code-review-tests.md)) left every type and member in `src/` and `tests/` with its XML documentation. The owner chose to have the compiler keep it that way.

## What we did

- `Directory.Build.props` turns on `GenerateDocumentationFile` for every project. The compiler now checks the documentation on every build, and since warnings are already errors there, what it finds stops the build. It finds:
  - a public type or member with no summary, such as `DungineGame` or a test method (CS1591);
  - in any documented member, public or not, a parameter with no `<param>` tag, or a tag naming a parameter that does not exist (CS1573, CS1572);
  - a `<see cref>` that points at nothing (CS1574), and badly formed XML in a comment (CS1570).
- Each build also writes the documentation file (`Dungine.xml`) beside the assembly.

## Decisions and trade-offs

- **Decision:** the setting is in `Directory.Build.props`, beside `TreatWarningsAsErrors`, so the game and the tests both follow it, and a project added later does too.
- **Trade-off:** most of the game's types are `internal`, and the compiler only asks for a summary on what is `public`. An internal or private member with no documentation at all still builds; the rule that it is documented rests on review, as before.

## Verification

`dotnet build src/Dungine.slnx` has 0 warnings and 0 errors with the setting on, and `dotnet test src/Dungine.slnx` passes 466 of 466 on 2026-12-11. `src/packages.lock.json` is unchanged.
