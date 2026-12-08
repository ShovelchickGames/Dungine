<!-- 261208_code -->
<!-- 261208_documentation -->

# 023: The agent files move into .github

- **Date:** 2026-12-08
- **Status:** Done
- **Area:** docs, tooling

## The goal

The owner asked for the agent instruction files to live in `.github/agents/`, and earlier for the pointer file `AGENT.md` to be deleted.

## What we did

- `agents/` is now `.github/agents/`, and `AGENT.md` is gone.
- The links in `AGENTS.md`, `CLAUDE.md`, the moved files and the making-of main page, and the folder named in the README, follow.

## Decisions and trade-offs

- **Decision:** past chapters keep the paths they were written with.

## Verification

A check of the relative links in `AGENTS.md`, `CLAUDE.md`, the README, the moved files and the making-of main page found none broken. Documentation only, so nothing was built or tested.

## What's next

Nothing.
