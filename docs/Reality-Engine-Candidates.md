# Reality Engine authoring tools

These controls target the supported 1995 USA engine layout. Open a copy of
your ROM, save a shared `.sntproj` and use **Analyze** before building. The
full campaign can lack room for a single change or a combination of changes.
A custom campaign with fewer maps may free space. Available space depends
on the bank each helper needs.

## Logo audio, demo playback and campaign storage

In **Engine > Screens and menus > Title screen > Startup**, switch on
**Sculptured Software logo sound**. The 1995 sequence requests sound module 1
and plays effect 106, which uses waveform 37. The sound follows the light
sweep. See `sculpt.a` lines 174–178 and 563–567 and the archived
`HD3/REALITY/MUSIC/doommus.asm` lines 704–707. Both versions use 5,638
bytes for the restored logo and its player. The existing sound bank supplies
the effect.

In **Engine > Screens and menus > Demo playback**, choose a level and
**Record gameplay...**. The list shows the map, recording, controller polls
and ROM bytes. Choose **Shuffle each round** for a random order without
repeats in a round. A selected clip can be reassigned, renamed, edited,
exported, moved or removed. Each map-specific clip uses up to 4,096 input
bytes plus 40 bytes. The shared player has a separate cost. The list has
room for up to 32 clips if the ROM has enough suitable space. Save a shared
project for editable names. The playlist and shuffle controls extend the
original DoomFX controller stream format.

The compiler uses empty native entries for excluded maps. Older placeholder
rooms are recognized by their original data and campaign route. A large
first map may share its start pointer with a larger storage slot. Both
tools show it once. Ordinary 2 MiB previews use PreviewEngine.

