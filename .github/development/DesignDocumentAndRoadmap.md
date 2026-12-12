# Dungine: Design document and roadmap

## 0.3.3: The Particle System

## 0.3.4: The Dungeon Crawler UI

- Sliders for overlay component transparancy (options)
- Sliders for overlay component size (options)
- Smaller icons in the left column
- Message log displays turn-by-turn information
- Leave space in the center of the screen for messages ("You need a key")
- Overlay component for current details (grid location, location name, description, etc.)
- Color scheme

## 0.3.5: The Dungeon Crawler Map Editor, Part 2

## 0.3.6: Doors

## 0.3.7: Chests

## 0.3.8: Exits

## O 3.9: ?? 

## 0.3.10: Refactor IV





### D008: The Vampire and his Dog

- [ ] Everwoven: Count Vorhees (1 buff, Jeffery, 2 nerfs)
- [ ] Everwoven: Jeffery
- [ ] Game intro
- [ ] Dungeon crawler intro
- [ ] Dungeon crawler game type
  - [X] UI (first pass)
  - [X] Functionality (first pass)
  - [X] Dungeon editor
    - [ ] Item
  - [ ] UI (second pass)
    - Arrows up/down for stairs
    - Chests (items/treasure)
  - [ ] Functionality (basic)
- [ ] Seasons tied to something (clock? days?)


DungeonCrawlerUI.json

I scoped this step to the tabs only. The older OBJECTS-tab options and the door and entrance panels still work beside the new inspector. Retiring them is a bigger change, so I left it until you've used the editor.


  - [ ] Everwoven have buffs/nerfs
    - [ ] Colorless have 2 buffs, no nerfs
    - [ ] 1 color = 1 buff/1 nerf
    - [ ] 2 colors = 1 buff/2 nerfs
  - [ ] Backstories
  - [ ] Backgrounds
  - [ ] sfx/vfx
  - [ ] New lore
 - [ ] Intro story




- [ ] CLicking anywhere on the screen fast-forwards intro screens

- [ ] Shard/Shardwell generation changes
  - [ ] Cards that can be used as shards are highlighted somehow (currently they just look like they can be played)
  - [ ] Any shard color that is available to be used is colored in, full brightness
  - [ ] Any shard color that is not available to be used is empty and dimmed

- [ ] Town
  - [ ] Bell rings 3 times every minute, not every 30 seconds
  - [ ] Maude's lamp always looks like the other lamps
  - [ ] Combine the armor and weapons
  - [ ] Trading Post: Buy and sell weapons, armor, and items, and have unidentified dungeon loot identified.
  - [ ] Edge of Town: Enter the maze/dungeon to explore, or head to the Training Grounds to create new characters, inspect/edit stats, and switch classes once attribute requirements are met.

  > Taverns and inns: Places to rest, eat, drink, overhear rumors, and pick up job hooks.
  > Markets and food shops: Bakeries, fruit and vegetable stands, farmers' markets, and general merchants for basic provisions.
  > Trade and craft shops: Leatherworkers, tailors or garment shops, carpenters, and local artisans.

  > Weapons and armor: Blacksmiths, weapon smiths, and armorers—more common in larger towns or metal-rich areas than in tiny or desert settlements.
  > Potions and supplies: Apothecaries, alchemists, healers, and jewelers for remedies, concoctions, or spell components.
  > Specialty and hidden spots: Magic shops, rare item dealers, gambling dens, or black-market contacts in bigger or unique cities.

  > Gear & Weapons: Buy weapons (like swords, axes, and staffs for casters) and armor (capes, cloaks, bandanas, tunics, robes, helmets, and armor). Later shops—including the second village—carry higher-tier items and occasional plot-related pieces like a vacuum fuse or large gear.
  > Magic & Utility Items: Shops stock items like compasses, ropes (for going down holes), and magical gear/staves depending on the merchant.
  > Selling & Money: Sell loot, monster remains, torches, or respawning items (such as mushrooms or certain tree items) for money. Currency spans coins (copper, silver, gold) and gems, and using a money box makes bartering much easier. Different shops pay differently depending on the item.

  > Resurrection Altar: Place a fallen party member's bones on the altar to revive them.
  > Tavern: Features food/drink (such as beer) and opportunities to sell or trade certain items with the tavernkeeper.
  > Portals & Teleporters: Hub areas connect to portals/teleporters that let you travel back and forth. You can lock the starting village and use a teleporter to keep thieves out.
  > Loot & Supplies: Search rooms, move objects (like tables or rocks), and check chests for food, water skins/canteens, healing potions, keys, and magic maps. You can also pull torches from wall sconces and re-insert them into sconces to relight burned-out ones.

  > Research and lore: Libraries, scholars, or local experts to dig up info on monsters, ruins, artifacts, or regional history.
  > Contests and downtime: Archery, arm wrestling, racing, eating or drinking contests, or personal downtime projects.
  > NPC contacts: Guides, smugglers, fences, tinkerers, or factions looking for hired help.

