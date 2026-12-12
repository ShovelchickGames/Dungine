<!-- 261212_code -->
<!-- 261212_documentation -->

# 004: Keeping agents out of the development folder

- **Date:** 2026-12-12
- **Status:** Done
- **Area:** docs, tooling

## The goal

`.github/development/` holds the owner's own working notes, such as `DevelopmentPrompts.md` and `DesignDocumentAndRoadmap.md`, which the owner edits by hand. None of the agent instructions said so, so an AI model could have read or changed them. The owner asked for a rule that keeps AI models out of `.github/development/*` unless they are specifically told otherwise.

## What we did

A check of `AGENTS.md`, `CLAUDE.md`, `.github/copilot-instructions.md` and every file in `.github/agents/` found no rule about the folder. The same rule now sits in each place an agent starts from:

- `AGENTS.md`, in a new "Owner-only folder" section, which says it outranks the discovery steps and every specialist's scope.
- `CLAUDE.md`, as the first of the facts agents tend to miss.
- `.github/copilot-instructions.md`, which GitHub Copilot reads, in a new "Owner-only folder" section that also keeps the commit-message agent from reading the folder's staged diffs.
- `.github/agents/Dungine-Series-Conventions.md`, under "Repository layout".

The rule: agents do not read, search, edit, create, move or delete anything in `.github/development/*` unless the owner specifically tells them to, and then only the files the owner names.

## Decisions and trade-offs

- **Decision:** the rule covers reading as well as editing, as the owner asked, rather than allowing agents to read the folder for context.
- **Decision:** the rule goes in the entry files and the conventions, not in each specialist, because every specialist is loaded after `AGENTS.md` and the shared rules there apply to all of them.

## Pictures and attachments

None.

## Verification

The four files were read back after the edit, and their line endings were kept. Nothing in `.github/development/` was opened or changed. No build or test was needed for a documentation-only change, and none was run.

## What's next

The owner commits the change.