In **Maps**, select **Compare sizes** to see how much of a PWAD each
cartridge can keep. The larger setting writes a 4 MiB Super FX ROM
with FX3 addressing. Building does not start an emulator. Mesen is
recommended for playback. Other emulators need 4 MiB Super FX support.
The extra banks can hold more level data but the in-game geometry,
object and memory limits stay the same. Speed may vary by emulator.
See the [mapper and clock code](https://github.com/SourMesen/Mesen2/blob/bec4fe632cb21ec97ad2b39cd6fdc826ecd02753/Core/SNES/Coprocessors/GSU/Gsu.cpp#L50-L102).
Recording uses the bundled runtime's private controller capture.

## Gameplay controls and XBAND

- Under **Engine > Controls > Controller buttons**, turn on **L + R + Up / Down weapon cycling**. Hold both mapped shoulder buttons to stop movement and turning. Each Up or Down press advances or reverses by one owned weapon. Default PreviewEngine keys are C and V with the arrows. Rebuild an older affected ROM to upgrade its controller code.
- **Engine > Screens and menus > XBAND practice** provides **XBAND level select**. The regular intro and title lead to a separate Mode 7 list with live map names, a skull cursor and the assigned intermission song. Move with Up or Down and confirm with Start or a face button. The timed mode spins after 1 to 99 seconds or when you press Select. Turn **Timer and roulette** off to remove both features and wait for confirmation.
- The list follows the enabled campaign. It uses 1,536 bytes in native ROM bank 1F. This is a one-controller adaptation of `xbmenus.a` without network play. The optional title panel and idle demo are separate choices. The existing multiplayer item, enemy and enemy-free switches still work independently.

## DoomSNESconv

| Option | Where to try it | Engine behavior |
| --- | --- | --- |
| Distance sounds | Engine > Environment > Distance sounds | Choose a shared event, set Near, Middle and Far samples and drag the listener. The 28 event tables in `rlsound3.a` use the volume thresholds in `rlsound2.a`. Global world gain and cutoff still apply. |
| Melee reach | Engine > Weapons > Stock weapons > Fist or Chainsaw | Drag the target or use the arrow keys to vary distance and height. Both tests in `rlweapons3.a` require a value below the limit. Each weapon has its own reach. Both share the height limit. |
| Stock ammo costs | Engine > Weapons > Stock weapons > a gun > Ammunition | Use 0 to 127 rounds per attack and check Full backpack. The firing cost, low-ammo check and fallback selection use the same per-weapon cost in `rlweapons2.a` and `rlweapons3.a`. |
| Solo spawn shuffle | Engine > Screens and menus > XBAND practice > Player start | Keep a spot for the level or roll again after a death. A single-player adaptation of `xbpatches.a` tests deathmatch markers by skill, clearance, hazardous floors and solid occupants. It falls back to Player 1. Enable this before converting a PWAD to keep deathmatch starts. |

## DoomSNESed

Open **View > Map inspection**, click **Inspect** or press **F8**. Choose a
test on the right. Double-click a result to select the line or object for
editing. Close with Esc or F8. These checks use the current map and leave
it unchanged. Test moving actors, doors and unusual geometry in gameplay.

| Inspection | How to use it | Engine behavior |
| --- | --- | --- |
| Monster sight | Left-click an observer and right-click a target. Try the door toggle. | `rlenemies.a` and `rlenemies2.a` use REJECT and a geometry test. The overlay shows the sector bit and estimated blocking crossings at starting heights. |
| Blast cover | Click to place an impact. Shift avoids snapping. Select a result to locate the shield. | `rlradius.a` checks line cover. Native rocket and barrel reach can vary by target slot. The SNES BFG secondary blast skips Player 1 and has no ordinary radius cutoff. |
| Collision grid | Choose an actor, left-click a start and right-click the destination. | `rlmove.a` uses BLOCKMAP cells. Check candidate lines, narrow gaps, headroom and steps in both directions. Straight paths estimate movement before sliding or actor contact. |
| Spawns and capacity | Switch skill and practice rules. Inspect usable starts, missing flags and skipped objects. | `rlobjects.a` and `xbpatches.a` define the object lists. The overlay respects the 84 movable and 180 fixed limits. Regular objects take priority if any skill would lose them to multiplayer extras. |

## Other available options

- DoomSNESconv can mirror the world and automap. The HUD, text and weapons
  stay upright. Use **Engine > Environment > Mirror mode**.
- DoomSNESed can mark supported enemies and pickups **Multiplayer only** and
  preserve that flag in a Doom PWAD export.
- **Automap > Display and behavior** sets the initial zoom and limits
  (`rlautomap.a`, `rlplayer2.a`).
- **Environment > Lighting and shading lookup** exposes the 34 by 256 indexed
  lighting table and staged previews (`rlcolour.a`).
- **Scenery and barrels > Fixed animation** uses one, two or four consecutive
  frames without movable slots (`rlobjects.i`, `rlvobjs.a`, `rlmisc.a`).
- **Added actor or enemy copy > Frames > State transitions** supports timed
  links and holds within validated actor programs (`rlmobjects2.a`).
- **Player > Starting conditions > Startup and respawn > Interaction** sets
  Use reach from 1 to 63 units (`rlobjects.i`, `rluse.a`).
- DoomSNESed offers trigger-to-sector links, action rehearsal on a copy of the
  edited geometry and sampled scene budgets. The source includes `rluse2.a`,
  `rlram7.a`, `rlvobjs.a`, `rltasks.a`, `rlplats.a` and `rltoggles.a`.
  Rehearsals omit live AI and collision. Sampled peaks are estimates.

The [manual](DoomSNESTools-Manual.md) also documents the PAL source inventory.
That inventory covers 17 `usePAL` references in nine files across six areas.
It provides reference material for timing and display work. It does not convert
the cartridge to PAL.

## Additional source-based possibilities

These are candidates for future work. The locations below refer to the
DoomFX source tree. They describe engine behavior to investigate before
adding a control. Each ROM change also needs checks against the retail
binary and the available space in the target bank.

### DoomSNESconv

| Candidate | What the tools do today | Source evidence |
| --- | --- | --- |
| Secret exits and return routes | PWAD conversion changes action 51 to a normal exit. A route editor could choose a secret destination and a return map, with checks for excluded levels. | `rage.a` lines 148–178 handle three secret branches and ordinary progression. |
| Inventory between levels | Starting gear and death settings exist. A separate transition rule could keep or reset health, armor, ammo, equipped weapon and backpack independently. | `rage.a` lines 196–216 copy these fields at a normal level transition. |
| Intermission marker positions | Artwork and screen visibility are editable. A map overlay could let the author drag the location and completed-level markers onto replacement artwork. | `score.a` lines 407–436 and 507–523 use the marker tables at lines 836–882. |
| Story typing speed | Story text, visibility and background can change. The delay per character and the button speed-up rule are still fixed. | `score.a` lines 317–335 and 362–365 control the delay and button response. |
| Random blink timing | Random blink is a sector lighting choice. Separate controls could set the random on-time range and off-time for that effect. | `rllights.a` lines 73–110 read the random table and use one tick for the off phase. |

### DoomSNESed

| Candidate | What the tools do today | Source evidence |
| --- | --- | --- |
| Use-button test | Trigger links and action rehearsal start from a selected line. A new overlay could show what a player at a particular position and facing could actually operate. | `rluse.a` lines 61–134 and 285–364 build the candidate list. `rluse2.a` lines 111–302 check flags, bounds and side. |
| Teleporter ambiguity check | The editor highlights a matching destination and warns when none exists. It could list every matching spot and flag cases where traversal order decides which one wins. | `rlmove7.a` lines 816–832 and 878–955 check direction, search tagged sectors and objects, then set the position and angle. |
| Projectile targeting preview | Map inspection includes monster sight and blast cover. An aiming preview could compare visible targets in the player's central aiming band and highlight the nearest eligible one. | `rlweapons3.a` lines 75–124 and 425–489 filter drawn targets and compare their projected position and distance. |
| Campaign exit audit | Map inspection could list normal and secret exits, the effective next map, unreachable levels and any destination missing from the exported set. | `rage.a` lines 148–190 resolve exits, skip empty levels and check the skill gates. |