- [ ] 2-way combat basics
  - [ ] Arrows, etc.
  - [ ] Defense spells stick
  - [ ] Damage sticks

- [ ] Dungeons
  -  [ ] Light sources


- [ ] Title screen change




---

## Phase Three



- [ ] D009: The Monk - [ ] Combat changes
  - [ ] Combat damage stays
  - [ ] Healing spells

- [ ] D010: The Knight, The Wizard, and the Rogue - [ ] vfx/sfx




## Voice synthesis

- Robotic formant speech (moderate): a small synthesizer that turns text into phonemes and shapes them into vowels and consonants, giving intelligible retro-robot speech. Expect a few days of work, and it's still fully in code.
- Natural speech (harder): bundle an engine like eSpeak NG or Piper. It sounds much better, but it means native libraries per platform and larger downloads.


-

- [ ] Everweave / Veil


- [ ] Towns
- [ ] The first adventure
- [ ] Export all sets/fonts/etc.





## Queue

- [ ] Every game type will have a "town"...or there is a single town for all gametypes?

- [ ] Gametypes:
  - [ ] Dungeon master
  - [ ] DOOM
  - [ ] XCOM
  - [ ] HOMM
  - [ ] CIV

- [ ] Tutorial

- [ ] Engine name, gametitle.pak

- [ ] A good way to test new sets
- [ ] Battle options:
  - [ ] by column
  - [ ] anything
  - [ ] 1 blocker/multiple blockers

You must have a shard color of the card youwant to cast OR the actor must be the color.
Actors with more than one colors have nerfs


