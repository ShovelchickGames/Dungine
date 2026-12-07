# 028: Dungine: Aragorn starts, and walls stop torchlight

- **Date:** 2026-12-07
- **Status:** In progress
- **Area:** tooling, gameplay, rendering

## The goal

Start the next iteration, Dungine: Aragorn, in its own repository, and do its first item: walls block torchlight, and torches light Darkness cells.

## What we did

- Copied the project from *TheVampireAndHisDog* into the `Dungine-0.2.3` repository. The code name and title stay as they were.
- `DungeonFloor.LightAt` now follows a straight line from each torch and stops it at a wall, a door or rock.
- Faces in a Darkness cell are marked dark (`DungeonViewGeometry`) and drawn black except where torchlight reaches them (`DungeonScene`).
- Two tests in `DungeonTests.cs` cover the new rules.

## Decisions and trade-offs

- **Decision:** the version is 0.2.3.0, at the owner's word, not 0.2.4 as chapter 027 planned.

## Verification

In the new repository the build had 0 warnings and 0 errors and all 298 tests passed (14 of them in `DungeonTests`). Nothing has been checked on screen yet.

## What's next

Check the torchlight on screen, then the old Elevator cells.
