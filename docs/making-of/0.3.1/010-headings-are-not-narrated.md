<!-- 261208_code -->
<!-- 261208_documentation -->

# 010 · Headings are not narrated

- **Date** 2026-12-08
- **Status** Done
- **Area** Audio and conventions

## The goal

The owner said that when text in a file is narrated, all headings are ignored and only the body text is used.

## What we did

The intro already left out its `## One` and `## Two` lines, but another heading inside a section would have been read aloud, and an unknown `##` heading would have dropped the text under it. Now every heading is passed over and its body text stays in the story. The rule is in the series conventions.

## Decisions and trade-offs

- **Decision:** `## One` and `## Two` still say which column a section goes in, and the screen still labels the columns “One” and “Two”.

## Verification

The solution built with zero warnings and errors and all tests passed, including a file with extra headings.

## What's next

The owner says whether the column labels should stay.