- [ ] What to do with extra space on ultra-wides?
- [ ] What to do with top bars?
- [ ] AppData/* is over-written if *.pak is more recent.

- [ ] Modified: Mana generation/ Mana Well
  - [ ] Lorocana/Duel Masters

- [ ] Exile
- [ ] Mulligan

- [ ] Attack opponent/block
- [ ] Color order (affects sort order)

- [ ] Cards have only a cost, attack and defense. There are no abilities, card types or effects.
- [ ] A match has exactly two sides, one character against one. There is no campaign, map, progression or saving.
- [ ] The board needs a mouse. There is no sound, settings screen or way back to the title, and Escape quits at once.
- [ ] Rule numbers are not checked for sense, for example an opening hand larger than the deck.
- [ ] Publishing warns NETSDK1244, because .NET calls unpacking the game's files a legacy mode.
- [ ] How a card effect is described. Today a spell either damages or adds defense. A larger card game needs effects, targets and timing that data can express.
- [ ] A deck builder will need somewhere to save the player's deck outside the shipped files.
- [ ] Updating shipped data. An existing AppData folder is never touched, so a new version keeps old files until the player deletes it. A version number in the folder would let the game notice.
- [ ] Card balance was only checked with the simple computer opponent playing both sides.
- [ ] Art size. Most of the data is large PNG art, much of it for characters the game does not use yet.

Known limitations

- [ ] No save, settings screen, way back to the title or music. Escape quits at once.
- [ ] A battle needs a mouse.
- [ ] The computer opponent is simple and plays spells poorly.
- [ ] Only Windows has been tried.
- [ ] The lore leaves open how the Rats and Zombies connect to the story, and where the Necroforest is. Most card names are proposals.
- [ ] Several project documents are still empty templates: roadmap, FAQ, known issues, troubleshooting and notices.

- [ ] Remove "magic types"? or have in the background for future use.
---

## Project prompt

Start the next iteration of the series: *Queen of Darkness* (game 6), in the repository QueenOfTheDarkness. It builds on *The Lich King* 1.0.0.0.

Read these first:
- [ ] /Users/csb/Repositories/SCG/Resources/Dungine/QueenOfTheDarkness/QueenOfTheDarkness.md: the owner's notes for this iteration.
- [ ] /Users/csb/Repositories/SCG/Resources/Dungine/TheLichKing/TheLichKing.md: the series' project prompt and standing rules. Follow them.
- [ ] /Users/csb/Repositories/SCG/Resources/Dungine/DocumentationUpdates.md: the documents to update at the end.
- [ ] In /Users/csb/Repositories/SCG/TheLichKing (read-only): docs/making-of/025-what-carries-forward.md and docs/KNOWN-ISSUES.md.

Set up:
- [ ] Create QueenOfTheDarkness from The Lich King's engine and content, as making-of chapter 001 did for The Lich King. Rename the project, the solution, the namespace and the assembly. Never edit TheLichKing or TheDragon.
- [ ] Before coding, check each item in the owner's notes against The Lich King as it stands. Some notes, such as "Escape quits at once" and "several documents are empty templates", describe an earlier state. Say what is already true and what is not.
- [ ] Plan first. Ask about any open decision below before implementing it.

Scope, from the owner's notes:

2. A new set, Unlimited, and a new character, Donn.
3. Rename the engine and the pack to the game's title. The notes say "gametitle.pak".
4. Keywords, each defined in data and implemented by the engine: Formation, Quickstrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Haste, Lifesteal. Their Magic equivalents are in the notes.
5. Change the Mana Well's generation, after Lorcana and Duel Masters (the notes say "Lorocana"; confirm the spelling).
6. Add the Exile zone and a Mulligan.
7. Let the player choose which opponent to attack and which creature blocks, instead of attacks resolving automatically.
8. Colour order affects the hand's sort order.
9. Card effects, targets and timing must be expressible in data. Today a spell only damages or adds defense.
10. Give the sets a way to test new cards (the notes say "a good way to test new sets").

Open questions, to decide with the owner before the work that depends on them:
- [ ] Is "magic types" removed, or kept in the background for later?
- [ ] What does the extra width of an ultrawide window show?
- [ ] Should AppData be replaced when a pack is newer? The notes say yes; the current game never rewrites an unpacked folder. A version stamp exists (`AppData.version`), so the game could compare it.
- [ ] Where does a deck builder keep the player's saved decks, outside the shipped files? Is a deck builder in this iteration?
- [ ] The known limits in the notes (no save, no settings, no way back to the title, no music, mouse only, a simple computer opponent, only Windows tried, open lore, art size). Which of these are in scope?

Standing rules (see TheLichKing.md): all content in src/AppData as data, and the code is engine only. Each meaningful step gets a numbered making-of chapter. A Release publish is a self-contained executable plus AppData.pak, and it must be tested from a fresh copy. It must build, publish and run on Windows and macOS. Only the owner's statements are Canon in the lore. Do not commit unless asked. Stay out of .github/ except .github/agents/. Spell names as the owner does: "Sir Roderick", "Shagobeth".

At the end of the iteration, update the CHANGELOG, the release notes, the lore, the manual, the making-of, and the other documents listed in DocumentationUpdates.md. Put the on-screen check in the plan, not only the tests.





There are three visual effects: Zap, Lightning bolt, and fireball.

Rename "Lightning bolt" to "Lightning-Bolt"

Decouple those from any specific cards so we can use the animations on any card we want. So I guess cards should have a "vfx" and "sfx" (future functionality) properties?