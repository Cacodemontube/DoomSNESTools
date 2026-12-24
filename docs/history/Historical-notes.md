# Historical feature and release notes

These notes preserve earlier documentation and can contain obsolete paths, limitations or instructions. For current instructions use ../DoomSNESTools-Manual.md. Do not follow old security-policy workarounds. The accompanying ZIP preserves the original files byte for byte.


---

## Original file: DOOMSNES-TOOLS-AERO-READABILITY.md

Aero readability update
=======================

Windows Vista Aero and Windows 7 Aero use white editing fields, gray surrounding
surfaces, pale blue selections and dark selection text in both tools. Property
grids, lists and menus follow these colors. Pale text on ordinary light surfaces
is corrected; colored warnings keep their hue while gaining contrast. Dark media
panels retain readable text. Detached combat previews refresh their controls when
selected after a theme change.

Theme changes restore temporary color overrides and preserve later custom color
changes. The accepted glass title bar, tint, transparency and caption buttons have
not been changed. This remains a WinForms approximation of the historic themes.

Verification: 105 contrast/control/theme-switch checks, including actual converter
controls; both executable editor captures and converter Music/Sounds captures;
visual inspection of application-owned rendered images. Automated previews are
muted and stopped. No ROM logic, preview runtime or distributable changes.

The Marine courtyard twitch investigation remains open. The separate installed
door-track flag repair is documented in DOOMSNES-TOOLS-DOOR-CLIPPING.md.


---

## Original file: DOOMSNES-TOOLS-AI-DISTANCES.md

Native AI distances
===================

In DoomSNESconv, open Engine > Objects > Native AI distances.

* Sight distance controls native target acquisition using max(abs(dx),abs(dy)).
  The retail value is 1200 map units. Facing and line-of-sight checks still apply.
* Invisibility distance changes both native acquisition and invisible-target
  attack checks together. The retail value is 96; supported values are 0–127.
* Move / attack decision bound changes the native distance/random decision,
  with retail value 179. It is not a projectile range or an attacks-per-second
  setting. In a stationary, 256-unit Sergeant test, 0 produced more attacks
  than 179; 32767 produced none during the bounded observation.

These controls patch existing instructions without allocating extra ROM space.
They retain the loaded ROM's values as defaults and persist in shared projects.
They require a verified retail-layout engine. Unmapped source-built layouts are
rejected rather than patched at guessed addresses.

These are native player-targeting settings. Friendly actors' explicit species
selection uses its own selector; these controls do not replace that policy or
override docile behavior. Weapon presets, burst settings and projectile travel
remain separate controls.

Source references: rlenemies.i, rlenemies3.a and rlmobjects.a in DoomFX.
The declared edShootDistance constant has no active assembly references and is
not exposed as a working range setting. The shared melee constant also affects
player weapons, so it has not been presented as an enemy-only control.

Verification includes exact-byte export/project replay, bounds and changed-code
rejection, actual UI interaction and seven finite, muted native emulator runs.
This does not constitute a physical-hardware or audible-listening test.


---

## Original file: DOOMSNES-TOOLS-ATTACK-QUEUE.md

# Native enemy attack queue correction

ROM exports with the tools' additional actor or repeat-fire module now correct a native missing-target branch. If a target disappears after an attack is queued, the engine must skip both words of that attack record. Previously it could interpret the action address as an actor, stop the Super FX task early, and render stale geometry. This caused the reproduced brief checkerboard/striped courtyard corruption during Marine combat.

The correction changes one guarded branch operand and consumes no additional ROM space. It preserves actors, weapons, textures and map geometry. Unedited stock ROM exports remain byte-identical. Existing modified ROMs and saved projects receive the correction when exported again; original input files are preserved. Unmapped source-built engine layouts are not patched by this retail-layout correction.

Verification covers ordinary and asset-only exports, project replay, corrected-ROM reimport, unknown-code rejection and a finite native Snes9x combat reproduction at normal Super FX speed. The compiler-generated ROM matches the verified diagnostic correction. A private read-only execution observer confirms that the reproduced invalid execution and wall-bank reads disappear. Tests discard host audio; physical hardware has not been tested.


---

## Original file: DOOMSNES-TOOLS-COMBAT-UPDATE.md

# Combat and preview update

Open `build/DoomSNESconv.exe` for the updated tools. Existing projects should be exported again to receive native fixes. This update keeps SNES Doom's BFG behavior.

## Barrel actors

Converting a barrel to an actor now gives it the native explosion death animation, sound, radius-damage callback and removal. Recognizable old inert default barrels are upgraded when exporting; authored custom death sequences are preserved. In the added actor's properties choose **Death behavior > Barrel explosion** to apply this explicitly. Its **Death blast damage / random rolls** are editable. That native damage word is shared with the actor's ranged/hitscan damage.

## Damage and BFG

* Original enemies: **Engine > Objects > Enemies**, choose an enemy, then **Close attack / Ranged attack**. Melee and hitscan use these fields; projectiles use their own damage.
* Weapons: **Engine > Weapons**, choose a weapon. Projectile weapons also use **Objects > Projectiles** for their impact parameters.
* **Objects > Blast damage and radius** exposes rocket/barrel damage and an optional fixed splash radius in map units. Native splash uses square coordinate bounds and line of sight. Original mode retains the retail range calculation, which depends on the target's object slot. Fixed mode uses one shared radius for ordinary rocket/barrel blasts; BFG's LOS pass remains separate.
* **Objects > BFG secondary blast** exposes the native secondary damage multiplier and random-roll count. Editing the BFG projectile's damage also edits this secondary damage. Direct impact/type, line-of-sight targeting and player immunity are preserved. No PC tracer fan, cone, ray count or ray spread is added.
* The BFG preview has **Overhead** and **Targets** tabs, **Larger view**, and up to20 individually selected original/created enemy targets. Use **Cover** to exclude a target from the example LOS pass. Staged health and damage changes refresh it. The sample RNG start changes example outcomes; displayed ranges come from the ROM's random table. This is a bounded secondary-blast illustration, not full map/AI execution, direct impact, damage boosts or a replay of every RNG consumer in gameplay.

Custom blast random rolls are limited to1..64 to avoid the native signed multiplication overflow. No asset space is allocated for the fixed-radius or BFG damage settings; the BFG prelude uses a guarded existing16-byte alignment gap. Unknown source layouts are rejected rather than overwritten.

## Movement and appearance

* **Player > Weapon bob** has an inverted direction option, including firing bob when enabled. Raising/lowering the weapon remains unchanged.
* The movement scene demonstrates jumping, crouching and looking up/down with their configured native options. In interactive mode PageUp/PageDown look; Run-held look follows the configured movement lock. This lightweight scene is separate from full-ROM Play preview.
* Enemy/created-actor **Appearance > Sprite lighting** offers sector lighting, pulsing glow or full brightness using the original object flags. These shade the sprite; they do not cast light on surrounding geometry.
* Classic green ROM/PWAD inputs now draw their green frame consistently through focus and theme changes.

## Additional source audit

Checked Randal Linden's `doom-fx-reference/source` and the archived `ArchiveBKUP/HD/source`:

| Native feature | Finding |
| --- | --- |
| `rlodfGlow`, `rlodfShine` in `rlobjects.i`; `_TRO2S2400` in `rltraceo2.a` | Newly exposed sprite shading. Glow uses the native repeating light cycle; Shine sets the object's light limits to full brightness. |
| `rlodDiameter`, `rlodHeight` | Native collision dimensions exist, distinct from sprite artwork size. Not newly exposed here: unrestricted size changes need validation against movement/opening/flying and object-grid constraints. |
| `rlodfKill` | Not a safe standalone “counts as kill” option: spawn totals consult this flag, but `rlmobjects3.a` increments the kill count on movable-object death separately. |
| `rlodfProjectile`, `rlodfItem` | Native object classes with dedicated layouts/callbacks; not interchangeable actor abilities. No unsafe type-checkbox conversion added. |
| `debug.a`, `DEBUGSCR`, development switches | Conditional diagnostics/source-build features; their existence does not establish a callable retail-ROM menu or cheat. Existing verified debug/HUD controls remain available. No unverified cheat option added. |
| Native BFG radius branch in `rlradius.a` | LOS-based secondary pass with special player exclusion; not PC40-ray BFG tracers. Preserved. |

This supplements the previous86-switch source audit; it does not claim that every compile-time engine branch is available as a retail-ROM setting. Super Scope remains excluded as requested.

Automated checks include exported ROM/project replay, native GSU damage/range/sway executions, finite public Snes9x gameplay and tool-launched PreviewEngine playback. Host audio was disabled during automated gameplay. Physical hardware and subjective listening are not claimed. A rollback ZIP for the previous executables is recorded in `build/ROLLBACK-LOCATION.txt`; `dist` is unchanged.


---

## Original file: DOOMSNES-TOOLS-DEMO-SOURCE-FINDINGS.md

# Native demo playback

In DoomSNESconv, open **Engine > Screens and menus > Demo playback**.
Create a recording, import a native `DEMO` file, or read the recording already
present in a supported modified ROM. Enable playback to start it after the
title's idle delay. Enabling playback selects title-timeout mode; choosing a
title that waits indefinitely or opens its menu disables the demo while keeping
its recording for later use.

Edit each step's duration and held controller buttons. Steps use native gameplay
input polls, not video frames or milliseconds: playback speed depends on the
engine's input/gameplay rate. This editor authors controller events; it does not
record live play or convert a PC Doom `.lmp` demo. The 4,096-byte limit permits
1,024 duration/button pairs. Recordings must contain at least one step, with a
nonzero 16-bit duration. Start and Select are suppressed during replay.

Playback returns to the ordinary title cycle at the end of the recording,
player death, or a level exit. Real controller or supported mouse activity
interrupts it. Ordinary play remains available after interruption. The current
restoration targets the supported retail-layout USA engine; relocated DoomFX
source-built engines do not have this option mapped yet.

The sequence and native playback helpers consume ROM space. The editor shows
the recording and estimated helper size, and Analyze/Build checks actual bank
placement. A recording that fits the format can still exceed the available ROM
space. Select fewer campaign maps or reduce other imports explicitly if needed;
the compiler does not remove maps automatically. Disabling playback retains the
recording and its allocation so it can be enabled again.

The Original reference button reads the developer's local archive if available,
otherwise asks for the native recording file. No base ROM or recovered recording
is bundled with the tools. The recovered archive recording has 347 pairs, 1,388
bytes, and 2,464 input polls.

## Source findings

The original implementation survives behind disabled source switches:

- `rage.i` sets `useDEMO1` to zero and derives `useDEMO` from it.
- `title.a` initializes demo state and selects it when the title timeout expires.
- `rage.a` conditionally copies `E1M1DEMO` to RAM.
- `rlplayer.a` contains run-length controller recording/playback, separately
  guarded by disabled `RECORDDEMO`; its mode instruction selects recording.
- `rlram1.a` conditionally declares state. `rlram3.a` leaves the proposed
  4,096-byte recording buffer inside an unconditional disabled block.
- The inspected source set does not define the referenced recording labels.
  The full archive supplies `HD2/REALITY2/LEVELS/E1M1/DEMO` instead. It has no
  explicit end marker, so the restored player enforces its exact byte length.
- The retail USA ConvertJOY prefix contains ordinary input conversion without
  this optional playback block. Restoration therefore installs validated native
  helpers and owned WRAM storage rather than flipping a retail feature byte.

Verification includes native CPU and emulator lifecycle tests, ordinary ROM
compilation and project replay, retained audio/input helpers, finite PreviewEngine
title/gameplay cycles, and player-two mouse interruption. The maximum-length
recording has compiler/project checks; these do not claim a complete physical
hardware playback test. Sculptured's source uses the word demo for its logo
animation too; that is separate from controller-driven gameplay playback.


---

## Original file: DOOMSNES-TOOLS-DOOR-CLIPPING.md

Solid door-track clipping correction
===================================

Newly compiled maps no longer mark solid, one-sided door tracks as moving door
segments. Existing converter ROMs are checked when exported from either tool;
the incorrect segment flag is removed automatically, including ROM-only asset
builds. Opening a ROM does not overwrite the source file.

The original DoomFX ripper adds boundary lines to a door's line list, but skips
the segment-door flag when a line has no far sidedef (ripdoom3.asm, DCDR550–680).
The renderer uses that segment flag to choose permanent wall solidity versus
the door's changing line flag (rlsegs4.a, BSL3200). A solid door track must keep
its permanent clipping behavior when the door opens.

The supplied Marine.sfc contains 15 affected segment flags across five doors.
The original USA ROM has no such combinations across its 283 doors. The repair
changes only the affected segment-flag bytes and checksum; it preserves actual
moving-door portals, geometry, textures, actor code, object placements and ROM
size, with no new allocation. A count appears in the storage details report.

Verification covers literal byte scope, original retail byte identity, normal
and ROM-only asset exports, shared-project replay, reimport and newly generated
geometry. Paired stationary/moving native tests retain identical camera and door
timing. The sampled images on those paths were identical, so this correction
alone has not yet been proven to resolve the precise twitch in the supplied
video. That specific geometry investigation remains open.

Relocated source-built layouts are left unchanged by this retail-layout repair.


---

## Original file: DOOMSNES-TOOLS-ENGINE-MUSIC-REFINEMENT.md

# Engine and music refinement



Run `build/DoomSNESconv.exe`. Both tools in `build` are updated; `dist` is unchanged. Existing projects/ROMs need rebuilding for the native bob correction.



## Music: smaller scores at Original sample quality



MIDI metadata, SysEx, modulation, chorus and reverb were already omitted from the native score. They are not consuming SPC RAM. Notes, tempo, note duration/sustain, volume and supported bends remain necessary. Editable source events stay in the project, separately from the native ROM score.



New packing:



* Uses the retail driver's64/128/256-tick waits for long rests, with a proper note release first. Native timing boundaries and complete scores are checked; no extra voices/RAM or driver rewrite.

* Searches repeated phrases with fewer than eight commands, including large native bend streams. Compares this search with the previous search and selects the smaller result.

* Packs the instrument bank after voice admission, omitting instruments that received no notes. Their assignments stay editable. This can recover more RAM for shortened selections without resampling any instrument. The next rebuild prepares assignments again.

* **Music > Conversion > Pack repeated score patterns and long rests** and **Pack only selected instrument samples** control these optimizations. Both default on. Original sample quality remains the default; Half/Quarter remain explicit options from the previous build.



Measured at six voices and Original sample quality, with Auto fit's reported velocity simplification:



| Input | Full source seconds | Previous retained seconds | Updated retained seconds | Updated score bytes / available |

| --- | ---: | ---: | ---: | ---: |

| midi1.mid | 220.78 | 110.30 | 114.16 | 6880 / 6881 |

| midi3.mid | 132.59 | 53.30 | 53.94 | 4983 / 4987 |

| midi4.mid | 162.85 | 64.43 | 99.71 | 5079 / 5079 |

| midi5.mid | 193.99 | 193.99 | 193.99 | 6326 / 6729 |

| midi6.mid | 278.16 | 278.16 | 278.16 | 5664 / 9831 |

| midi7.rmi | 367.49 | 237.34 | 237.34 | 16437 / 16443 |



`midi6` retains its full278.16seconds with eight velocity levels, using5664bytes instead of7164. `midi4` retains about55%more duration than the previous build at Original quality. The actual35used music samples across these six results retain byte-identical native BRR, tuning metadata and loop offsets. There is no bitrate/bandwidth reduction in these Original-quality results.



The first three examples and `midi7` still do not fit their full scores at six voices with all selected native samples. Full-length Half/Quarter/fewer-voice options remain explicit musical tradeoffs. Unsupported metadata cannot be removed a second time to solve that shortage. Pitch-bend precision options remain unchanged; compact native bends use five-cent steps, with calibrated fallback and opt-out.



## Movement simulation



Selecting Jumping, Crouching, Looking up or Looking down now runs the demonstration even when the action is disabled in the source ROM. A clear preview-only message identifies that situation. Interactive mode obeys the actual configured permissions. Demonstrations do not enable actions in the ROM or alter the project. Changing/replaying a selection resets the scene and its camera; existing live artwork and setting refresh remain.



The supplied `movement.mp4` shows the previous gating message at about5seconds and again for Looking up/down. Timer-driven UI tests now check changed camera/feet state and rendered pixels for all four actions.



## Inverted weapon bob



The supplied `bob.sfc` inverted the vertical sine wave but left the ordinary weapon baseline in place, moving the hand above its normal top position. The correction lowers the shared placement baseline by the selected maximum amplitude, retaining the inverted waveform. Ready/firing and raising/lowering use the corrected placement; animation timing, horizontal sway and collision are unchanged. This edits existing ROM bytes and allocates no helper.



Inverted amplitude is0..31 so the protected placement fits the native signed-byte coordinate; ordinary bob remains0..63. The instant movement scene follows the corrected baseline. Existing supported inverted ROMs upgrade on rebuild. Unknown custom placement instructions are rejected rather than overwritten.



Paired public Snes9x and bundled PreviewEngine runs on `bob.sfc` and its rebuilt image preserve player records,health/ammo,weapon state,bob offsets and horizontal placement across all16snapshots. Only vertical placement changes, by17pixels for this ROM. The weapon stays at or below its native top baseline. Additional196608native post-state GSU cases and144task-boundary continuations cover phases,cycles,states and placements. Original non-inverted ROM compilation remains byte-identical.



## Additional engine controls



Original enemies and created actors now expose **Collision bounds > Collision diameter / Collision height**. These edit native `rlodDiameter` and `rlodHeight`, independently of sprite dimensions. The editable diameter range is even2..192map units; height1..128. Large actors may not fit narrow passages. No added ROM allocation is needed for original enemies.



Native GSU diameter and ceiling-height consumers are checked on original and relocated object tables. Tests also cover all nine original enemies,created actors,flight coexistence,legacy mirrors/checksums,invalid ranges,shared-project replay,ROM reopening and the actual converter UI.



The source audit rechecked `rlobjects.i`, movement and floor/ceiling consumers against the reference and archive. Other discussed candidates remain distinct: title/menu/logo flow already has verified controls; `useFLOORS`/`useTEXTURES` select alternate source renderer files and are not demonstrated retail-ROM toggles. Development-only diagnostics remain source-build features. This adds verified controls and does not claim exhaustive Reality Engine parity.



## Delivery and verification



All six supplied songs run through native SPC execution at Original and Quarter quality, with independent note keys,durations,timing and track-stop checks. Repeated bend curves match actual DSP pitch, unchanged native BRR/loops are checked, and six music routes plus an added sound survive exact2MiB ROM/project replay. An original-quality pruned midi4/full midi6 ROM is also checked in public Snes9x at100%Super FX. Automated host audio is disabled/discarded and tests are finite. Physical hardware and subjective listening are not claimed.



The previous build is preserved in the ZIP listed in `build/ROLLBACK-LOCATION.txt`. PreviewEngine and audio DLL binaries are unchanged. Detailed evidence and the delivery receipt are in `build-evidence/engine-music-refinement`.



---

## Original file: DOOMSNES-TOOLS-MAP-OFFSETS.md

Map texture-offset correction
=============================

Reopening a native map now recovers each linedef's horizontal texture offset
from its BSP segments, instead of treating the last split segment's offset as
the linedef's base. Previously, rebuilding geometry could add the split distance
again and shift textures. The segment at the actual linedef start is preferred
to preserve the original tools' rounding; otherwise the nearest segment is used.

This changes offset recovery in both tools. Unedited retail exports retain their
original bytes. Two rebuild/reopen cycles of the supplied Marine map preserve
all 207 segment offsets, coordinates, flags and surfaces. A separate retail check
preserves 15,348 exact origin-segment offsets.

This fixes offset drift during map rebuilding. The courtyard wall twitch shown
in the supplied video remains under investigation; this is not claimed as its
complete fix. No original user ROM is overwritten.


---

## Original file: DOOMSNES-TOOLS-MUSIC-OPTIMIZATION-EXAMPLES.md

# Music optimization examples update



Run `build/DoomSNESconv.exe`. In **Music > Conversion**, leave the packing options enabled, choose a music sample quality, and click **Auto convert / fit**. Reapply settings and export your ROM to receive these changes. Original sample quality remains the default. Lower music sample quality is an explicit choice; auto fit does not silently select it.



## Changes



* Finds longer shared native score phrases and coalesces repeated calls using the original SPC driver's bounded repeat count. Preserves native note keys and lengths; validates call ranges, remapping, volume restoration and relocation.

* Avoids redundant instrument/key and pitch-reset commands. Recolors already admitted notes by instrument when that produces a smaller score. Admitted notes and start/end ticks remain unchanged; physical voice placement and fading-tail interactions can differ. This option can be disabled.

* Packs eligible, initially centered held-note bends in the native pitch stream without restarting their envelopes. Native tuning steps are five cents (up to 2.5-cent bend rounding). Initially bent notes use calibrated DSP commands. Uncheck **Compact native bends** for calibrated precision throughout.

* Adds optional **Half** and **Quarter** music sample quality. These re-encode BRR music samples at lower bandwidth, retain loops, reset loop predictor history and compensate tuning in the native sample metadata. Whole-block loop alignment and low-note safeguards mean the sizes are not exactly half/quarter. Native sample tuning adds up to 2.5-cent rounding. Common sound-effect samples remain unchanged. Original quality preserves BRR data.

* Supports RIFF-wrapped MIDI (`.rmi`) with bounded chunk/padding validation. The import button remains **Import MID / MUS...**. The supplied `midi7.rmi` imports the same source notes, timing and bends as its extracted MIDI data.

* Saves the new controls and sample quality with shared projects and preserves them when rebuilding instrument assignments.



## Measured examples



Auto fit, six-voice budget unless stated; duration in seconds. Same source note-admission/prioritization rules. Full duration does not mean every simultaneous PC note survives the SNES voice limit. Velocity levels may be simplified to fit.



| Input | Full source | Previous, original samples | Updated, original samples | Optional Quarter samples |

| --- | ---: | ---: | ---: | --- |

| midi1.mid | 220.78 | 105.12 | 110.30 | 220.78; 6 voices; 13709/16323 score bytes |

| midi3.mid | 132.59 | 50.37 | 53.30 | 132.59; 6 voices; 15300/15805 score bytes |

| midi4.mid | 162.85 | 63.50 | 64.43 | 162.85; 6 voices; 11413/15313 score bytes |

| midi5.mid | 193.99 | 190.98 | 193.99 | 193.99; 6 voices; 8008/16323 score bytes |

| midi6.mid | 278.16 | 278.16 | 278.16 | 278.16; 6 voices; 7164/16464 score bytes |

| midi7.rmi | 367.49 | Wrapper unsupported | 237.34 | 367.49; 4 voices; 18152/19332 score bytes |



For `midi7.rmi`, enable **Allow fewer voices to keep the full song** with Quarter quality to retain all 367.49 seconds at four voices. The other five examples retain full duration at six voices with Quarter quality. Original quality still cannot retain the full first three examples at six voices. Extra score RAM is not invented, and musical compromises are reported.



## Verification



All six inputs were executed to their stop in the native SPC emulator at Original and Quarter quality. Checks compare independent score events with native note keys, lengths, timing and per-track stops. Additional tests cover actual DSP tuning across guitar/strings/bass/toms/timpani, next-note bend resets, all 61 native sample variants, malformed RIFF/pattern rejection, identical resident-effect PCM, six music routes plus an added sound in a 2 MiB ROM, and exact shared-project replay. The exported first song also plays to its stop in public Snes9x 1.63 at 100% Super FX clock with a live player. Automated host audio is silent and finite. Physical hardware and subjective listening are not claimed.



The converter UI was opened with the saved shared project and all new controls checked. Both installed executable smoke checks and the delivery receipt are recorded in `build-evidence/music-optimization-examples`. The previous build is preserved in the rollback ZIP listed in `build/ROLLBACK-LOCATION.txt`. PreviewEngine, the audio DLL and dist are unchanged.



---

## Original file: DOOMSNES-TOOLS-MUSIC-SIZE-BENDS.md

# MIDI/MUS size and pitch-bend update

In **Music > Conversion**, leave **Pack only selected instrument samples** and **Share repeated native score patterns** enabled, then use **Auto convert / fit**. Both options are saved with the project and can be disabled. Apply settings rebuilds the score; already-exported ROMs need exporting again.

Selected-sample packing removes unused music-bank data and shares identical sample/envelope bytes. It keeps the selected samples at their original quality and reserves the common sound-effect area. Repeated passages use the retail SPC driver's native pattern calls, including a pass-through instrument-remapping entry. The converter validates their addresses, restores the pattern's final volume, forbids nesting/infinite calls, and checks the relevant driver code. No additional SPC RAM or voices are assumed. Adding sound slots also relocates pattern pointers when the music bank moves.

## Results with the supplied files

| Input / settings | Before | Updated |
| --- | --- | --- |
| `midi1.mid`, six-voice auto fit, same instrument choices |73.05 seconds retained |105.12 seconds retained |
| `midi1.mid`, sequence space after selected-sample packing |4,702 bytes |6,729 bytes |
| `midi2.mid`, eight voices, full37.31 seconds with bends |5,988 sequence bytes after handling malformed ignored effects |2,975 sequence bytes |

The full220.78-second `midi1.mid` still does **not** fit with those instruments at six voices. Enabling **Allow fewer voices to keep the full song** fits its full duration at **one voice**, omitting many overlapping notes. This preserves length rather than the whole arrangement. The report states the actual voice count, omitted/shortened notes, dynamics reduction and any duration cap. Choosing smaller instrument samples manually is another possible tradeoff. Levels are not removed automatically to fit music. ROM storage and SPC RAM remain separate limits.

`midi2.mid` contains22 nonstandard255 values for reverb/chorus controllers. Those effects are already unsupported, so those specific sentinel values are now handled with an explicit report instead of rejecting the file. Other malformed MIDI event data is still rejected. All42 captured bend events remain available to conversion; native voice allocation can still omit/shorten overlapping notes.

## Bend refinement

Only notes with an active bend receive bend-control commands. Native compact note commands reduce their size. Bend changes continue sustained notes without retriggering their attack. During a natural release, a note keeps its final bend through the fading tail; pitch resets at the next attack instead of snapping back as soon as the note ends. Timing uses the existing native score clock. This does not add unsupported modulation, SysEx or PC soundbank playback.

## Validation and rollback

Tests play the supplied converted scores through the native SPC core for their complete durations, checking expected note/tie counts and every track's stop timing. Additional tests compare native pattern keys, lengths and timing, inspect bend state during release, reject unsafe calls, and verify ROM/project replay and coexistence with a newly added sound. Existing sample-packing checks retain identical native dry PCM. Automated renders are finite and do not play host audio; physical hardware and subjective listening are not claimed.

The build folder contains the updated tools. `ROLLBACK-LOCATION.txt` records the previous executable backup. `dist` is unchanged.


---

## Original file: DOOMSNES-TOOLS-PALETTE-EFFECTS.md

# Native palette effects

Open **Engine > Player > Palette effects** in DoomSNESconv.

- **Damage and berserk tint (%)** adjusts the engine's eight red palettes.
  These palettes are shared by damage and berserk, so they change together.
- **Pickup tint (%)** adjusts the four yellow pickup palettes.
- **Radiation-suit tint (%)** adjusts the green suit palette.

100 preserves the colors of the loaded ROM. Lower values blend each effect's
colors toward that ROM's normal palette; 0 makes the affected palettes identical
to the normal palette. Suit protection, damage, pickups, power-up duration and
the native palette animation timing are preserved. Editing these settings
changes existing palette bytes and adds no ROM allocation.

Percentages are relative to the loaded ROM, like the weapon-speed controls.
The editable project retains your chosen percentages. Opening an exported ROM
uses its already-modified colors as the new 100% baseline. Use the original base
ROM and saved project to revise the original percentages without compounding.

The source is `rlrgb.a`: RLRGBs contains fourteen 256-color SNES RGB palettes;
RLRGBAnimTable and RLRGBAnims select them for normal, suit, berserk, pickup and
damage effects. The IRQ logic transfers those palettes and retains its original
step durations and restart behavior. This feature verifies both native tables
before changing colors. Relocated source-built engines do not have a verified
mapping for this setting yet.

Verification covers exact exported byte scope, all three groups at several
strengths, default restoration, project replay and actual Engine UI staging.
Two bounded emulator runs verify that gameplay starts and the fourteen palette
banks and animation tables reach their expected CPU RAM locations unchanged.
Those checks do not claim a physical hardware test.


---

## Original file: DOOMSNES-TOOLS-PROJECTS.md

# Shared projects

Both tools use **`.sntproj`** for a complete editable DoomSNESTools project.

In DoomSNESconv, use **Project > Save project** (Ctrl+S) or **Save project as**
(Ctrl+Shift+S). In DoomSNESed, use **File > Open project** or its **Open project**
toolbar button. Open the same saved file in either tool to continue working.

The file contains native editable maps, converter settings and map selection,
staged graphics, converted music and sound samples, text, actor definitions,
engine settings, and a compressed copy of the input PWAD when one was selected.
The original PNG, WAV and MIDI import files are not needed to build from the
saved replacements. The source Doom SNES ROM is kept separately. Its exact
checksum is recorded; if it moves, the tool asks you to locate it.

Saving prepares maps without building a ROM. Object-capacity and native slot
allocation failures can remain in editable map drafts so you can reopen and fix
them before export. Invalid geometry and unsupported input still require fixing.
Building a ROM continues to enforce native engine and storage limits.

A project that begins with stock ROM assets can also acquire map edits.
Editing a map automatically selects the editable-map build path while keeping
staged graphics, audio and engine settings. Opening older shared files with
map edits repairs a leftover asset-only mode flag. Unchanged maps retain the
original asset-only build path.

Once native maps are saved, DoomSNESconv builds those maps. It does not silently
replace DoomSNESed edits by importing the PWAD again. To replace the map data,
use **Project > Reimport PWAD / reset native map edits**. That action keeps staged
assets and engine settings. Map selection is locked until you choose reimport;
the PWAD optimization settings apply when reimporting, rather than rewriting
saved native edits.

**Edit levels** opens a saved shared project directly in DoomSNESed, without a
temporary ROM build. Choose **Save and return** to reload it in DoomSNESconv.
You can also open and save it manually in each tool. If the other tool saved
the same file after you opened it, saving stops to protect its newer changes.
Reopen the latest file, or use Save as to preserve your separate work.

Legacy `.snconv` settings remain importable in DoomSNESconv. Legacy `.sned`
projects remain importable in DoomSNESed and can also be opened from
DoomSNESconv's Project menu. Use Save as to migrate to `.sntproj`.

The shared file is compressed project data, not a playable ROM. Export an `.sfc`
for playtesting or hardware. Project files may contain assets from your source
ROM or WAD; review their contents before distributing them.


---

## Original file: DOOMSNES-TOOLS-WEAPON-LIGHT.md

Native weapon firing light
==========================

Engine > Weapons now exposes Muzzle flash light for the pistol, shotgun,
chaingun, rocket launcher, plasma rifle and BFG. This is the native illumination
applied to the scene when the player fires. It does not hide the firing sprite.

Values are 0–127 native brightness units. Zero disables the lighting pulse for
that weapon. Retail defaults are 8, 16, 8, 16, 24, 32 respectively. The loaded ROM's
values are retained as defaults. Fist and chainsaw have no corresponding native
operand, so an unsupported control is not shown for them.

This changes existing instruction operands without allocating ROM space.
Sound, ammo, damage, projectile choice and animation remain separate settings.
Native wall/floor lighting clamps the adjusted darkness at zero. Verified
retail-layout code is required; unmapped source-built layouts are rejected.

Settings persist in shared projects and compiled ROMs. The combat illustration
continues to show the muzzle sprite; test scene illumination in the game.

Source references: rlweapons3.a for firing-light arguments and native gun/
projectile dispatch; rlmisc2.a for WeaponLight -> LightAdjust; rltracew4.a and
rltracef3.a for clamped wall/floor illumination.

Verification includes six native defaults, exact-byte export scope, no extra ROM
allocation, project replay, reimport, bounds and opcode rejection, actual UI controls,
and native pistol-light counterfactuals in Snes9x 100% and bsnes 800% emulation.
The latter is an emulator-overclock check, not a physical-hardware claim.

This is an additional native setting. It does not claim to repair the reported
door/courtyard geometry twitch,which remains under investigation.


---

## Original file: editor/ACTOR-ITEM-FOLLOWUP.md

# Local development update

- Vista Aero uses a neutral black glass tint; Windows 7 uses a blue glass tint.
  Switching from a maximized standard window to Aero and restoring now keeps
  the isolated glass frame synchronized with the window. Existing borders stay
  in place.
- Engine > Objects > Additional actors includes a staged animation and movement
  preview for the marine and other added actors. Choose a stage or let it cycle.
  It uses the actor's current frames and selected alert, attack, pain, death and
  stepped-movement cues. Hidden previews stop playback. This illustrates the
  configuration; native collision and combat are tested in the game.
- Imported sound samples can be selected for original enemies as well as added
  actors. Original enemy sound dropdowns include Sample entries alongside the
  native distance-based programs. Projectile sounds remain in projectile settings.
  Sound assignments follow sample reordering and persist in saved projects.
- Selecting an item, powerup or ammunition category shows its ROM artwork on
  the right, including staged sprite replacements. Grouped settings show both
  variants, such as a clip and an ammunition box.
- Native looking now publishes projection at a frame boundary. Rebuilding an
  older modified ROM/project upgrades its look helper without increasing its
  ROM allocation. See DOOMSNES-TOOLS-NATIVE-LOOK.md for controls.

This update is for the local build folder. No distributable archive was created.

## Sound and preview follow-up

- Silent actor sound slots remain silent when imported samples are reordered.
  Actor and original-enemy voices, weapon sounds and stepped-movement cues keep
  their assignments when samples are added, reordered or removed. Saved projects
  preserve those choices too.
- Actor previews cache rendered sound cues, keep passive walking continuous,
  and suppress attack cues for docile actors and friendly actors without targets.
  Passive actors remain stationary during idle, pain and death poses.
- Item settings and the additional-actor editor hide unrelated sound controls.

An original Soldier encounter was checked in the native preview runtime: imported
alert, attack, pain and death cues reached the sound driver during gameplay.
This verifies event routing; it does not establish physical-hardware audio quality.
# Easier ranged weapon selection

Select an added Marine or another added actor in Engine > Objects > Additional
actors. The **Ranged weapon** dropdown sits above the properties and preview.
Choose Pistol, Shotgun, Chaingun, Rocket launcher, Plasma rifle or BFG9000.
Selecting one applies that ROM's player-weapon damage, sound and complete
animation timing, including staged weapon changes. The summary shows the preset
defaults; advanced properties can still customize the result.

**Reset weapon defaults** reapplies the selected weapon after manual changes.
**Custom / melee** removes the named preset while retaining the current attack
settings. Melee enablement, friendliness and selected enemy targets are retained
when changing ranged weapons. Merely opening the selector does not change the
actor. Original scenery must first be converted to an actor before these
controls appear.

Click **Firing...** beside the weapon selector to choose:

- **Weapon default**: the existing weapon behavior. Plasma refires while its
  target remains valid; other presets return to native AI after each cycle.
- **Continuous while visible**: repeat the weapon animation while its target
  remains valid and visible, then recover and return to normal AI.
- **Fixed burst**: request 1–16 native attacks, then return to normal AI, which
  decides when to start another burst. Plasma repeats its fast firing segment
  and plays recovery after the last shot. Other weapons retain their full
  cycle, including reload frames.

Firing-mode changes retain manual actor damage, sound, cycle timing and artwork.
Choosing a new weapon or Reset weapon defaults intentionally restores the
weapon's defaults. These options also appear under Attacks in Properties.

Counts describe attack requests, not shotgun pellets or BFG tracers. Native
object limits may prevent projectile spawns, and pain/death may interrupt a
burst. Fixed bursts may finish after a target disappears; continuous fire uses
the native target/line-of-sight refresh path. This is native animation logic,
not extra per-actor RAM counters. Longer bursts use additional ROM script bytes;
Analyze checks the resulting allocation.

Both updated tools can reopen the new firing metadata. Older profiles retain
their default behavior and byte-identical programs. Native animation/target
phase checks and finite gameplay encounters are verified; physical hardware
and every-map playthroughs remain unverified.



---

## Original file: editor/AERO-CAPTION-MOTION.md

# Aero caption behavior



Vista and Windows 7 themes now fade caption-button hover highlights in and out,

including the glow beyond the button. Reversing the pointer direction continues

from the current intensity. Pressed buttons respond immediately. Disabling a

button, hiding it, leaving Aero or closing its window stops the animation timer.

Only caption artwork is blended; client text and controls remain opaque.



The separate glass frame now uses the same activation transition as the main

window. Its black Vista or blue Windows 7 tint and glass sheen fade together

when focus changes, instead of switching instantly. Hidden or closed windows

stop that transition timer.



Caption minimize, maximize/restore and close buttons now use Windows system

commands. This retains normal close cancellation and lets Windows handle its

native window transitions. Transition appearance follows the host Windows

version and its animation settings; this is not a recreated Vista/7 compositor.

Windows 98, XP and Workbench gadget behavior and fonts are unchanged.



The glass implementation has since been replaced by the separate frame described

in DOOMSNES-TOOLS-AERO-ISOLATED-FRAME.md. It is selected automatically on supported

modern Windows. Desktop appearance and historical fidelity still need visual

confirmation; the earlier root-window path remains available as a fallback.



Architecture references: Microsoft's [host backdrop brush documentation](https://learn.microsoft.com/en-us/uwp/api/windows.ui.composition.compositor.createhostbackdropbrush)

and [composition-target layering documentation](https://learn.microsoft.com/en-us/windows/win32/api/dcomp/nf-dcomp-idcompositiondevice-createtargetforhwnd).



---

## Original file: editor/AERO-ISOLATED-FRAME.md

# Aero glass frame

Select **Theme… > Windows Vista Aero** or **Windows 7 Aero**. On supported
modern Windows, the separate glass frame is enabled automatically. No extra
checkbox is required. Other themes and the existing Workbench fonts are unchanged.

The caption and borders now use a separate translucent composition surface.
The main WinForms window covers only the client area, so its GDI background no
longer sits behind the glass. Caption text, icon, button highlights and frame
reflections are drawn over this surface. Normal windows use rounded corners;
maximized windows use a rectangular frame. Vista's maximized caption stays black.
Client controls retain their normal opaque backgrounds, including white ROM and
PWAD fields with black text.

Caption input uses the existing buttons and native main-window commands.
Pressed buttons can be left and re-entered before release; capture loss cancels
the press. Border cursors and drag/resize requests target the main window.
Native modal disabling also disables the separate caption. The frame follows
moving, resizing, hiding, minimizing and handle recreation without reparenting
the client controls. Idle frames have no continuous redraw timer.

**Frost strength** controls the contribution of Windows' host backdrop, not its
blur radius. This architecture is intended to give the backdrop a transparent
base instead of blending over an opaque GDI frame. Actual desktop translucency
and historical Vista/7 visual fidelity still need visual confirmation.

If the separate composition target cannot be initialized, or a supported
rendering error occurs, the window falls back to the previous glass/acrylic
path. A runtime failure suppresses repeated retries until handle recreation.
For developer comparison, `DOOMSNESTOOLS_AERO_ISOLATED_FRAME=0` selects the
previous backend. Original Vista/7 systems retain the native legacy DWM path.

Checks cover both tools, native target lifetime, modal disable/re-enable, theme
switching, handle recreation, caption commands, transparent client artwork and
simulated rendering-failure recovery. Drag/resize command forwarding is checked;
physical pointer-driven native move/size loops and popup-menu selection are not
automated. App-owned artwork captures do not capture or prove the compositor's
actual desktop backdrop. No desktop pixel readback is used.

The previous local build is preserved at the path in `ROLLBACK-LOCATION.txt`.
No new distributable was created.

Architecture references: Microsoft's [host backdrop brush documentation](https://learn.microsoft.com/en-us/uwp/api/windows.ui.composition.compositor.createhostbackdropbrush)
and [composition-target layering documentation](https://learn.microsoft.com/en-us/windows/win32/api/dcomp/nf-dcomp-idcompositiondevice-createtargetforhwnd).


---

## Original file: editor/CAMPAIGN-STORAGE-FIX.md

# v0.01 maintenance build: reclaim unchecked campaign maps

PWAD campaigns now remove original level data from unchecked map slots before
allocating imported graphics, music, sound and text. The fixed SNES map-slot
tables retain tiny valid fallback entries; normal progression still follows
only the selected campaign and ends with the episode 3 story text. A one-map
retail-base test recovers 928,746 bytes from 21 disabled levels while retaining
6,174 bytes of safe slot bookkeeping. Savings vary with the selected slots.

The storage meter and conversion report show the reclaimed space. A standard
ROM remains 2 MiB: the recovered bytes are available inside that ROM rather
than reducing the file size. Individual map limits, SPC RAM and native sample
slot limits still apply.

Disabled maps remain in the source ROM and SNED project so that selecting them
again restores them on the next build. The exported campaign contains neither
their original geometry nor their original objects. Original-ROM asset mode
and ordinary editor projects without a campaign selection preserve every map.

Modified base ROMs retain protected asset allocations and any map allocations
shared with an active slot. Only verified available regions can be reclaimed.
Patch records split at the native allocation and table boundaries.


---

## Original file: editor/CONTROLLER-MAPPING.md

# SNES controller mappings

Open **Engine > Controls > Controller buttons** in DoomSNESconv. Each native
action has a dropdown for its physical SNES button. Select an action to
highlight its assigned button on the controller diagram.

The original USA controls are Y to fire, B to run, A to use, X to cycle weapons,
Start to pause, Select for the automap, directions for movement/turning and
L/R to strafe. B follows the selected **Run button** behavior, including the
existing jumping/crouching options. These bindings refer to SNES buttons;
keyboard bindings in a PC runtime or emulator are configured there.

**Restore native buttons** restores all twelve original bindings. Disabled
bindings and multiple actions on one button are allowed. Keep Pause and menu
navigation reachable if you need them during gameplay.

Mappings apply after the engine starts, including its in-game pause controls.
The startup title and episode/skill selection screens retain native controls.
Existing native single-port mouse detection, displacement and buttons are
preserved. The separate **Controls > Mouse** page adds a controller in port 1
and a SNES mouse in port 2; see **DOOMSNES-TOOLS-NATIVE-MOUSE.md**. Mouse
button/gesture remapping is available on that page. Native mouselook and Run-held
stationary looking remain in development.

The mapping is saved in projects and exported ROMs; importing a modified ROM
restores its installed mappings. Default mappings do not allocate a helper.
Changing a mapping adds a 592-byte native ROM allocation. After installation,
restoring native bindings retains that allocation for safe reload/repacking.
Analyze and the allocation meter include it. Additional options such as the
gameplay HUD need their own space; combinations can exceed the stock ROM's
available capacity. No campaign maps are removed automatically.

The owned loader copies the mapper to WRAM at engine initialization, then
patches the RAM copy of ReadJOY's common store tail. It leaves the ROM copy
unchanged: startup can read input before engine RAM is initialized. The loader
can chain the optional HUD bootstrap, and both dependency links are regenerated
when allocations move. Input interrupts execute the mapper from WRAM while
Super FX owns cartridge ROM.

Validation covers native 65816 input cases, disabled/shared bindings, repeated
conversions between hardware polls, mouse preservation, both helper placement
orders, dirty-RAM loading, ROM/project persistence and actual PreviewEngine
gameplay with a remapped fire button. A high-detail fixture also checks the
HUD clock through pause/resume. These are native CPU/GSU runtime checks; they
are not a claim of testing on physical SNES hardware.


---

## Original file: editor/DEMO-SOURCE-FINDINGS.md

# Demo playback source findings

The DoomFX source still contains demo playback and recording code. It is not
an enabled retail-ROM feature that can be restored by flipping one byte.

- `rage.i:52` sets `useDEMO1` to zero and derives `useDEMO` from it.
- `title.a:114–143` has optional demo state initialization and marks demo mode
  when the title timeout expires. That supports the intended idle-attract use.
- `rage.a:87–96` has optional copying of an `E1M1DEMO` recording into RAM.
- `rlplayer.a:326–374` has run-length joystick recording and playback. Records
  contain a duration word and a joystick-state word. This block is guarded by
  `RECORDDEMO`, which is disabled in `rlinc.i:20`.
- `rlram1.a:103–110` conditionally declares demo state variables.
- `rlram3.a:86–92` puts the 4,096-byte recording buffer inside an unconditional
  `ifn 0`, so that buffer is not allocated in this source configuration.
- The referenced `E1M1DEMO`/`E1M1DEMOE` labels are not defined in the inspected
  source set. A recording was subsequently found in the full archive at
  `HD2/REALITY2/LEVELS/E1M1/DEMO`: 1,388 bytes, comprising 347 little-endian
  duration/joystick word pairs. Every duration is nonzero; their sum is 2,464
  input polls. Poll counts are not a guarantee of duration in video frames.
  The file contains no explicit end record, so a restored player must enforce
  its byte length. It fits inside the proposed 4,096-byte buffer.
- The native USA ROM's verified ConvertJOY prefix goes directly to ordinary
  controller conversion, without the demo recording/playback block.
- Even with `useDEMO1` enabled, the input block is separately guarded by
  `RECORDDEMO`, and its mode instruction currently selects recording (`1`),
  not playback (`0`). These switches and the missing buffer must be reconciled.

The archive copy in `ArchiveBKUP/HD/source` contains the same disabled flags
and source paths. The original recording is recoverable, but restoring
attract-mode playback still needs verified RAM ownership, deterministic timing,
safe end-of-recording handling,
button interruption and a return to the title. No demo-playback toggle is
exposed by this update.

The references above were checked against the local DoomFX source and full
archive. “Demo” in `sculpt.a` refers to its logo light animation, not gameplay
recording/playback.


---

## Original file: editor/GAMEPLAY-HUD.md

# Gameplay counters and native diagnostics

Open **Engine → HUD counters** in DoomSNESconv. Enable any combination of:

- Frame rate (FPS) and engine frame number.
- Level timer, displayed as **HH:MM:SS.mmm**.
- Enemies killed and enemies left.
- Secrets found and secrets left.

Turn **Show milliseconds** off for **HH:MM:SS**. The private timer resets at
level start/restart and pauses with the engine. It continues counting hours
beyond the original game's 59:59 timer without changing that timer or the
intermission statistics. Milliseconds update at native video-tick resolution,
approximately 16.7 ms with the USA engine's 60-tick clock. Hours have at least
two digits and can expand to five; the private hour word wraps after 65,536 hours.

**Engine → Debug** offers live allocated-object count, active-task count and
player X/Y/Z coordinates, using the corresponding DoomFX diagnostic values.
It does not enable compiled-out assertions, wireframe or cheat handlers.

Everything uses the small in-game message font, including a replacement staged
under Graphics. The ordinary pickup-message row remains above the counters.
Counters are hidden in the automap. More displayed rows require additional
Super FX drawing time; enable only the counters you need.

FPS is 60 divided by native elapsed video ticks per rendered frame. **Show FPS
decimals** displays two rounded decimal places; turn it off for the legacy
integer display. It does not increase native timing resolution.
The engine frame number is its generation counter, which resets at 61,440.
Enemies left uses initial kill total minus kills, clamped to zero; it is not
a scan of respawned enemies. These overlays do not change gameplay statistics.

All display switches default off. Milliseconds default on for an enabled timer.
The shared helper reserves **2,704 native ROM bytes**, counted by Analyze and
the allocation meter. Its allocation is retained when counters are disabled.
Projects and modified ROMs retain the selected settings.

The clock interrupt routines execute from a reserved WRAM area, copied during
the existing engine initialization while cartridge ROM is accessible. They
are not executed from cartridge ROM while Super FX owns that bus. Source
reference: DoomFX rlirq.a, rlinit.a, rlram0.a, rlram2.a, rlram7.a, rltext.a and
rldraw2.a. The small font is read from the user's ROM; no game font is bundled.

Native clock and indexed-font checks, ROM/project reopen tests and actual
PreviewEngine gameplay/pause/resume runs cover retail and the existing FX1
high-detail/automap test image. Relocated source-engine mappings are not enabled.


---

## Original file: editor/LEVEL-EDIT-HANDOFF.md

# Editing levels between DoomSNESconv and DoomSNESed

Choose your ROM, optional PWAD, campaign levels and staged settings in DoomSNESconv. Click **Edit levels...** beside the build controls. The converter first verifies and stages the current campaign, including actor definitions, graphics, music, sounds and engine settings. Choose the level to open.

DoomSNESed opens the exact staged project against its original base ROM. It does not restore an unrelated last-applied project. Edit the level and click **Save and return**, or save with Ctrl+S and close the editor. DoomSNESconv then imports the saved map changes. Its Analyze and Build ROM actions use those changes, including when a PWAD level moves to another native allocation slot. Native geometry and allocation checks still apply; the handoff does not bypass ROM limits.

Engine, graphics, text, actor definitions and audio continue to come from DoomSNESconv. This handoff returns map edits, rather than replacing those settings with an older editor snapshot. A fixed ROM/PWAD identity prevents edits being applied to the wrong input. If you change either input, restore it or use **Discard level edits** before building another project.

Returned map edits are included when saving a `.snconv` setup. Saved editor `.sned` projects and session files remain in `preview-runtime/editor/level-edit-sessions` for recovery. Closing without saving returns the last saved map state. Discarding returned edits does not remove these saved files.

For tooling, the editor also accepts `DoomSNESed.exe --rom "base.sfc" --project "campaign.sned" --map 0`. The map value is the internal slot (0–21), not the PC map name. The base ROM must exactly match the project.


---

## Original file: editor/MAP-CLIPBOARD.md

# Map copy and paste

In DoomSNESed's 2D view, select things, vertices, linedefs or sectors and press **Ctrl+C**. Move the pointer to the desired location and press **Ctrl+V**. These shortcuts work in all three control profiles. The Edit menu also contains the commands. Text fields keep their normal text editing, and 3D texture copying remains separate.

Use Ctrl+click or the selection list to select multiple elements. A sector copy includes its boundary lines and contained objects. Portals between copied sectors remain portals; an edge adjoining a sector outside the selection becomes a solid boundary. A vertex copy includes lines whose two endpoints are selected. A linedef copy carries its surfaces, sector properties, offsets and actions. Partial outlines remain drafts and must form valid closed sectors before compiling.

Pasted geometry receives independent vertices, faces and sectors. Nonzero line/sector tags are remapped together to unused values so a copied switch or moving floor does not operate the original. Links outside the copied selection are not copied. The single-player start is excluded from copies. Object types, skill flags and facing are retained, including additional actors available in the current project.

The selection is centered at the pointer position. A paste is one undo step; use **Ctrl+Z** and **Ctrl+Y** to undo or redo it. The pasted elements remain selected. Use **F5** to check geometry and native ROM allocation limits. Paste does not merge overlapping regions automatically.

Map selections can use the Windows clipboard between editors using the same base ROM. If Windows temporarily denies clipboard access, the originating editor retains a session copy. Different ROM identities, coordinate overflow, exhausted tags and native draft geometry limits are rejected without changing the map.


---

## Original file: editor/MOVEMENT-PREVIEW.md

# Focused movement scene

Engine → Player → Movement, View bob, Weapon bob, and Controls → Run button use
a built-in room with four walls. The tools include its geometry.
No ROM, game artwork, music, or campaign maps are bundled with that scene.
Walls, palette and weapon graphics come from the loaded ROM and staged edits.
The campaign's own map changes do not replace this reference room.

The scene starts directly in the same editing renderer used by sky and
environment previews. It does not build a temporary ROM, boot the game, start
PreviewEngine.exe, or create an embedded game window. Automatic walk, run, turn,
jump and crouch demonstrations finish after 12 seconds. Replay repeats them.
Scene WAD lets you choose another classic Doom 1 PWAD as the reference room.

Interactive mode runs until Stop or leaving the pane. Click the scene first:
WASD moves/strafes, arrows move/turn, Shift runs, Space jumps when enabled, and
Ctrl crouches when enabled. Enable jump/crouch under Controls → Run button.

The lightweight model responds to movement scale, walking/running caps,
momentum and stopping, gravity, air control, stance/view height and bob settings.
It uses scene collision and actual camera coordinates; it is not an image pan.
Weapon bob and camera bob are independent. Staged wall/weapon art is refreshed.

This focused model is an editing aid, not execution of the ROM's native physics.
Its stepping and projection can differ from gameplay. Use Play preview for full
native ROM validation. Environmental actors, combat and scripted map actions
are outside this movement scene's simulation.


---

## Original file: editor/MUSIC-TRANSITION-FIX.md

# v0.01 maintenance build: music transitions and sky selection

Mixed MIDI/MUS instrument banks used to overwrite shared SPC waveform,
instrument, envelope and song directories. Retail title/intermission and level
modules upload only their own changes to those tables, leaving some imported
pointers active. Each module now restores a shared baseline before its normal
uploads. One baseline chunk is reused across the module lists (raw for native campaign

patch compatibility, compressed for ROM-only packing);
contiguous uploads are grouped and superseded lists are discarded before ROM
allocation. Original tunes and imported note data are preserved.

Reopening an older converter ROM and exporting it repairs missing table resets
without requiring the original MIDI or PWAD. Keep a backup of your original ROM.
Opening a SNED project with its original base ROM and exporting also applies the
repair. A repaired DSE should be used with the same base ROM as its project.

Importing another score or opening instrument assignments now stops any active
preview first. Sample playback and its stream are disposed on Stop, preventing
an old preview from remaining active while selecting another instrument.

The ceiling colour picker lists Sky (255) first and shows a sky thumbnail.
The property dropdown labels it `255 / Sky`. Floors remain colour-only because
the native engine does not support a sky floor.

Validation includes the supplied Water World fixture, all 20 original music
module transitions, exact clean-versus-transition title/intermission PCM,
16 repeated Water World conversions and 40 muted Windows audio start/stop
cycles. These are software tests; physical SNES hardware has not been tested.


---

## Original file: editor/NATIVE-ACTIONS-AND-FLIGHT.md

# Native actions and actor flight

These controls are in DoomSNESconv's Engine tab. They use verified callbacks
and operands from the native USA engine. Relocated source builds or engines
whose handlers have been changed may be rejected rather than patched blindly.

## Actions

**Actions / Linedef actions** lists all implemented use/crossing action IDs
found in the DoomFX dispatch tables, including the previously missing action
103 (tagged open-and-stay door, use once). Select an action to inspect its
usage and shared movement/timing parameters.

Compatible action families expose **Repeatable activation**. Tagged Use door
actions 29, 61, 63 and 103 additionally expose **Tagged door behavior**:
open-and-stay or open/wait/close. This edits the definition for that action ID,
so every linedef using it changes. Tags, activation method, floor destination
and other native family rules remain in effect. Unsupported combinations are
read-only or hidden. Map editors mark modified definitions in the action list.
This is not a general scripting language or an implementation of missing PC
Doom/Boom actions.

**Actions / Sector actions / Custom sector slot 6, 10, 14 or 15** combines a
native damage routine with no lighting, random flicker, fast/slow strobe, or
glow. Configured slots appear in the sector action dropdown after loading the
ROM. These reuse unused dispatch entries and need no extra ROM allocation.
Lighting still uses the engine's 48-task limit; the compiler counts these new
effects too. Custom strobe starting phases can differ from stock effects.
Secret counting stays with native sector action 9.

**Actions / Sector actions / Damage amounts** changes the shared low, medium
and high damage arguments (0–127 health points). These affect stock and custom
sectors using those routines. Native timing, grounding, armor and protective
suit rules remain. The exit-damage routine retains its separate native rules.

## Flying actors

Original enemies and additional actors expose **Flying / hovering** in their
movement properties. This enables native Cacodemon-style floating movement,
not free-form flight: spawn height is 32 units above the floor, followed by the
native vertical pursuit and opening checks. Speed and AI remain independently
editable. The preview displays hovering and falling.

For ordinary death behavior, enabling flight also selects falling on death.
Original enemies expose a separate **Fall to floor when killed** switch;
additional actors use **Death behavior / Cacodemon fall**. Boss/disappearance
callbacks are preserved when flight is enabled. Replacing a boss death callback
explicitly can remove its boss event. A killed falling actor becomes a normal
nonsolid corpse once it reaches the floor.

## Source audit

The audit added three previously unexposed sector damage operands, native
linedef action 103, compatible once/repeat and tagged-door callback variants,
four unused sector dispatch slots, and original-enemy floating flags/death
behavior. References in the local DoomFX source:

- `rluse2.a`: `_RLUseCode`, `_URDoorOpenOnce`, `_URDoors` and use callbacks.
- `rlmove7.a`: `_RLTriggerCode` and crossing callbacks.
- `rlsectors.a` and `rllights.a`: sector dispatch, damage and lighting tasks.
- `rlobjects.i`, `rlobjects.a`, `rlmobjects3.a`, `rlenemies4.a`: float flag,
  spawning and vertical movement.
- `rlmobjects2.a`, `objdata3.a`: native falling corpse callback.

Existing Environment controls already expose door/lift waits and movement,
floor/stair/ceiling/crusher movement, crusher damage and lighting cadence.
Demo recording/playback is disabled source code rather than an immediately
usable retail setting; see `DEMO-SOURCE-FINDINGS.md` for the recovered recording
and the integration still required to restore attract-mode playback.


---

## Original file: editor/NATIVE-LOOK-DEVELOPMENT.md

# Native vertical look development

Status: private development graphs, not an enabled ROM feature or a new
setting in the installed tools. The working build remains in `build`.

PreviewEngine's modern mouse look changes the host presentation renderer. A
SNES ROM needs its own input, projection, memory publication and reset paths.
Moving the player's physical Z or scrolling the finished picture alone would
not implement the requested coherent pseudo vertical look.

## Source references and projection

Randal Linden's DoomFX source supplies these native projection centres:

* `rltracew2.a`: bottom and top projection in the wall preplot/clip pass.
* `rltracew3.a`: wall texture origin and clipping projection.
* `rltraceo.a`: sprite bottom projection and clipping.
* `rltracef3.a`: per-scanline inverse slope lookup for floor lighting.
* `mkray.c`: the inverse slope table generator.

The retail integer centre operand is `(144-1)/2`, or 71. The inverse slope
table has two adjacent centre rows and no division by zero. Its generated
144-word window matches the complete original USA ROM table exactly.
The prototype extends both ends of that table for offsets from -42 to +42.

`NativeLookProjectionCode` binds only the four declared centre operands. Its
dynamic variant replaces each immediate load with a flag-preserving GSU LMS
word load and relocates internal branch/return/loop addresses. It preserves
the audited native overlapping instruction entries. Unsafe replacements,
bank overflow and branches that no longer fit are rejected. The supplied
short-page word is a test parameter; this does not establish RAM ownership.

## Input primitive

`NativeLookInputCode` consumes the existing signed native mouse-Y velocity,
retains quarter-pixel pitch, clamps to +/-42 pixels, supports inversion and
publishes the matching integer horizon and inverse-slope window offset.
It preserves registers, status flags (including decimal mode) and the caller's
stack. It requires a valid initial pitch and caller-owned WRAM cells. The
test's D6/1FC addresses are synthetic fixtures, not a reserved loader format.
In particular, 1FC is already the high-detail renderer's phase-continuation
offset; it must not be adopted as the live horizon slot. Source layout checks
must also account for the context snapshot/restore ranges before choosing a
different tail word.

## Verification scope

Static and RAM-fed native GSU tests independently compare complete RAM
results for normal-wall preplots, texture-linked wall plots and sprite trace
graphs. They cover low/high layouts, source symbol layouts, placement,
two clock modes, clipping, fractional scales, texture splitting and sprite
occlusion. Native 65C816 tests cover every legal quarter-pixel pitch and raw
mouse-Y packet with inversion, register widths and decimal status variations.
Default generated graphs are also compared byte-for-byte against the
installed tools. Evidence is under `build-evidence/ui-v002/native-look-projection`.

The expanded preplot model caught a previously unexercised native bottom-edge
discard at row 142; its expectation now follows the source's subtract,
increment and signed-branch sequence. Wall plot consumer fixtures must obey
the preceding visibility pass's contract: a nonempty preplot cannot have its
projected bottom above its clipping top.

Still required before exposure: verified persistent RAM ownership; native
input routing and Run-held movement/momentum suppression; once-per-update
publication while the SNES owns SRAM; floor-slope and sky alignment; complete
low/high renderer integration; reset, level, pause and save-state behavior;
ROM/project persistence and repacking; full gameplay and installed UI checks.
These tests do not establish physical SNES hardware compatibility or complete
mouselook gameplay.

## Live data publication and complete renderer graphs

The source's `_RLSwapRLXVars2` in `rlirq.a` gives the SNES CPU cartridge RAM
while Super FX retains cartridge ROM. Consequently the IRQ publication helper
must not fetch the extended table from ROM. `NativeLookPublicationCode.Stage`
copies all 456 bytes to WRAM at startup while the CPU owns ROM. `Build` then
copies the appropriate 288-byte window from WRAM to the original slope cache
at SRAM 0200..031F and publishes the horizon. CPU tests forbid cartridge ROM
reads during publication and check startup staging separately.

`RendererSessionProgram.BuildPackedPair` now accepts an optional horizon word
and includes the added instructions in its seed before resolving packed
addresses. The default remains byte-for-byte compatible with the installed
program. Four wall/sprite loads and sky adjustment add 13 instruction bytes
before alignment. The sky adjustment samples the native panorama at
`screenY - lookOffset`, including the original wrapping behavior, while
leaving output pixel coordinates unchanged.

Complete native phase comparisons use a captured E1M1 scene, sixteen headings,
both clock modes, paired/shared banks, and legacy/bounded floor profiles.
Zero-look paths compare against the ordinary renderer; shifted paths compare
packed against fixed-address graphs at -42, -21, 0, 21 and 42 pixels. The tests
check each original build/draw phase, the full game short page, horizon
preservation, visible framebuffer bytes and changed output for nonzero look.
This verifies static-scene integration, not moving gameplay or the live IRQ
installation. Independent floor-lighting and sky tests cover all 85 integer
offsets. Results are in the same evidence folder.

## Run-held controls and collision movement

`PlayerBoostMovementCode` already owns the native movement call at 03FA.
`NativeLookFreezeCode` avoids replacing that hook. It intercepts the shared
`rlmove.a` velocity read at 1FF3, identifies the live player through
`MPPlayerObject`, and clears both complete fixed-point velocities when logical
Run is held. Native movement, collision, gravity and friction then continue.
Every boost sweep passes through this read, so accumulated momentum cannot
carry the player forward through an extra sweep. Other objects and dead
players follow the ordinary velocity-read path. R3/R13 are scratch at this
point; live coordinate and caller registers are retained.

Native tests cover velocity boundaries, all signed VX values, guards, two
helper banks, and complete collision/boost execution at three E1M1 positions.
The latter explicitly checks fixed XY and zero fractional momentum during
hold, movement release and re-hold, falling, one native gravity call per frame,
and factors 1..4 against an independent repeated-native-movement oracle.
Boost hook ownership validation remains intact.

`NativeLookControlsCode.Collect` combines mouse quarter-pixel deltas with
Run-held pad Up/Down input. Pad motion scales with native elapsed VBlanks;
opposite pad directions cancel their contribution. Inversion applies only to
mouse motion. With continuous mouselook off, mouse motion changes pitch only
while Run-held looking is active and keeps its normal forward/backward role
outside that mode.

The WRAM converter temporarily masks pad forward/backward/strafe input while
looking, restores the original raw pad afterward, retains Left/Right turning
and action buttons, and prevents mouse Y from also adding forward movement
when continuous mouselook is selected. Existing button/gesture mappings remain
active. With both look options off, the generated converter is exactly the
existing converter. `BuildQuarter` samples the combined delta with signed
overflow protection and the same pitch limit/rounding as the mouse sampler.

These are verified native primitives and collision replays. Owned low/high ROM
installation, the live polling/IRQ chain, reset/save/pause behavior, project
persistence and UI exposure are still pending. No new look control is yet
available in the installed build.

Private movement ownership now has a strict Kind 57 allocation, regenerated
cross-bank bridges and atomic install/move/remove operations. Its 68 checks
cover corruption, overlapping relocations, modified-ROM reopening, same-base
project replay and the generic asset compactor. The actual owned payload also
passed 136,112 native velocity cases. This allocation is not yet a complete
look-setting installer.

The retail low-detail two-pixel floor/sky routine can now be cloned with a
dynamic sky horizon. All 197,200 native mixed-span cases passed an independent
14,590,080-pixel model across every supported look offset, both native clock
modes and eight placements. Output coordinates, native dithering and return
bank are preserved. This establishes the span primitive; the complete graph
composition is described below, and its ownership remains pending. See
`owned-floor-verification.json` in private build evidence.

Update: `NativeLookLowProgram` now connects four original graph entries to
cloned prewall, wall-plot, object-trace and low-detail floor/sky routines.
It preserves the original CPU scheduler and six native phase entries. Across
three placements, sixteen view angles and two clock modes, its normal horizon
matches the unmodified retail ROM's game short page and visible pixels after
every phase. Four tilted horizons also match separately placed fixed-projection
references, producing five distinct aggregate frames. This is 2,880 phase
comparisons and 29,859,840 compared framebuffer bytes. The floor/sky reference
uses the same dynamic horizon primitive; its independent span model is the
separate 197,200-case test above. These are captured static-scene tests, not
live input or gameplay validation. Allocation ownership for the four hooks,
CPU bootstrap/publication, reset/pause/save integration and UI remain pending.

Private Kind 58 now owns the four low-detail hooks and cloned code as one
allocation. Its 153 checks cover strict corruption rejection, atomic failure,
bank boundaries, odd/even placement, relocation/removal, modified-ROM reopen,
same-owned-base project replay, media repacking and coexistence/repacking with
the Kind 57 movement gate. Code and hooks extracted from the actual saved,
repacked and odd-address relocated ROMs passed another 2,880 native phase
comparisons against the retail-zero/fixed-projection references. Their five
aggregate frames match the earlier renderer proof. Native execution retains
stock media for the captured scene; it is not full gameplay of those modified
ROMs. These private ROMs do not yet initialize/publish the live look state and
are not test builds for users. See `low-owned/verification.json` in evidence.
The coordinated CPU owner, high-detail ownership update, UI and live-gameplay
checks remain pending.

`NativeLookLifecycleCode` composes the CPU-side primitives using verified
retail lifecycle fields (`RLFlags` 0x2b and `IRQTPhase` 0x2d from `rlram0.a`,
confirmed against retail instructions). Mouse packets are accumulated in WRAM
at each poll, with signed saturation and the Run/inversion settings. Paused
or menu polls discard pending motion without touching SRAM. The frame helper
checks the running/menu state and live player, adds elapsed-frame-scaled pad
look once, samples the pitch, clears consumed deltas, and publishes from WRAM
while the CPU owns SRAM. It then invokes the original mouse yaw/FPS mirror.
Initialization writes CPU state only; it does not assume SRAM ownership.

The composed routines passed 129,024 accumulation cases, 64,512 frame and
publication cases, 192 initialization cases and 144 consecutive poll/frame/menu
sequences. The latter explicitly cover multiple packets per frame, no repeated
consumption in a second frame and discarded menu motion on resume. Live helper
tests forbid cartridge-ROM reads; poll tests also forbid SRAM access. These
checks supply lifecycle states to a native CPU interpreter. The actual loader,
poll hook, reset chain and save/gameplay integration are not installed yet.
See `lifecycle/verification.json` in private evidence.

`NativeLookBootstrapCode` now stages the look helpers and extended table during
startup, overrides only the gameplay WRAM hooks and initializes CPU look state.
Controller-only look avoids polling a mouse. The reset wrapper resets look
state before the existing mouse/HUD/native reset chain. The unchanged entry
offset is a local jump to the expanded startup routine.

Mouse loader versions 5..8 own this expanded 3,120-byte allocation, carrying
look flags and default/custom active/inactive mouse profiles. Existing
versions 1..4 retain their 816-byte layout. Coordinated relocation, dependency
updates and media packing preserve the variable size and look flags. Tests
cover 1,671 metadata/ownership checks, 11 real media-packing/reopening/same-base
project checks, 640 native startup cases and 640 comparisons against the
original reset chain. All native fixtures have validated ownership records
and predecessor dependencies. Legacy profiles still pass 237 managed and
1,024 native loader cases. See `bootstrap-owned/verification.json`.

These are private components. The single settings installer still must
coordinate CPU/low-detail/high-detail/movement ownership, removal and UI state.
The runtime desktop adapter also needs to recognize the new loader versions
before complete mouse gameplay testing. No user look option or new installed
build is claimed by these proofs.

Update: the private PreviewEngine desktop adapter now recognizes active look
loader versions 5/7 as well as legacy 1/3. It rejects inactive/even versions,
invalid size/mode/profile metadata, reserved bytes and out-of-range records.
The saved/repacked ROMs and legacy base pass 4,893 deterministic adapter checks;
existing controller lifetime/peek/commit and concurrent strafe/turn tests pass.
The private runtime was rebuilt. This verifies selection and capture lifecycle
with deterministic SDL sources, not physical mouse usability or complete native
look gameplay. See `runtime-adapter/verification.json` in private evidence.

`NativeLookLowPackage` now coordinates CPU, low-detail renderer and optional
Run-look movement ownership atomically, retaining controller/HUD/mouse choices.
Removal restores the native renderer/movement code and a legacy mouse loader,
returning the unused spans. Its 329 checks include fresh/legacy inputs, all
dependency combinations, mode/inversion/custom actions, ownership conflicts,
unknown hooks, a late staged failure without mutation, and removal. A separate
11-check test uses genuine compactor free pools for a one-map base, repacks the
combined package to 2MiB, reopens it, replays a same-base project, repacks again,
removes the package and recompiles the removed ROM. Existing high-detail owners
are explicitly rejected until the coordinated high-detail variant is ready.

The actual saved ROM then passed finite PreviewEngine gameplay: boot horizon
71; native serial mouse packets changed pitch from 0 to 48 quarter-pixels;
Run-held pad look changed it through 104 to 168 while XY stayed fixed and both
velocities cleared; release stayed fixed. Save/load restored pitch 96 after a
change to 45. Mouse motion during the native pause menu did not affect pitch
after resume. Selecting native Restart level reset CPU and GSU horizon to 71
and pitch to 0. The host exited through script quit. These are native ROM
execution and app-owned frame dumps, not desktop captures or a hardware test.
See `low-package/verification.json`. The final media rebuild is byte-identical
to the ROM used in that live run. Full-stock allocation, high-detail integration,
user settings/UI and broader map/FX/behavior coverage remain pending.

`NativeLookLowPlanner` reserves the constrained CPU block before ordinary asset
packing fragments its bank. It stages the target and restores compiler blocks,
budget, project graphics/build preferences and free spans on failure. Its
positive eleven-check path uses the smaller-campaign base, including a failure
after reservation. That ROM still has 22 records through fallback aliases;
record count alone does not establish retention of the original campaign.

The separate full-stock mouse base retains all 22 original maps with identical
vertex/wall/face/sector/object content. Native asset building plus lossless
compaction is required; simply enabling the compaction flag without asset-build
mode does not authorize the existing reservation path. Adding the complete look
package to that full-stock base still fails: the current report is at least
3,056 bytes short before the relocated sound table. Reserving first solves
fragmentation on the smaller fixture but does not solve this total-size limit.
No maps were removed to make it pass. Compacting the duplicated/padded CPU
loader and renderer storage is the next step. See `planner-verification.json`.

Compact CPU loader versions 9..12 now retain only the last copy of each WRAM
helper and pack their source bytes around the unchanged entry stub. Largest
helpers are placed first; otherwise a helper crossing the stub left enough
fragmentation to exceed the compact budget. The body is 1,888 bytes and the
owned allocation is 1,936 bytes, saving 1,184 versus versions 5..8. Large layouts
remain readable and byte-exact across all 80 old fixture files. Final executed
helper byte sets are identical for all 40 configuration fixtures.

Compact startup/reset passes 640 native cases each, compact and large metadata
ownership pass 1,671 checks each, and legacy/large/compact runtime selection
passes 9,051 deterministic adapter checks. The compact package also passes
smaller-campaign allocation/recompile/rollback and finite native gameplay with
mouse/pad look, fixed XY, pause/resume, format11 save/load and level restart.
Those tests use a smaller campaign with fallback map records, not all original
map geometry. The true full-campaign test still fails, now at least 1,872 bytes
short before the sound table. Renderer storage compaction and reuse of existing
CPU ownership remain candidates; no maps have been removed to make it pass.
See `compact-bootstrap/verification.json`. No updated user build is claimed.

The inline low-detail renderer now uses audited original code/alignment spans:
prewalls fit by trimming an unreachable ten-byte tail; wall/object routines
consume one zero alignment byte each; sky sampling consumes nine. An eight-byte
marker in the unused prewall tail points to a 48-byte Kind 59 metadata record.
All four windows and the metadata/marker are strictly regenerated on read;
relocation only changes metadata and the marker. Removal restores every native
window and alignment byte. This saves 1,550 bytes versus the cloned renderer.
Five-horizon native phase tests pass 2,880 comparisons, matching the prior
renderer's aggregate frame hashes. Metadata ownership passes 185 checks and
the atomic package passes 329; the previous package still passes 329.

After that saving, the full original campaign was still 322 bytes short before
the sound table because the trial pack retained both old and replacement CPU
loaders. The planner now retires the validated legacy CPU owner only in its
private staged ROM, restores its predecessor entry, and reclaims that owned
span before reserving the replacement. It preserves the input profile in a
private detached handoff and commits only after the complete package validates.
Failure restores target/compiler/budget/free spans and project preferences.

The complete low-detail look package now fits the full original campaign in
2,097,152 bytes. Direct comparison with the original USA ROM verifies all 22
maps' vertices/walls/faces/sectors/objects; 295 world images (1,238,458 pixels),
256 palette entries, 48 decoded SPC module images, 36 sample records and five
screen bitmaps remain identical. Finite PreviewEngine gameplay on that exact
ROM passes E1M1 mouse and stationary Run-held look, release, format11 save/load,
paused-input discard/resume and native level restart. It does not prove every
map/FX/behavior combination or hardware execution. High-detail ownership and
user-facing settings remain pending. See `inline-program/verification.json`.

High-detail look now has strict version-6 ownership. Its packed drawing graph
grows by 12 aligned bytes; geometry size is unchanged. All option edits and
relocations retain the horizon flag. Version-5 builds remain byte-identical to
the installed tools. The ownership suite passes 197 checks, including invalid
metadata/code rejection, upgrade/downgrade and paired/shared-bank placement.

Fixtures extracted from the actual version-6 owned code pass 576 neutral and
2,880 shifted native phase comparisons (five horizons, sixteen angles, two
clocks, three placements). These compare the game short page and visible
framebuffer with the fixed-address reference, not live CPU/DMA gameplay.
Ordinary media compaction and explicit renderer-upgrade requests pass 107
checks, retaining ownership/options, map content and all 48 decoded music
modules. The compactor now uses look-specific sizes for upgrade validation
and budget accounting. Those media tests use the smaller-campaign fixture;
they do not establish full-stock high-detail fit. Combined high/low fallback,
live high-detail input and user-facing settings remain pending. Evidence is
under `native-look-projection/high-owned`; no installed build was updated.

`NativeLookCombinedPackage` now stages the version-6 high graph, inline fallback
and CPU/movement package together. Failure leaves the caller ROM untouched;
removal restores both ordinary graphs and reclaims the twelve-byte drawing
tail. Standalone low-package removal rejects a paired installation. All 418
managed combination/rollback checks pass; ordinary low and inline packages
each retain their 329-check regression result. Actual smaller-campaign media
allocation, repacking, reopen and compilation pass 58 checks. Fixtures include
the production high-detail frame-timing and projectile safety dependencies.

The first finite native paired gameplay test **fails**: boot/reset work, but
mouse pitch becomes -17 and Run-held pad input no longer changes it. Root SRAM
at the native PlayerDead address contains high-render view data in captured
phases. The CPU look frame helper currently reads that root address as a death
guard; context ownership at its transfer hook needs investigation before a
fix is chosen. Managed tests do not establish this lifecycle behavior. No live
high-detail success, new UI controls or installed build update is claimed.
See `native-look-projection/combined-package/verification.json`.

An opt-in bounded PreviewEngine transfer trace now confirms that failure at
the actual CPU frame helper: Run+Up raw input is 0x8800, root PlayerDead is
0xf21c (renderer data), and saved-original PlayerDead is zero. Captured frames
alone were insufficient; this trace samples the transfer hook directly using
backing RAM without generating emulated bus accesses. The diagnostic is off
by default and is not in the installed runtime.

`NativeLookLifecycleCode.Frame(true)` is a private context-aware guard
foundation. When the reserved context-state word at 0x1fe is nonzero it reads
PlayerDead from the saved original short page; otherwise it reads native root
state. Both active/inactive models pass 64,512 native frame/publication cases
each, plus accumulation, initialization and consecutive-event checks. The
default zero-argument API remains, and all eight default lifecycle fixtures
are byte-identical to their prior evidence. This does **not** fix live paired
gameplay yet: renderer transitions must own that context-state word, and a
distinct CPU ownership version must select the new helper while preserving
old loader versions. Publication timing during high-render phases also needs
review. See `context-guard/verification.json`.

Current private context integration adds explicit 0x1fe state around first
entry/resume/leave: original state is saved before marking active, and native
state is restored before clearing it. The look drawing allocation now grows
by **30 bytes**, superseding the earlier twelve-byte prototype. Neutral 576
and shifted 2,880 phase comparisons still pass; ordinary version-5 output is
unchanged. CPU formats 13..16 select the context-aware helpers and reserve
2,000 bytes (64 more than formats 9..12). All forty new startup profiles pass
640 native bootstrap and 640 reset cases. Default formats 5..12 and the default
lifecycle are checked byte-for-byte against their older fixtures.

The first active-context publication attempt changed the slope table during
an unfinished draw and stalled rendering. Deferring publication while context
is active prevents that stall, and the original input/save/pause/reset harness
passes. However, that harness was too weak: it accepted internal CPU pitch
changes without requiring the displayed GSU horizon to follow. The enhanced
current-runtime check **fails** because the GSU horizon remains 59 while CPU
horizon reaches 103/84; it catches up on pause. Saved native RLFrame advances,
so this is publication starvation, not proof of a stopped game. Do not claim
live high-detail look is fixed. Next: a pending view packet latched by the GSU
at frame entry, with a matching slope window, instead of relying on a narrow
CPU transfer window. Full-stock high-detail allocation/UI remain pending.

The current frame-entry latch resolves that starvation in the finite native
gameplay test. CPU formats 13..16 publish the pending horizon at 0x8ea, in the
verified unused character padding after mouse yaw. The owned high renderer
latches that value and copies the corresponding 288-byte slope window from
its own 456-byte extended ROM table before the first build. Context state uses
bit0 for temporary layout and bit1 for high-render ownership, so CPU updates
cannot replace a slope window during the later build/draw phases. Low-detail
fallback retains direct publication. Drawing growth is now **572 bytes**;
the CPU allocation remains 2,000 bytes. This supersedes earlier size figures.

The standalone latch passes 1,068 native GSU checks. Owned-code relocation
passes 576 neutral and 2,880 shifted phase comparisons; a further 2,880 checks
change the pending horizon after BuildA and require later phases to retain
the original horizon/pixels. The first 510 short-page bytes match reference;
the separately owned context-state word is verified as2. Four CPU context
models pass 64,512 frame/publication cases each, plus their accumulation and
lifecycle cases. Paired ownership/rollback, compaction/reopen/recompile,
bootstrap/reset and ordinary low-package regression checks pass again.

Both enabled high detail and disabled high-detail fallback now pass the
enhanced finite native gameplay harness: displayed horizon catches up after
release and after save/load, with stationary Run-held XY, menu input discard,
pause/resume and native level restart. The disabled test inherits the old
report's high-detail wording; its ROM ownership and audit explicitly identify
it as **low-detail fallback**. These are smaller-campaign fixtures, not a
full-campaign or physical-hardware claim. Original CPU formats5..12 remain
byte-exact across160 fixtures; the installed build is unchanged.

A separate fresh original22-map ordinary high-detail+mouse baseline currently
fails while a late mouse allocation invokes artwork/media repacking:
`Invalid compressed asset reference`. This occurs before installing look.
Investigate reserving mouse helpers alongside the initial high renderer and
validate the complete final asset image, rather than treating the smaller
gameplay test as proof that the full campaign fits. See
`frame-latch/verification.json`; user-facing settings remain pending.

The original22-map ordinary high-detail+mouse baseline now fits in2MiB.
Mouse CPU/GSU helpers reserve bank1F space with the initial renderer, before
the title-menu-specific reservation branch. High-renderer packing can move
immutable native wall/sprite streams with their far pointers; catalog-owned
sprite graphs remain pinned. Sky streams remain pinned because the native
sampler computes their fixed bank/offset directly. Engine owners and mutable
chunk tables are excluded from immutable sharing. Bounded suffix/prefix
sharing retains every exact consumer byte slice. The final asset compiler
also retains its explicit native free spans, and imported owned renderers
continue using world-aware packing instead of treating shared data as pinned.

This baseline passes full comparison with the original:22 maps,295 world
images/1,238,458 pixels,256 palette entries,48 decoded SPC modules,36 sample
records and five screens. A forced asset-compiler/repacker roundtrip is
byte-identical to the baseline. Finite native E1M1 boot/movement/turning/frame
advance/pause/resume and nonblank frame checks pass on that same ROM. The
overlap helper passes42,948 exact-slice/determinism/immutability/bounds checks.

The private high-look replacement planner retires old verified CPU/renderer
and renderer-dependent projectile-motion owners only in a staged image,
reserves replacements together, and preserves renderer/input options. A
relocated fallback can preserve existing assets occupying the two inline
alignment bytes. On the full baseline it currently refuses the extra look
package: at least3,332 bytes short before the sound table. The refusal restores
target/free/compiler/budget/project state exactly and removes no maps. This
is not full-campaign high-look success. Existing smaller-campaign high/low
look gameplay proof remains separate; UI integration and further allocation
work remain unfinished. See `world-column-pack/verification.json`.


---

## Original file: editor/NATIVE-LOOK.md

# Native look controls

In DoomSNESconv, open **Engine > Controls > Looking** after opening a ROM.

- **Hold Run to look around**: hold the mapped Run button and press Up/Down
  to look vertically or Left/Right to turn. The player stops moving while held.
  Releasing Run retains the viewing angle. This replaces Run-button jumping or
  crouching; those choices cannot share the same button mode.
- **Continuous mouse look**: enables the SNES mouse in port 2, with a controller
  in port 1. Vertical mouse motion changes the viewing angle. In PreviewEngine,
  click to capture the mouse and press Escape to release it. Configure port 2
  as a SNES mouse in an emulator.
- **Invert mouse Y** changes vertical mouse direction without changing controller
  Up/Down. It can be staged before enabling mouse look.

These are native ROM engine patches using perspective shifting, rather than a
fully three-dimensional camera. The updated bundled PreviewEngine is required
for previewing their versioned input helpers. Pause menus discard mouse motion;
level restart resets the view. Disabling continuous mouse look does not disable
Run-held looking. Disabling both look modes removes their native patch owners.

Projection changes are committed at a frame boundary. This fixes the vertical
mouse-look freeze reproduced with Mouse1.sfc: changing projection partway through
a frame could corrupt the native movement lists. Rebuild an older ROM/project
with this version to install the fix; simply opening it in an emulator does not
update its engine patches. Original ROM files are preserved.

The newer raster-safe loader also addresses the intermittent black-frame
flashing reproduced with `mouse.sfc` in bsnes. The projection-table copy now
waits when it would overlap either native display on/off interrupt. The
previous completed image stays visible while the next engine phase waits;
this does not hide black frames in the PC player or change the emulator.
Rebuild the ROM or project to install this fix. Existing loader formats remain
readable and are upgraded without increasing their allocation. Use the matching
bundled PreviewEngine for native mouse input with the new loader format.

Validation covers low detail, high detail and the disabled-high-detail fallback
with finite emulator stress and native preview save/load, pause and restart.
It does not establish physical-hardware or every-map compatibility.

Analyze checks ROM space before export. The complete original campaign with
these controls fits in a 2 MiB ROM in both low and high detail, with all original
maps, decoded artwork and music preserved. Additional imported assets or engine
features can still exceed capacity. No maps are removed automatically. Emulator
and PreviewEngine checks cover movement, looking, pause/resume and save/load;
physical SNES hardware has not been tested. Unsupported source-built engine
layouts are rejected.


---

## Original file: editor/NATIVE-MOUSE.md

# Controller and SNES mouse

In DoomSNESconv, open **Engine > Controls > Mouse** and enable **SNES mouse in
port 2** (**Enable port 2 mouse** in the properties). A controller remains in port 1. Analyze the ROM's available space,
then build the ROM or use Play preview. The setting is saved in projects and
recognized when reopening an exported ROM.

The default assignments use the Reality Engine's native actions:

| Input | Action |
| --- | --- |
| Move left/right | Turn |
| Move forward/back | Move forward/back |
| Left button | Fire |
| Right button | Use |
| Both buttons | Pause/resume |
| Right button while moving backward | Cycle weapon |

In PreviewEngine, click the game window to capture the mouse. Release that
first click before firing. Escape releases capture; losing focus also releases
it. Launch the preview through DoomSNESconv or DoomSNESed. For an emulator,
configure its second controller port as a SNES mouse yourself.

Each button and gesture has an action dropdown. Choices include Disabled,
Fire, Use, Run-button action, Next weapon, Pause, Automap, strafing and native
movement/turning directions. Run-button action follows the selected Run button
behavior, including enabled jumping/crouching. The diagram follows assignments
and highlights the selected button/gesture. **Restore mouse actions** restores
the four defaults without disabling the mouse.

Both physical buttons use their own assignment, rather than combining the two
single-button actions. Right + backward motion overrides the right-button action
during that gesture. Disabled assigns no action during the gesture; choose the
same assignment as Right button to keep that action active while moving back.
Mouse-axis motion remains independent of these button assignments.

Controller remapping remains independent of mouse actions. Native mouselook and
Run-held stationary looking are still in development; this page does not enable
them. Use the updated PreviewEngine included with this build for custom profiles.

First enable, or storing a custom profile even while disabled, reserves up to
1,376 native ROM bytes. An existing compatible
turning helper saves 560 of those bytes. Analyze includes these allocations and
checks the required ROM bank. No campaign maps are removed automatically.
Disabling the setting restores ordinary controller input while retaining the
owned helpers and assignments for safe reloading and re-enabling. Custom
assignments fit inside the existing allocations; they add no further ROM bytes.

The preview runtime selects the second-port serial mouse when it recognizes
the exported enabled feature. Tests cover native CPU/GSU execution, serial
reports, turn and release, firing, pause/resume, owned allocation relocation,
desktop event routing and active-device save/load. Custom-profile checks include
ROM/project persistence, relocation and repacking with controller/HUD dependencies,
right-button firing, a remapped automap chord and direction-button movement/turning.
Desktop event routing uses
deterministic SDL fixtures; physical desktop usability and physical SNES
hardware have not been verified. PreviewEngine now writes format-11 saves and
can read the preceding format; older runtime builds cannot read new saves.


---

## Original file: editor/NATIVE-SOURCE-COVERAGE.md

# Native source coverage

Not every Reality Engine source feature is exposed as an Engine setting. A source build flag is not necessarily a switch present in the shipped ROM.

The current audit records **86 top-level definitions** from `doom-fx-reference/source/rage.i` and `rlinc.i`, with their source references and corresponding tool modules. Those definitions match the copy in `ArchiveBKUP/HD/source`. The detailed inventory is `NATIVE-SOURCE-SWITCH-AUDIT.json`. This inventory does not claim an exhaustive audit of every instruction, constant or data table.

Existing coverage includes campaign inclusion, company/Sculptured logos, intermission choices, high detail, Super FX clock and object-list compatibility. Several areas have partial coverage: audio routing and muting do not compile out the audio engine, for example, and object-list compatibility does not simulate every hardware revision difference.

The requested search for additional native Engine controls has produced thirteen
installed settings: title idle delay, three palette-strength groups, three AI
distance controls and six ranged-weapon illumination controls. Demo playback is
implemented separately. The audit classifies disabled development code and
historical build policies without presenting them as working retail switches.
This completes the additional-controls audit; it does not claim that every
possible Reality Engine feature is exposed or that all source-built layouts are
mapped. The candidate areas below describe possible future work.

Automap > Orientation > Rotate with player already exposes the verified native orientation loader; disabling it uses a fixed native angle of zero. It is not a missing feature. Remaining candidates include more screen-flow choices and behavioral constants/tables. The alternate textured floor/ceiling renderer, disabled development checks, regional builds and network code need separate implementation and validation. Their source flags are not advertised as working retail-ROM toggles. Super Scope remains excluded at the user's request.

## Native palette effects

Engine > Player > Palette effects now exposes the existing red damage/berserk,
yellow pickup and green radiation-suit palette strengths. The fourteen palette
banks and their complete native animation/offset tables are verified against
`rlrgb.a`. Colors blend toward the loaded ROM's normal palette; timings and
gameplay effects remain native. No ROM bytes are allocated. Damage and berserk
share red palettes, so they intentionally share one setting. See
`../DOOMSNES-TOOLS-PALETTE-EFFECTS.md` for percentage/reimport semantics and scope.

## Native AI distances

Engine > Objects > Native AI distances now exposes the existing sight,
invisibility and move/attack-decision operands. The acquisition and attack
invisibility sites change together. Exact instruction contexts, signed ranges,
export/reopen and shared-project replay are checked. Seven finite native
gameplay cases exercise actual sight acquisition, an invisibility pickup and
different attack-decision outcomes. These settings allocate no ROM space.

Friendly actors' explicit species selector remains a separate policy. The
unused `edShootDistance` declaration is not advertised as a working range
control. The melee constant is shared with player weapons and has not been
exposed as an enemy-only setting. See `../DOOMSNES-TOOLS-AI-DISTANCES.md`.

## Native weapon illumination

The six ranged player weapons expose their existing firing-light operands as
Muzzle flash light. Values0–127 are supported; zero disables scene illumination
without hiding firing sprites or changing attacks. Fist/chainsaw have no
corresponding native light argument and do not show this field. Source wall and
floor tracers clamp adjusted darkness at zero. See
`../DOOMSNES-TOOLS-WEAPON-LIGHT.md` for defaults,scope and native checks.

## Native title delay

Engine > Screens and menus > Title screen now has **Idle delay (seconds)**. It edits the existing `LDX #(60*6)-1` countdown from `title.a:120`, retaining the native `WAI`, decrement and signed branch loop. It uses no additional ROM allocation. Values round to a video frame, from 1 through 32768 frames; the native default is 360 frames, nominally 6 seconds at 60 Hz.

Wait for button and the title-screen menu override the timeout, while retaining the configured delay for later use. The setting does not enable a gameplay demo. Compatible ROMs and saved projects retain the delay when reopened; relocated source layouts still require their own verified mapping.

## Demo implementation

The original source provides both the intended idle-attract transition and a run-length joystick stream. The recovered E1M1 recording contains 347 duration/joystick pairs. The playback routine is separately disabled, and the proposed 4096-byte RAM buffer is not allocated in this configuration.

Engine > Screens and menus > Demo playback now supplies owned persistent state, input injection at the native poll point, initialized gameplay, an explicit stream length, real-input interruption and return-to-title handling. Import/export and step editing use the native duration/button-pair format. Live input recording is a separate feature and is not implemented. The original code's unchecked stream advance and idle machine reset are not used as substitutes for safe termination. See `../DOOMSNES-TOOLS-DEMO-SOURCE-FINDINGS.md` for the current behavior and source references.


---

## Original file: editor/PICKUP_CLAVES_FIX.md

# Pickup beep and E1M2 claves

The Windows x64 tools in `build/` were rebuilt from the current working tree.
The shared editor/converter audio code is updated; the game renderer and its
configuration were not changed by this task.

## Pickup sound

The Sounds list now identifies resident waveform **03 – Item pickup beep**.
Its selectable aliases are effects 5, 6 and 7 (`itemup`, `itemup2`, `itemup3`).
They share one replacement waveform and retain their native driver envelope
and playback differences. Preview, original/replacement playback, WAV import,
pitch compensation and ROM export work through the existing sound workflow.

The old importer followed only the instrument's nominal waveform byte. These
effects select BSN 2 with nominal wave zero, but the running native SPC driver
selects resident wave 3 through its envelope. A DSP-state probe confirmed the
BRR start at SPC address 14338, matching wave 3's directory entry. No new sound
or gameplay hook was introduced.

## Claves

GM channel-10 percussion note **75 (Claves)** now discovers and selects the
native E1M2 instrument **56**, waveform **49**. It is named
`Claves (E1M2) / woodblock` in the instrument list. MIDI percussion labels also
identify claves and high/low woodblocks.

Wave 49 is embedded in the same upload chunk as wave 48. The old exact-chunk-
start check omitted instrument 56, and bank relocation could not extract it.
Bank discovery now accepts contained waveform entries; relocation extracts
their bounded BRR stream. Existing exact-start samples retain their original
upload data. The E1M2 embedded waveform has a three-byte header and 1440 BRR
bytes, starting at SPC address 33361.

The original E1M2 SPC sequence plays the claves at DSP pitch 1824, a BRR playback
rate of 14250 samples/s. Existing native note 67 calibration produces that same
rate for imported GM claves; no synthetic substitute or retuning was added.

## Verification and rollback

`PickupClavesTests` covers all pickup aliases, native audibility, pickup WAV
replacement preview/export PCM equality, embedded sample boundaries, GM75
automatic mapping, E1M2 pitch, byte-identical BRR relocation, mixed-bank native
playback and ROM-upload/preview equality. It is included in the editor self-test.
The existing all-instrument relocation/timing checks and steady-beat,
tom/timpani tests also pass.

Full rendered PCM is not asserted identical across different music bank layouts:
sequencer layout and bank initialization can change playback phase. Sample
bytes, native playback rate and ROM/preview parity are checked explicitly.

Source backups, the previous converter executable, native DSP probes and test
results are in `build-evidence/pickup-claves-20261019/`. No ROM, WAV or MIDI
files were copied into the build's runtime asset directory.


---

## Original file: editor/PRESENTATION-OPTIONS.md

# FPS decimals and pause-menu tint

In **Engine > HUD counters**, enable **Frame rate (FPS)**. **Show FPS decimals**
adds two decimal places, for example `8.57` instead of `8`. It defaults on for
new ROMs; previously exported HUDs retain their integer setting until changed.
The display uses a period, independently of Windows' regional number format.

FPS is 60 divided by native elapsed video ticks per rendered frame, rounded to
two decimal places. This is a per-frame estimate, not a moving average or the
PC/emulator's execution speed. Decimal digits do not increase the engine's
timing resolution. The HUD keeps its existing 2,704-byte ROM allocation.
The timer's **Show milliseconds** option remains independent of FPS precision.

In **Engine > Screens and menus > Pause menu**, **Enable background tint**
removes or restores the native white wash. **Background tint color** chooses
the additive RGB shade. Black means no tint. Each component is rounded to the
SNES' 5-bit range; the native shade adds 8/31 to each component. Re-enabling a
disabled tint restores the native shade.

Gray tint changes, including disabling the stock tint, use the existing ROM
instruction. Custom RGB colors add a 48-byte native helper. An installed helper
stays reserved when disabled so modified ROMs can be reopened and repacked
safely. Analyze includes that storage. Tint changes affect the game image
behind the menu; the native exit path clears the tint when gameplay resumes.

Verification covers native small-font pixels across all three render strips,
legacy HUD binary compatibility, ROM/project persistence, all 32,768 RGB colors
through the native CPU interpreter, and actual native gameplay pause/resume
with both a custom color and no tint. Physical SNES hardware was not tested.


---

## Original file: editor/PREVIEW_STATIC_FIX.md

# SPC preview cleanup and automatic claves — 2026-10-19

The Windows x64 converter and editor in `build` include these changes.

## Playback

Previously, `SpcPreviewPlayer.Dispose` cancelled rendering and reset waveOut
from the UI thread without waiting for the rendering task to finish. That
task could still render/submit another buffer while a different preview or
import was starting. A baseline Windows-device probe confirmed that the
playback task remained unfinished after Dispose returned.

The worker now exclusively resets/closes the audio device. Dispose cancels
and waits for its buffers, device and native APU session to be released.
Cancellation is checked again after native rendering, before submitting PCM.
Reusing a prepared WAVEHDR updates only its buffer length; it no longer
overwrites Windows-owned flags/linkage with a marshalled snapshot. Playback
is single-use, with repeated disposal supported. The converter cancels
pending preparation/queued UI callbacks before waiting for playback cleanup.

This fixes a reproducible lifecycle race. The exact audible static in
`Distort.mp4` was not reproduced locally, so the original import/play sequence
still needs a listening retest. No clipping limiter, sample replacement or
change to the SPC synthesis was introduced to hide distortion.

## Claves

The earlier GM percussion note 75 mapping worked when the selected home bank
contained BSN 56. A dominant melodic part could select a different bank and
silently fall back to another drum. Baseline probes returned patches 43, 98,
41 and 42 for claves in different mixed arrangements.

Automatic conversion now requires BSN 56 for GM percussion notes 75/76/77
(claves/high woodblock/low woodblock). The existing mixed-bank packer includes
the actual E1M2 BRR sample and envelopes when the home bank lacks it.
The native percussion pitch remains unchanged. This is GM channel-10
percussion; melodic GM Clavinet is a separate instrument.

## Validation

- Before/after Windows-device probe: playback task unfinished after Dispose
  in the old build, completed in the updated build.
- 40 muted Windows waveOut cycles: immediate stop, queued-buffer stop,
  repeated disposal, garbage collection pressure, natural completion.
- 24 pairs of interleaved fresh SPC sessions: chunked PCM exactly matches
  one contiguous reference read.
- Six mixed-instrument claves arrangements retain patch 56 through auto-fit;
  a broader manual probe covered 16 GM families.
- Existing pickup/claves, driver restart, instrument relocation, ROM/preview
  parity, native timing and steady percussion tests passed.
- Baseline exploration rendered 54 local MIDI files for 90 seconds apiece
  without sequence bytes being overwritten. This does not establish that
  every rendered waveform was free of audible distortion.

Evidence and previous binaries: `build-evidence/preview-static-20261019/`.
The native audio DLL and gameplay executable were not changed.


---

## Original file: editor/PWAD-EXPORT.md

# Doom 1 PWAD export

In DoomSNESconv choose a Doom SNES ROM, then **Export PWAD...** beside Build ROM.
The separate window reads the saved ROM; build your pending map changes first.
It also offers to include staged wall and sky artwork.

- **Maps:** choose slots and edit their PC map names (E1M1 through E4M9).
  Recognized converted campaigns select their reachable maps by default; all
  other valid slots remain available. Registered Doom supports episodes 1–3;
  episode 4 requires Ultimate Doom.
- **Wall textures:** edit native texture-to-PC-name mappings.
- **Floor / ceiling colors:** choose PC flat names for native colors.
  Sky is F_SKY1. In SNES artwork mode colors become solid 64×64 flats instead.
- **Objects / enemies:** edit PC Doom thing numbers; zero omits an object.
  New native actors require substitutions. Exactly one Player 1 start is needed.
- **Options:** either reference normal PC textures without copying graphics, or
  include the ROM's wall textures and skies. SNES artwork mode needs your own
  registered Doom/Ultimate Doom IWAD so the complete patch, texture and flat
  tables can retain the base game's switch and animation dependencies.

The default artwork conversion maps SNES colors to the PC palette. Optionally
retain the native palette for more accurate SNES walls and floors; this also
recolors PC sprites, weapons and interface graphics. The export is a PWAD, not
a standalone game or IWAD. Load it with your Doom/Ultimate Doom IWAD.

Classic nodes and BLOCKMAP are rebuilt with the bundled source-built x64 ZDBSP
1.19. Its upstream source and licenses are in native/third_party/zdbsp; its
runtime executable and attribution must remain in tools beside the converter.
Developer builds compile it through scripts/build_nodebuilder.ps1.

Native AI, engine patches, weapons, audio and custom actor sprites are not
converted into standard Doom 1 features. Native fixed floor-raise action 30
becomes PC action 30, whose shortest-texture behavior can differ. Information
lost in the original PC-to-SNES conversion cannot be reconstructed. If no reverse
wall surface was stored, the front textures are used and listed in the report.
Unusual maps may still need review in a PC Doom editor/source port.

The exporter writes only the selected .wad output. It does not modify the source
ROM or IWAD. Exported graphics remain subject to the source assets' licenses;
no ROM, IWAD or game artwork is bundled with DoomSNESTools.


---

## Original file: editor/SCULPTURED-INTRO.md

# Sculptured Software intro

Open **Engine > Screens and menus > Title screen** and enable **Show Sculptured
Software logo**. It is off by default. The original Sculptured logo light
sweep, lettering reveal, red slash and fades play after the company sequence.
The separate original Sculptured logo sound is not included.

**Show company logo** controls the Williams screen independently. Its startup
initialization is retained even when that screen is hidden. Copyright and title
behavior retain their existing settings. The Sculptured animation follows the
original source timing and does not have a skip-button option in this update.

First installation uses **5,638 bytes** of native ROM space: a 1,836-byte owned
code block and a 3,802-byte owned artwork block. Analyze includes both and checks
native bank capacity. The standalone intro fits with the full stock campaign;
additional modifications may need more free space. No maps are removed
automatically. Disabling an installed intro keeps its allocations reserved for
safe reopening and re-enabling.

The setting is saved in projects and recognized when importing an exported ROM.
Code and artwork are repacked together, including their links and the startup
hook. The ROM keeps its 2 MiB size. This feature supports the verified
retail-derived layout; source builds with relocated native startup/decompressor
code are not mapped by this feature.

The visual sequence was ported from the original DoomFX `sculpt.a` and original
archive artwork. It uses native CPU/PPU execution, bitmap construction, VRAM
readback, DMA and HDMA window effects. Its source, relocation descriptor and
independent rebuild instructions are in `native/src/sculpt`.

Verification covers default-off behavior, independent logo toggles, ROM/project
persistence, disabled reservation retention, linked-allocation repacking,
corruption rejection, nine UI themes, and native startup to gameplay. A separate
explicit one-map fixture also checks the intro with the HUD clock, decimal FPS,
controller remapping, port-2 mouse actions and active-device save/load. Physical
SNES hardware has not been tested.


---

## Original file: editor/TOOLS-0.10.md

# DoomSNES tools 0.10 - Windows x64

Keep the three EXEs, DoomSNESAudio.dll, assets, mods and editor-data together.
Supply your own compatible Doom SNES ROM. PWAD is optional for asset edits.

## Graphics and sound conversion fixes

Enemy sprite columns now include the native end marker used when scaling and
clipping sprites. Wall and sprite pixels stay inside the Super FX 2 MiB window.
Expanded title/logo/intermission, HUD, text and audio data use CPU bank addresses
mapped by GSU2 cartridges, including Snes9x. Old expanded CPU pointers are
normalized when rebuilding; old expanded enemy/wall columns are relocated into
the GSU window when space permits. Rebuild older affected ROMs with this version.

Project save, load, cloning and optimization use the same 128 MiB JSON limit.
This fixes the serialization-size error shown after staging larger sound/graphics
changes. ROM and SPC allocation limits still apply separately.

## Music

In Instruments / channels, selecting a sample auditions one second through the
native SPC driver. Disable Audition selection to browse silently; Stop cancels
pending auditions. Auditions pack only that sample, independently of the song.
Every native music patch remains selectable, with automatic instrument matching.

Select a row and use Background, Normal, Important or Keep to set that MIDI
channel's priority, including all its percussion rows. The numeric -10..10
priority remains editable per instrument; higher values survive voice pressure.
Apply settings recompiles the staged song. At most seven music voices reserve
one DSP voice for game effects. Mute all / Unmute all include percussion.

Play source displays all 16 MIDI channels' active note velocities (activity,
not measured audio volume). Play converted displays actual post-envelope,
post-volume sample peaks for the eight SPC voices, at 50 updates per second.
SPC voice numbers are hardware voices, not MIDI channel numbers. The meters
follow the rendered preview timeline; system playback buffering can add latency.

The SPC timer handler processes elapsed pulses instead of dropping extra pulses
under load. Song startup discards stale setup pulses. Conversion retains absolute
49.8046875 Hz timing, ownership-checked note stops, attack protection and automatic
lead/bass and kick/snare preference. Nonzero notes shorter than one timer tick
receive one tick instead of disappearing. Auto fit tries the finest 50 Hz grid
across voice budgets before reducing timing detail to 25 or 10 Hz.

This remains an adaptation to the original soundbank and voice limits. Pitch
bends are approximated at note onset; modulation and SysEx are omitted. Sustains
longer than 255 ticks still retrigger. Overloaded scores may omit or shorten
lower-priority notes; the conversion report gives the count. This release does
not promise identical playback to a PC General MIDI soundfont.

## Validation and rollback

The editor/converter regression suite passes 8,917 assertions, with native-bank,
sample-release, mixed-bank, HUD and modified-ROM checks. An additional 1,441
checks cover seven-voice timing (840 note attacks over 30 seconds), real DSP
meters, short attacks, sprite terminators, title pixels, mapped CPU pointers,
all 48 audio modules after graphics relocation, and JSON larger than 8 MiB.
The screenshots were available; their exact replacement artwork and failing
MIDI/ROM files were not. Hardware/emulator behavior still needs testing with
those original inputs. The earlier build is preserved in the adjacent dated
build-rollback-0.9 folder.

Use a compatible SNES emulator or hardware to test a relocated engine such as RL5934.sfc.


---

## Original file: editor/TOOLS-0.11.md

# DoomSNES tools 0.11 - Windows x64

Keep all three EXEs, DoomSNESAudio.dll, assets, mods and editor-data together.
Supply your own compatible Doom SNES ROM. PWAD is optional for asset edits.

## ROM compatibility and repairs

Asset-only export now packs graphics, text and audio into a 2 MiB ROM when
possible, preserving native music uploads and shared sample data. Snes9x 1.60
overwrites the expanded area of a 4 MiB Super FX ROM when creating its mirrors;
that broke expanded samples and other relocated assets. Version 0.10 did not
account for that older mapper. Rebuild affected ROMs with this version.

If the assets cannot fit, saving stops with an explanation. The Optimization
tab has an explicit Allow 4 MiB if needed option; expanded output requires a
compatible mapper and is incompatible with Snes9x 1.60. Wall and sprite columns
remain within the Super FX 2 MiB window. Real hardware has not been tested.
For a preview, use the tool's Play preview command with the full ROM or its matching patch.

## Sound and music

Auto-fit WAV to slot reuses the last WAV selected for that sample, or asks for
one. It enables native pitch compensation, silence trimming, normalization and
slot fitting. Oversized audio may have its tail shortened and faded; read the
conversion report and audition the result before saving.

Instruments / channels now has a Background-to-Keep priority slider. It changes
all instrument/drum rows of the selected MIDI channel. Accepting changes rebuilds
the staged SPC immediately. Priority matters when notes compete for voices;
it does not alter the source MIDI file. Auto-fit tries coarser timing grids
before reducing the requested voice limit, preserving more polyphony when space
permits. Reports distinguish active SPC tracks from the requested voice limit
and source MIDI channel count. Long or complex imports may still need fewer
voices, coarser timing or shortening. Pitch bend remains approximate, and very
long notes may retrigger at the native duration limit.

The music monitor has its own reserved space. MIDI playback shows note velocity
and note names across 16 source channels. Native SPC playback shows eight actual
DSP voice peaks. These are different measurements; SPC display timing follows
the audio buffer. Sample selection still auditions one second through the native
driver, and all music samples remain selectable.

## Graphics

Screens is renamed Graphics. Its asset list now includes the red pickup-message
font used during gameplay, separate from the story font. Export/import its
128 x 32 PNG/BMP atlas: 58 eight-pixel glyphs, ASCII ! through Z, sixteen columns.
Imported colors map to the game's palette; keep the exported layout and size.

## Validation

The editor suite passed 8,917 assertions; 81 revision checks cover the new UI,
font round trips, sample fitting, compact exports and re-editing. Native patch
tests verify exact output, pointer bounds and transactional rejection of altered
code, maps, routes and driver data. Six native gameplay cases loaded successfully;
the repaired pistol fired repeatedly, reducing ammo from 50 to 43. Snes9x 1.60
booted the compact ROM into E1M1; automated firing in that emulator was not
completed. Original user ROM and WAV files remain unchanged.


---

## Original file: editor/TOOLS-0.12.md

# DoomSNES tools 0.12 - Windows x64

Keep all three EXEs, DoomSNESAudio.dll, assets, mods and editor-data together.
Supply your own compatible Doom SNES ROM. PWAD is optional for asset edits.
Version 0.11's compact-ROM and graphics/audio repairs remain included; see
DOOMSNES-TOOLS-0.11.md for those details.

## Music voice budgets

The default is six simultaneous music voices. Convert with 6 voices rebuilds the
imported MIDI/MUS with that budget. Max voices (8) rebuilds using up to all eight
hardware voices. Eight leaves no dedicated voices for effects; gameplay effects
can interrupt music. These buttons rebuild the staged SPC, not the source MIDI.

Allow fewer voices to keep the full song is now unchecked by default. With it
unchecked, automatic fitting tries reduced timing/velocity detail, then shortens
the score if necessary while retaining the requested voice budget. The report
states the shortened duration. Check it to prefer a complete song with fewer
simultaneous notes instead. SPC sequence memory still limits complex music.

One or two active tracks can be correct for a source with only one or two
overlapping notes, or with other instruments muted. The voice setting is a
maximum; the converter does not duplicate notes merely to fill silent channels.
Changing the selected map restores that song's saved voice budget in the control.

Command line: --music-voices=8 selects eight; --auto-music retains the requested
budget by default. Add --allow-voice-reduction to permit fewer voices during fit.

## Supplied tHE SKY project investigation

The supplied SNED rebuilds byte-for-byte to the supplied SFC. Its DSE has matching
base/target hashes and reconstructs that same ROM exactly. The uploaded SPC RAM
matches the project music data. Original files were left unchanged.

Snes9x 1.60 ran the supplied ROM through a five-minute input movie with movement
and pistol firing. A separate driver trace remained musically active for
250 seconds, passing two complete score loops. The reported crash was not
reproduced in these tests; an emulator/version and precise trigger are still
needed to identify it. This release does not claim to fix that unobserved crash.

An additional eight-voice version of this project is kept outside the shared
build under testfiles/voice-tests-0.12. It retains the full 117.66-second score.
It is a comparison fixture, not a claimed crash repair.

## Validation

8,917 editor assertions passed, plus existing audio, graphics, modified-ROM and
music refinement checks. New tests measured six and eight actual simultaneous
DSP voices, verified strict fitting under memory pressure, and rejected more
than eight voices. UI tests clicked both preset buttons and checked the rebuilt
tracks.


---

## Original file: editor/TOOLS-0.13.md

# DoomSNES tools 0.13 - Windows x64

Keep the tools, sound DLLs, preview-runtime and editor-data together. Supply
your own 1995 Doom SNES USA ROM. Asset edits can be made without a PWAD.

## Music corruption on boot and pause/resume

The converter's added note-stop routine was placed at SPC address 1024, in what
looked like unused assembler text in the ROM driver. That area is live workspace
after startup. Grabbag's instrument processing overwrote those instructions;
subsequent note stops could execute changing data as code, producing chirps,
bad volume/panning, unstable timing and other sound corruption. This was a
converter driver-placement bug, not a problem with the supplied MIDI.

The routine now lives at 1eb0..1ecd, after the timer helper and before the
driver's constants. The old location is restored when upgrading an affected
driver. Rebuild affected projects with this version. You can also open an
affected SFC as the base ROM with no PWAD or new music assignments and build a
new SFC: the legacy driver is detected and repaired while preserving its music.
Keep the exact base ROM used to build the patch.

The supplied Grabbag project was rebuilt with its existing eight-voice score,
samples and note timing preserved. Fixed SFC, DSE and SNED files are outside the
shared build, in testfiles/fixed-0.13. That DSE/SNED uses the original Doom (USA)
ROM as its exact base. The original supplied files remain untouched.

## Faster SPC preview

Play converted now streams short PCM buffers from a persistent SPC instance.
It no longer renders the whole selected preview before starting playback. Stop
cancels rendering as well as playback, and the selected preview duration still
ends playback automatically. The in-ROM Loop option does not make the converter
preview run indefinitely. Voice meters follow the audio device's playback
position, including buffering, rather than an independent wall clock.

Streaming uses the same driver, instruments, native 32 kHz output and sequence
clock as offline rendering. It does not accelerate the score. Exact sample and
meter comparisons passed. A muted device test started in about 0.085 seconds;
a two-second clip completed in 2.1 seconds, and Stop immediately cancelled a
ten-minute preview. These are measurements on the build machine, not guarantees
for every audio device.

## Validation

All 43 native tests and 8,917 editor assertions passed, including the existing
audio, graphics, modified-ROM and music refinement checks. New mixed-bank tests
exercise eight voices, score loops and eight fade/stop/restart cycles while
checking the note-stop and timer instruction bytes after every second. A legacy
ROM is also repaired without MIDI/SNED and all 48 audio modules remain unchanged.
Grabbag's repaired driver stayed intact in Snes9x 1.60 after boot and repeated
pause/resume inputs. The emulator test was finite, muted and closed afterward.
Hardware listening tests and the user's particular emulator remain unverified.

See DOOMSNES-TOOLS-0.12.md for the six/eight voice presets and fitting options.


---

## Original file: editor/TOOLS-0.14.md

# DoomSNES tools 0.14 — Windows x64

Music conversion now uses the retail sound driver's envelope releases by default. MIDI note ends release the sound instead of immediately silencing the voice. The allocator uses available voices before stealing held notes. This applies to both the converter's SPC playback and exported ROMs; no emulator-specific patch is required.

In Music, leave **Natural note releases** checked, then use **Auto convert / fit** or rebuild through the instrument settings to reconvert an existing import. Previously saved sequence bytes do not change merely by opening a project. Uncheck the option for the older tight, hard-stop behavior.

**Extra tail protection (ms)** optionally reserves a voice briefly after a note ends. Its default is zero: native envelopes still release naturally, and normal voice reuse keeps score storage compact. Increasing it can reduce tail interruptions but may need more sequence space or displace held notes. Eight voices remain optional; six preserves two voices for game sound effects.

Importing a ROM exposes **Title music** and **Intermission music** alongside the level slots. You can preview, replace, save and reopen these assignments without a PWAD. Map music changes preserve the separate title and intermission choices.

The SPC preview now clears discarded score data consistently with the ROM uploader. Preview and exported-ROM APU memory match for the tested scene replacements.

The refreshed Grabbag example retains the full 61.39-second source, uses eight voices, a 50 Hz timing grid and eight velocity levels, with natural release. It fits its 6,689-byte music allocation (6,495 bytes used) in a 2 MiB ROM. Dense overlapping passages still require voice omissions; native envelopes and the source samples also limit how closely it can reproduce PC MIDI.

Validation: 8,917 converter assertions; 43 native tests; natural versus hard release audio measurements; bounded release, voice allocation, project round trips, title/intermission ROM routing and preview parity; UI selection and conversion checks. Physical SNES hardware has not been tested. The 0.13 driver workspace and streaming-player fixes are retained.


---

## Original file: editor/TOOLS-0.15.md

# DoomSNES tools 0.15 — Windows x64

DoomSNESconv and DoomSNESed now open the source-linked **RL5934.sfc** supplied with this project, as well as the supported retail USA ROM and compatible modifications of either layout. Import a ROM normally; a PWAD is optional. Copier-headered 2 MiB and 4 MiB files are recognized as before.

RL5934 is a different linked layout, with one E1M1 map and relocated maps, artwork, music and engine routines. The tools resolve its metadata separately and read its weapon tile sizes from its own weapon tables. An unchanged editor compile is byte-for-byte identical. Source-layout exports preserve its linked engine and allocate new data after existing referenced assets, within the original 2 MiB Super FX window. Saved projects bind to the exact selected base ROM. Keep that base to reopen a project; exported ROMs can also be imported and edited again.

Source layout support is verified for RL5934 and modifications retaining its metadata/code layout. This does not mean that arbitrary regional versions, engine rewrites or differently linked source builds are accepted. Unrecognized layouts remain rejected instead of interpreting their bytes as retail tables.

**Test source-layout exports in a compatible emulator or on compatible hardware.** PreviewEngine requires the supported retail layout. DoomSNESed can edit the existing map and export a patched ROM copy.

## Copyright tab

The new **Copyright** tab edits the red text on black shown at startup. Select the base ROM, open Copyright, and edit the text, row and column of its 18 native entries. Empty text hides an entry. The live preview uses the selected ROM's actual font, including a staged replacement font, and the game's red palette. It supports ASCII text plus **©, ® and ™**. Each line must fit 32 columns; rows are 0–27. Invalid changes block export until corrected or restored.

Build ROM, converter setups and editor projects retain these changes. Restore original removes the staged copyright edit.

The source ROM's short Episode 3 ending allocation is respected, preventing long edits from overwriting the following artwork. The other music, graphics and sound features from 0.14 are retained.

Validation includes unchanged retail/source round trips; all wall/sprite decoders and HUD previews; copyright Unicode mapping, live UI staging, invalid input, restoration, project saving and exported-ROM reopening; source music/sample relocation; native copyright rendering and transactional patch rejection checks; and the existing converter/native regression suites. Physical SNES hardware has not been tested.

The previous 0.14 build is preserved in a dated rollback directory beside the preferred build. Original input ROMs remain unchanged.


---

## Original file: editor/TOOLS-0.16.md

# DoomSNES tools 0.16 — Windows x64

MIDI/MUS conversion now rounds each event once onto the native score clock. The previous conversion first rounded to a separate note grid, then rounded again to the SPC clock; the combination could move notes unevenly. Old project settings requesting a coarse 10/25 Hz grid no longer impose that extra rounding. Auto fit now reduces velocity detail before shortening a score; it does not make a song fit by degrading the rhythm to a coarse grid.

For regular scores, the converter selects a beat-aligned score clock using the retail driver's existing FA tempo command. Constant MIDI tempo metadata helps choose it; MUS and older projects can use their event spacing. A clock is selected only when it substantially improves onset alignment and its tempo rounding stays below 0.15%. Irregular scores retain the finest absolute clock. Existing MIDI tempo changes remain represented by their absolute event times. The report shows the selected native clock and tempo rounding.

The retail driver still services music on approximately 20 ms hardware ticks, and processes simultaneous voices in sequence. These changes remove avoidable conversion errors; they do not make the original SNES engine sample-accurate. The same sequence is used by SPC preview, the exported ROM and native gameplay. No new SPC driver patch or hardware timer change is introduced in this release.

## Toms and timpani

Automatic mapping now selects the actual native **Toms (patch 43)** for GM drum-channel tom notes 41, 43, 45, 47, 48 and 50. It also maps **Melodic Tom (GM program 118; internal program 117)** to the tom sample and **Timpani (GM program 48; internal program 47)** to **native patch 67**. The converter brings those samples into a mixed bank when the selected home bank lacks them, instead of silently using a snare or unrelated melodic instrument. Tom drum-note octave calibration and melodic timpani pitch are preserved.

Instrument rows now name the six tom notes, melodic tom and timpani. Manual sample selection remains unrestricted. Native sample identities were checked against the user's ROM banks and ArchiveBKUP's PatchList; existing retail sequence traces were also consulted for pitch ranges.

For an existing import, use **Apply settings** or **Auto convert / fit** to rebuild its timing. To replace older saved snare assignments on tom notes, open **Instruments / channels > Auto match closest bank**, then apply. Keep-assignment mode intentionally preserves manual sample choices. Merely opening a saved ROM does not reconstruct MIDI timing from its baked sequence.

The updated Grabbag example remains a full-length 61.39-second, eight-voice, 2 MiB ROM. It now includes the actual tom sample. That sample consumes additional SPC RAM, so fitting the full song uses one velocity level (4,907 of 4,947 available score bytes), while retaining the improved timing. The original inputs and earlier examples are preserved separately.

Validation includes a dense six-voice steady-beat fixture, bounds on native attack timing, migration from saved coarse grids, tom/timpani assignments and tuning, native audio rendering, ROM/preview memory parity, the full converter regression suite, and finite native gameplay/restart checks. Physical SNES hardware has not been tested. Copyright editing and source-layout RL5934 support from 0.15 are retained.


---

## Original file: editor/TOOLS-0.17.md

# DoomSNES tools 0.17 - Windows x64

Graphics imports now use minimum-size native column packets, omit redundant transparent sprite tops, share matching columns and reuse existing ROM columns. A full repack is tried when reuse would fragment the available space. Audio is relocated only when the graphics actually need that space; relocation is counted as music allocation.

Screens use native compression when smaller than raw data, and share horizontally/vertically flipped tiles. Pointer-loaded HUD and font graphics also use native compression when beneficial. Unchanged transfers are preserved. These optimizations preserve decoded artwork and use existing game formats.

The allocation meter now labels the blue section **graphics extra**: new graphics allocations minus reclaimed original column bytes, floored at zero. Its tooltip separates allocations, reclaimed columns and reused data. This represents additional use of the editable allocation pool, not the ROM's total graphics footprint. Bank boundaries and fragmentation can still prevent a large import from fitting.

Measured user examples, preserving all pixels and keeping 2 MiB ROMs:

| Replacement | Before | Packed | Saved |
| --- | ---: | ---: | ---: |
| KICK sprites | 5,884 B | 5,548 B | 336 B |
| Icon wall texture 52 | 27,967 B | 27,912 B | 55 B |

The original texture 52 occupies 11,463 B and has 115 unique columns. The replacement has 256 unique columns and more detail. Native lossless compression cannot promise the same size for different artwork; the meter must show this real cost. Further substantial reduction would require simplifying the artwork.

Rebuild existing imports to use the new packing. The separately saved packed example projects use their corresponding original modified ROMs as the base: KICK.sfc or iconofshit.sfc. Original inputs are unchanged.

Validation: full converter suite, all 43 native tests, decoded pixel parity for both user ROMs, compressed screen/font round trips, native patch application, and a finite native boot with compressed graphics. Physical SNES hardware has not been tested. Features from 0.16 and earlier remain available; source-linked RL5934 remains emulator/hardware-only.



---

## Original file: editor/TOOLS-0.18.md

# DoomSNES tools 0.18 - Windows x64

## Default size optimization for texture and sprite imports

The Textures and Sprites tabs now default to **Balanced size** for new PNG/BMP imports. This deliberately reduces the artwork to up to 32 native palette colours and averages horizontal pairs of pixels. Image dimensions and every sprite transparency position stay unchanged. Preview shows the actual converted pixels, with a before/after native strip estimate.

Select another size / quality preset to immediately update a staged replacement:

- **Preserve quality (lossless):** restores the original imported pixels, mapped to the ROM palette. Native lossless compression still applies.
- **Balanced size:** up to 32 colours, 2 x 1 pixel detail blocks. Default for new texture/sprite imports.
- **Smaller:** up to 16 colours, 2 x 2 blocks.
- **Smallest:** up to 8 colours, 4 x 2 blocks; visibly coarser artwork.
- **Colours only:** up to 32 colours with full pixel detail.

Select existing ROM artwork and click **Apply to selected artwork** to optimize it without a source PNG. This stages a replacement; the input ROM is protected. To compare or restore full quality, choose Preserve quality. Restore original removes the replacement and returns to the base ROM. Original imported pixels are retained in saved projects/setups, so changing presets does not progressively degrade the image. Existing projects keep their already selected artwork until you explicitly apply a preset.

The optimizer uses deterministic weighted colour clustering, preserves transparent sprite pixels and does not add dithering. If a preset would fail to reduce independent strip size, the original image is kept. Reduced colour count alone does not change the native 8-bit pixel format: savings come from longer runs and more shared strips. Horizontal detail reduction is particularly effective because adjacent texture columns can then share data.

PNG compression does not travel into the ROM. PNG and BMP files with the same decoded colours produce the same native texture indices. Noisy detail, antialiasing and dithering can make a decoded image expensive even when its PNG is small. Palette mapping, detail reduction and native packing determine ROM usage.

Screens/HUD continue to use automatic native lossless compression where their format supports it, with flipped-tile sharing for screens. They are not passed through these wall/sprite presets: fonts and per-tile HUD palettes have different requirements. Skies retain their fixed raw native storage, so reducing sky colours does not free ROM bytes.

## Reference tools and ROM

The local DoomFX and ArchiveBKUP sources were compared. `doom-fx-reference/source/mkwall2.asm`, BuildWallImageStrip / BuildImageStrip / BuildWallStrip2, describes bottom-up signed run packets and sprite skip/repeat packets. FindWallImageStrip searches existing bank bytes for complete contained strips and partially overlapping endings. `Archivebkup/HD/source/mkwall2.asm` contains the corresponding strip database search; `mkwallvar.asm` documents new, reused and partially reused strips. RIPDOOM's `ripdoom5.asm` applies DoomReMapTable before writing indexed IFF art. The tool scripts use BaseRGBReMap. None of these make PNG bytes directly usable as texture data.

This release additionally shares complete encoded strips contained inside newly packed longer strips, following MKWALL's byte-stream search principle. It retains the 0.17 minimum packet encoder and native column reuse. It does not claim to reproduce the old tool's complete bank-global overlap algorithm or to use a new runtime texture format.

## Measured Icon texture example

For the supplied Icon texture 52, estimates after optimal column encoding and identical-column sharing are:

| Setting | Native strip bytes | Saving versus full quality |
| --- | ---: | ---: |
| Preserve quality | 27,912 | 0% |
| Balanced | 13,178 | 52.8% |
| Smaller | 9,066 | 67.5% |
| Smallest | 3,296 | 88.2% |

Additional contained-strip / cross-asset sharing and native bank placement affect final allocation. Analyze or Build updates the actual allocation meter. Strong presets visibly reduce image quality; the preview and Preserve quality option are provided for that choice. Original image data retained in a project is not copied into the game ROM.

Validation includes native substring sharing, reversible presets, transparent masks, PNG/BMP equivalence, exact changed/unchanged texture/sprite decoding after packing, 2 MiB ROM output, project rebuilds and converter UI checks. Prior release notes are retained. Physical SNES hardware has not been tested.



---

## Original file: editor/TOOLS-0.19.md

# DoomSNES tools 0.19 - Windows x64

In DoomSNESed sector mode, the 2D map shows internal sector numbers as #0, #1, etc. The selected sector's zero-based number also appears in the viewport header and as a read-only Internal sector number property, including the right-click sector editor. It is the native sector-table index, not the sector tag. Structural editing can renumber sectors. Labels remain inside visible sector regions where possible; very small or overlapping labels are suppressed until you zoom in. The selected ID remains visible in the header and properties.

Both tools now expose the complete native wall texture table instead of collecting only texture IDs referenced by initial map faces. Switch-on frames used only by the engine's animation were previously omitted. There are 63 entries: two skies and 61 wall textures, including all ten switch-off/on pairs. DoomSNESconv lists the two skies in Skies and the other 61 entries in Textures.

The six switch-on frames missing from the supplied textures.png list are:

| Native wall ID | Texture name |
| --- | --- |
| 96 | SW2BRN2 |
| 98 | SW2BRNGN |
| 100 | SW2EXIT |
| 106 | SW2GSTON |
| 112 | SW2SLAD |
| 114 | SW2WOOD |

Texture thumbnails, the converter list and editor property dropdowns include DoomFX names and switch off/on labels. Native IDs are byte offsets into the wall table (twice the texture index); exported PNG filenames are not native texture IDs. The ordering/names were verified against the local DoomFX WallList and TextureList. Existing ROM pixels and switch animation code are unchanged. The same complete catalog permits PWAD imports and replacement graphics to target these frames.

Version 0.18's reversible size/quality settings are retained. Existing projects and ROMs are preserved. Validation covers complete retail/source texture decoding, every switch preview, picker entries, named-value round trips, PWAD switch mapping, read-only sector IDs, sector-label rendering, hidden-switch replacement/placement and native map reimport.



---

## Original file: editor/TOOLS-0.20.md

# DoomSNES tools 0.20 - Windows x64

PC monster-only blocking is now dropped during conversion. It no longer becomes native impassable-for-everyone. An explicit PC impassable flag is preserved, including when both flags were present. One-sided walls remain solid. The flag is dropped before closest-action compatibility is checked, so a now-traversable two-sided line can retain a supported walk trigger. The report lists the change.

Masked middle textures on two-sided portals (fences/grilles) are omitted by default, even when Allow reported substitutions for unsupported content is off. The front and back masked images are both omitted. Existing upper/lower surfaces, sector links, geometry, actions and explicit blocking remain. A visually removed fence can therefore still be impassable if its PC line was explicitly flagged impassable.

These defaults apply to Analyze, Build and Auto configure. The general substitutions option is still required for other unsupported content, such as PC objects absent from the SNES game; it is not silently enabled by these changes. Reconvert the source PWAD to apply the new flag behavior to an existing conversion.

## Check level capacity

Removing a fence texture leaves its sector boundaries in place. If a map exceeds the sector limit, try merging compatible sectors or simplifying the geometry in your map editor. Removing enemies only reduces the object count.

Capacity failures now report the actual sector, vertex and linedef counts alongside their limits. Expanding the SFC file does not remove these engine limits.

Version 0.19's full texture catalog and internal sector numbers, and 0.18's size/quality presets, are retained. Validation covers all combinations of monster-only/explicit blocking, strict-mode front/back fence omission, secret/automap flags, portal connectivity, walk-trigger mapping, native build/reimport and sector capacity checks. Original inputs and previous releases are unchanged.



---

## Original file: editor/TOOLS-0.3.md

# DoomSNESed 0.3 and DoomSNESconv

Run the tools from the DoomSNESTools build folder.

## Editor controls

- Arrow keys pan the 2D grid; Shift pans faster. Middle drag and wheel zoom remain available.
- Ctrl+click linedefs or sectors to toggle multiple selections. Shift/Ctrl selection also works in the item list. Property changes and the surface browser apply to every selected item; differing values show as mixed.
- Right-click in Linedefs or Sectors mode to open a property window. Select a texture/colour field and click **Browse selected texture / colour** for thumbnails. Apply commits the window as one undo step; Cancel restores the previous map.
- Linedef properties include actions, tags, collision/automap flags, front/back textures and offsets. Double-sided state follows **Back sector**: use another sector index, or -1 for a solid wall. This changes topology and must pass the native map check.
- Sector properties include effects, tags, heights, brightness, native darkness, and palette colours. Floors offer 1..254, ceilings 1..255; 255 is ceiling sky. Existing colour 0 still round-trips unchanged.
- Thumbnails and 3D textures now display the ROM's bottom-up columns in the correct orientation.
- Undo stores one map instead of all 22. Held-key repeats no longer add undo/redo actions. Drawing uses a surface lookup, snapping scans vertices once, and decoded textures are cached.

## DoomSNESconv

Open **DoomSNESconv.exe**. It uses the editor's green theme and a default Windows executable icon. Select the unmodified Doom USA ROM and a classic Doom 1 IWAD/PWAD. Uncheck unwanted levels, or use **First only**. Conversion runs in the background.

The converter rebuilds native BSP, segments, collision, platform and object data from classic map lumps. DoomFX TextureList maps PC wall names and aliases to existing ROM wall IDs. FLOORLIST maps flats to solid palette colours; ceiling sky is 255. PC graphics are not copied into the ROM.

Unsupported actions, objects, custom texture names and masked portal textures stop conversion unless **Allow reported substitutions / omissions** is checked. PC unpegging, monster-only blocking and different front/back offsets have native-format limitations, reported with the other substitutions.

**Merge adjacent identical static sectors** joins matching heights, colours, brightness and normal behavior. It preserves action-linked/tagged sectors and blocking boundaries, removes redundant shared walls, and removes unused vertices/faces. It does not delete gameplay areas to force a fit.

Maps must fit the engine's RAM limits and an available native ROM allocation. The converter checks budgets and tries larger available slots. Play starts at E1M1; when necessary, its map tables point to the first converted map's storage slot. Selected maps run in WAD order. Secret exits follow the same campaign. The last exit routes to native level 27 for the episode 3 ending; original early difficulty endings are disabled.

Export creates a separate `.sfc`, `.sned` project and `.conversion.txt` report. The source ROM and WAD cannot be overwritten. Use the exported ROM in a compatible SNES emulator. The editor project contains converted geometry in its allocated slots; editor Apply/export does not recreate the converter's campaign routing or start alias. The converter's ROM is the playable campaign artifact.

CLI example:

```powershell
Start-Process -Wait build/DoomSNESconv.exe -ArgumentList '--convert "Doom (USA).sfc" "levels.wad" "custom.sfc" --first --merge --allow-substitutions'
```

Omit `--first` for all maps, or specify markers such as `E1M1 E2M3`. There are at most 22 storage slots; start aliasing can reduce available storage by one. Hexen/UDMF, Doom 2 map markers, custom graphics, and arbitrary PC engine features are unsupported.

Validation covers editor interaction/undo, texture orientation, palette range, original-map round trips, native gameplay regressions, WAD filtering, conservative merging, native reimport, checksums and overwrite protection. Full playthroughs of arbitrary converted WADs and the exported ending sequence still need external emulator testing.

See README.md for the original editor controls and native engine limits. Its older statement that no WAD converter is included is superseded by this document.


---

## Original file: editor/TOOLS-0.4.md

# DoomSNESconv 0.4 and DoomSNESed campaign support

DoomSNESconv embeds Logo3.png as its Windows icon and uses that embedded icon in the green window banner. It needs no loose PNG or ICO at runtime. The input label is **PWAD**; compatible Doom 1 IWADs remain accepted.

## Convert and preview a campaign

1. Open DoomSNESconv.exe.
2. Select the original Doom USA SNES ROM and your PWAD. Select levels in the left list. For WADs containing more than 22 maps, First only is selected initially.
3. Choose optimization options and click **Analyze selection** to check geometry, byte budgets and per-skill object pools without exporting a ROM/project/patch.
4. Click **Build campaign**. It creates `.sfc`, `.dse`, `.sned`, and `.conversion.txt` files beside the chosen output.
5. Choose **Play preview** to test the campaign in the tools.

**Open campaign** accepts an existing `.dse` or converted `.sfc` with its matching `.dse` sidecar. Keep that sidecar with the ROM. Emulator users can use the `.sfc` directly. Neither the base ROM nor the PWAD is modified. A converted ROM without its sidecar must be rebuilt with this converter for native play.

`--campaign "custom.sfc"` also selects `custom.dse`. Campaign selection applies to that game process and overrides the editor's active patch for that process. Launching the game normally uses its usual editor/original-level selection. Custom campaigns are local play only.

The campaign patch format includes source and result hashes. This version supports level data, specific campaign routes, the first-map alias and checksum fields. Use the matching source ROM.

## Optimization options

**Auto configure**, beside Build campaign, checks every PWAD map and selects maps that fit native allocations with conservative object/BSP limits. It enables preferred geometry optimizations and reports why each map was selected or disabled. Visual lighting changes, monster removal and scenery removal remain off. Review the report and selected levels before building; a storage recommendation does not prove that every custom puzzle remains solvable.

## Import graphics

Open **Textures / skies / sprites**, choose the base ROM, then **Load ROM graphics**. The selector offers walls/skies, native sprite frames, and title/Williams artwork. Every list entry shows its required pixel dimensions. Select an entry to preview it; **Export PNG** creates an editing template. **Import PNG / BMP** stages its replacement; **Restore original** removes that replacement.

- Wall textures and both sky panoramas retain their original dimensions and use the original 256-colour gameplay palette. Imported pixels are matched to that palette. Sky data uses the engine's raw 128 × 128 bottom-up column format, independently of wall RLE.
- All 232 native sprite frames are available. Verified monster frame names are shown where known; other frames retain their native number. PNG alpha below 128 becomes transparent. Each animation frame is replaced individually; dimensions, animation timing and object collision remain unchanged.
- Williams and title images require 256 × 224 pixels and are quantized to 16 colours. Export an original screen to use as a size/layout reference. Import builds SNES 4bpp tiles, a tile map and BGR555 palette. Existing overlays and other palette banks are preserved. Highly detailed artwork may need simplification to fit available contiguous allocations.

Click **Analyze selection** to validate graphics alongside the selected levels, then **Build campaign**. Replacements are included in the `.sfc`, native `.dse` patch and editable `.sned` project. The map editor's wall previews also show imported wall artwork when that project is opened.

The bottom meter reports the **last analysis/build**: green is compiled maps, blue is additional graphics, and grey is unused space in those selected map allocations. A failed conversion shows red and gives details in the report. Graphics borrow only unused tails of converted map allocations; unselected retail maps are preserved. Fixed sky replacements use their existing allocations and consume no additional space. Total ROM size stays 2 MiB. This meter does **not** yet account for imported audio: MID/MUS music conversion, WAV sample replacement and their allocation categories are not implemented in this build. The reference tree uses external Sculptured Software music assets/tools; no host-only audio is exported as supposedly hardware-compatible data.

| Option | Effect |
| --- | --- |
| Merge matching static sectors | Joins adjacent sectors with identical heights, surfaces and lighting. Preserves tagged/action-linked sectors and blocking boundaries. |
| Weld identical vertices | Unifies exact coordinate matches. Unused vertices/faces are cleaned up independently. |
| Collapse collinear walls | Joins degree-two, solid wall segments only when flags, sectors, textures and texture phase agree. Preserves junctions and action/tag lines. |
| Disconnected-area visibility | Builds the native REJECT mask to skip enemy sight tests between disconnected portal components. Closed doors remain connected; this does not hide potentially visible rooms behind doors. |
| Compact tags | Renumbers matching line/sector groups into 1..255, including PC tags above 255. Zero stays zero. More than 255 distinct groups still require source-map changes. |
| Smallest fitting allocation | Conserves large native slots. E1M1 is preferred for the first map when it fits. Larger first maps can be stored elsewhere and aliased into the game start. |
| Static lighting steps | Optional 8/16/32/64-unit quantization of normal untagged sectors. Changes appearance and may enable more sector merging. |
| Monsters per skill | Optional 16/32/48/64/80 cap. Removes distant ordinary monsters per skill; preserves Barons, Cyberdemons, Spiderdemons, player/teleport starts, keys and pickups. Changes combat. |
| Remove scenery | Removes decorative types 50..63, including their collision. Keeps barrels, keys, pickups and starts. Changes scenery/navigation. |

Lighting, monster reduction and scenery removal are off by default. Reports show before/after counts, compiled vertices/segments/subsectors, geometry/data bytes versus capacity, object pools per skill, and substitutions. Optimizations do not remove rooms or change wall coordinates to force a map into ROM. Complex geometry, action/platform limits and engine RAM limits still apply.

## Closest supported action replacements

Enabled by default, **Replace unsupported actions with the closest SNES behavior** uses the PC action descriptions and DoomFX native behavior. Examples:

| PC behavior | SNES replacement |
| --- | --- |
| Fast walk-once door open/stay (109) | Normal-speed walk-once door open/stay (2) |
| Fast repeating lift (120) | Normal-speed repeating lift (88) |
| Fast 16-unit stairs (100/127) | Normal-speed 8-unit stairs (8/7) |
| Secret walk exit (124) | Normal walk exit (52), following selected campaign order |
| Random sector flicker (17) | Random sector blink (1) |
| Timed sector door (10/14) | Initially closed, manually operated open/wait/close door, when boundary actions can be preserved |

The conversion report names each source and target action. Approximation can change speed, activation, repetition, texture changes, damage or stair height. W1/WR mean walk once/repeat; S1/SR mean Use once/repeat; D1/DR mean manual door once/repeat. A switch-to-walk approximation on a one-sided wall is rejected because it would be unusable. A timed-door approximation stops if it would overwrite existing boundary actions.

There is no blind replacement for unknown effects or remote key behavior with no suitable native operation. Conversion stops by default. **Allow reported substitutions for unsupported content** explicitly permits remaining unsupported actions/objects to be omitted and unknown textures to use a fallback. Inspect those reports and playtest progression. Custom scripts, UDMF/Hexen maps, arbitrary generalized actions, PC flats and custom graphics are not implemented as equivalent native features.

## Continue editing in DoomSNESed

Open the generated `.sned` with the original base ROM. It retains campaign order, the first-map storage alias and the final ending. The editor selects the first converted map's storage slot. Rebuilding or editing a sector keeps the routing; Apply/export automatically writes the campaign patch format. Apply then launch the game normally to play the edited active campaign, or export a named `.dse` and open it in the converter. Older 0.3 converter projects lacked this metadata; reconvert them to retain campaign behavior.

## CLI and validation

```powershell
Start-Process -Wait build/DoomSNESconv.exe -ArgumentList '--convert "Doom (USA).sfc" "levels.wad" "custom.sfc" --first --merge --allow-substitutions'
Start-Process -Wait build/DoomSNESconv.exe -ArgumentList '--analyze "Doom (USA).sfc" "levels.wad" --first --merge --lighting=16 --monsters=48 --remove-scenery --allow-substitutions'
```

Specific map markers can replace `--first`. Other switches are `--strict-actions`, `--no-weld`, `--no-collapse`, `--no-compact-tags`, `--no-best-fit`, and `--no-reject`. CLI `--merge` enables sector merging. The last CLI report is saved as DoomSNESconv-last-run.txt beside the tool; failures write DoomSNESconv-error.log.

Self-tests cover action fallback/rejection, timed-door conversion, safe wall collapse, tag compaction, visibility bits, object/lighting options, campaign project round-trip, embedded icons and protected source files. Previous tests included exit routes, campaign progression and larger-slot aliases. Arbitrary PWADs still require gameplay testing.


---

## Original file: editor/TOOLS-0.5.md

# DoomSNESconv 0.5 and DoomSNESed campaign support

DoomSNESconv embeds Logo3.png as its Windows icon and uses that embedded icon in the green window banner. It needs no loose PNG or ICO at runtime. The input label is **PWAD**; compatible Doom 1 IWADs remain accepted.

## Convert and preview a campaign

1. Open DoomSNESconv.exe.
2. Select the original Doom USA SNES ROM and your PWAD. Select levels in the Maps tab. For WADs containing more than 22 maps, First only is selected initially.
3. Choose options in Optimization and click **Analyze selection** to check geometry, byte budgets and per-skill object pools without exporting a ROM/project/patch.
4. Click **Build campaign**. It creates `.sfc`, `.dse`, `.sned`, and `.conversion.txt` files beside the chosen output.
5. Choose **Play preview** to test the campaign in the tools.

**Open campaign** accepts an existing `.dse` or converted `.sfc` with its matching `.dse` sidecar. Keep that sidecar with the ROM. Emulator users can use the `.sfc` directly. Neither the base ROM nor the PWAD is modified. A converted ROM without its sidecar must be rebuilt with this converter for native play.

`--campaign "custom.sfc"` also selects `custom.dse`. Campaign selection applies to that game process and overrides the editor's active patch for that process. Launching the game normally uses its usual editor/original-level selection. Custom campaigns are local play only.

The campaign patch format includes source and result hashes. This version supports level data, specific campaign routes, the first-map alias and checksum fields. Use the matching source ROM.

## Optimization options

**Auto configure**, beside Build campaign, checks every PWAD map and selects maps that fit native allocations with conservative object/BSP limits. It enables preferred geometry optimizations and reports why each map was selected or disabled. Visual lighting changes, monster removal and scenery removal remain off. Review the report and selected levels before building; a storage recommendation does not prove that every custom puzzle remains solvable.

## Import graphics

Choose the base ROM, then open **Textures**, **Skies**, **Sprites** or **Screens** and click **Load from base ROM**. Every list entry shows its required pixel dimensions. Select an entry to preview it; **Export PNG** creates an editing template. **Import PNG / BMP** stages its replacement; **Restore original** removes that replacement.

- Wall textures and both sky panoramas retain their original dimensions and use the original 256-colour gameplay palette. Imported pixels are matched to that palette. Sky data uses the engine's raw 128 × 128 bottom-up column format, independently of wall RLE.
- All 232 native sprite frames are available. Verified monster frame names are shown where known; other frames retain their native number. PNG alpha below 128 becomes transparent. Each animation frame is replaced individually; dimensions, animation timing and object collision remain unchanged.
- Williams and title images require 256 × 224 pixels and are quantized to 16 colours. Export an original screen to use as a size/layout reference. Import builds SNES 4bpp tiles, a tile map and BGR555 palette. Existing overlays and other palette banks are preserved. Highly detailed artwork may need simplification to fit available contiguous allocations.

Click **Analyze selection** to validate graphics alongside the selected levels, then **Build campaign**. Replacements are included in the `.sfc`, native `.dse` patch and editable `.sned` project. The map editor's wall previews also show imported wall artwork when that project is opened.

The bottom meter measures the last Analyze/Build: green maps, blue graphics, purple music plus shared audio tables, orange sound samples, and grey free ROM space. All imports share the unused tails of converted map allocations. Fixed sky replacements use their existing space. Per-section audio meters also show SPC limits. A failed conversion shows red and leaves the source files unchanged. Total ROM size remains 2 MiB.



## Closest supported action replacements

Enabled by default, **Replace unsupported actions with the closest SNES behavior** uses the PC action descriptions and DoomFX native behavior. Examples:

| PC behavior | SNES replacement |
| --- | --- |
| Fast walk-once door open/stay (109) | Normal-speed walk-once door open/stay (2) |
| Fast repeating lift (120) | Normal-speed repeating lift (88) |
| Fast 16-unit stairs (100/127) | Normal-speed 8-unit stairs (8/7) |
| Secret walk exit (124) | Normal walk exit (52), following selected campaign order |
| Random sector flicker (17) | Random sector blink (1) |
| Timed sector door (10/14) | Initially closed, manually operated open/wait/close door, when boundary actions can be preserved |

The conversion report names each source and target action. Approximation can change speed, activation, repetition, texture changes, damage or stair height. W1/WR mean walk once/repeat; S1/SR mean Use once/repeat; D1/DR mean manual door once/repeat. A switch-to-walk approximation on a one-sided wall is rejected because it would be unusable. A timed-door approximation stops if it would overwrite existing boundary actions.

There is no blind replacement for unknown effects or remote key behavior with no suitable native operation. Conversion stops by default. **Allow reported substitutions for unsupported content** explicitly permits remaining unsupported actions/objects to be omitted and unknown textures to use a fallback. Inspect those reports and playtest progression. Custom scripts, UDMF/Hexen maps, arbitrary generalized actions, PC bitmap flats remain palette-colour surfaces. Custom WAD graphics are not imported automatically; use the asset tabs for PNG/BMP replacements.

## Continue editing in DoomSNESed

Open the generated `.sned` with the original base ROM. It retains campaign order, the first-map storage alias and the final ending. The editor selects the first converted map's storage slot. Rebuilding or editing a sector keeps the routing; Apply/export automatically writes the campaign patch format. Apply then launch the game normally to play the edited active campaign, or export a named `.dse` and open it in the converter. Older 0.3 converter projects lacked this metadata; reconvert them to retain campaign behavior.

## CLI and validation

```powershell
Start-Process -Wait build/DoomSNESconv.exe -ArgumentList '--convert "Doom (USA).sfc" "levels.wad" "custom.sfc" --first --merge --allow-substitutions'
Start-Process -Wait build/DoomSNESconv.exe -ArgumentList '--analyze "Doom (USA).sfc" "levels.wad" --first --merge --lighting=16 --monsters=48 --remove-scenery --allow-substitutions'
```

Specific map markers can replace `--first`. Other switches are `--strict-actions`, `--no-weld`, `--no-collapse`, `--no-compact-tags`, `--no-best-fit`, and `--no-reject`. CLI `--merge` enables sector merging. The last CLI report is saved as DoomSNESconv-last-run.txt beside the tool; failures write DoomSNESconv-error.log.

Self-tests cover action fallback/rejection, timed-door conversion, safe wall collapse, tag compaction, visibility bits, object/lighting options, campaign project round-trip, embedded icons and protected source files. Previous tests included exit routes, campaign progression and larger-slot aliases. Arbitrary PWADs still require gameplay testing.

## MIDI / MUS music

The converter has separate **Maps**, **Optimization**, **Textures**, **Skies**, **Sprites**, **Screens**, **Music**, **Sounds** and **Report** tabs. Maps also has **Save converter setup** / **Open converter setup**. A `.snconv` setup preserves checked levels, options and staged asset bytes; keep the original base ROM and PWAD available. Exported `.sned` projects preserve native audio when edited in DoomSNESed. To change voice/time options after reopening a setup, reimport the source score.

1. Load your PWAD, then select a map in **Music**.
2. Choose 1..7 music voices (default 6, leaving room for effects). Set an optional duration limit; zero keeps the whole score. Choose whether it loops.
3. Click **Import MID / MUS**. **Apply settings** recompiles the source imported in this session. **Assign to included maps** shares the same song among currently checked maps. **Use original music** removes an assignment.
4. Review the conversion report and SPC meter, then Analyze and Build. Only included maps receive music assignments. Choose Play preview to hear the result.

Supported input is Standard MIDI format 0/1 with PPQN timing, or PC Doom MUS. The reader handles tempo changes, program changes, sustain, channel volume/expression and velocity. Pitch bend is approximated at note onset. MIDI format 2, SMPTE timing, custom SysEx instruments, modulation and General MIDI reverb/chorus are not reproduced. Files are limited to 16 MiB and one hour of score time.

This version uses the ROM's existing E1M1 guitar/bass/percussion bank. Bass programs map to bass, drums to the closest included percussion, and other GM timbres to guitar. It does not import soundfonts. Notes are quantized to a 30 Hz timing grid and eight velocity levels. Overlapping notes beyond the voice limit are omitted or shortened, with counts reported. Long sustained notes retrigger when their duration exceeds the command limit. These are audible concessions; test the result in game.

The native sequence window is **9383 bytes**. Compact relative/absolute note commands reduce size; identical assigned scores share one ROM payload/module. Scores exceeding the SPC window must use fewer voices, a shorter duration or simpler passages. The full PC E1M1 MUS score was checked as a larger example. Map-slot aliases also carry their music assignment into the episode-1 start.

## WAV sound replacement

1. In **Sounds**, click **Load native sample slots** and choose a waveform. Names, resident/streamed status and shared effect aliases are shown.
2. Choose silence trimming, optional peak normalization and one-shot/loop playback. **Fit duration** is off by default; enabling it explicitly allows truncating the tail to the SPC limit.
3. Click **Import WAV** and review the sample report/meter. **Preview original** and **Preview replacement** play decoded samples; gameplay retains the original effect envelope and pitch variations. **Restore original** removes the staged replacement.
4. Analyze/Build to include it in both the hardware-format `.sfc` and native `.dse` patch.

WAV input accepts PCM 8/16/24/32-bit or 32-bit float, 1..8 channels, 4..192 kHz, up to 64 MiB / two minutes. Audio is mixed to mono, low-pass resampled to 11025 Hz, optionally normalized and encoded with adaptive native BRR filters. One-shot samples receive a short end fade. Looping samples loop from the beginning; edit the source to make the seam smooth.

All **36 native waveform slots** can be viewed, including the original silent/unused resident placeholders. Streamed effects have a **3321-byte** SPC slot (roughly half a second at 11025 Hz). Resident slots keep their original, often smaller allocations. A replacement affects all aliases listed for that waveform, including distance variants. The report explicitly records truncation. Replacing a placeholder may affect any instruments that reference it; ordinary effects should use their named slots.

## Audio allocation and native compatibility

The bottom ROM meter includes compiled maps, extra graphics, converted sequences, shared audio tables, BRR samples and remaining allocation. Music and Sounds also have independent SPC meters. ROM space and SPC space are separate constraints: a large ROM allocation does not increase the sequence window or sound buffers. Oversized imports stop before export. The unmodified base ROM is hash checked and is never rewritten.

The complete ArchiveBKUP `MUSIC_C`, `MUSIC_I`, `MUSIC_L`, `MUSIC_T`, `MUSIC_O.C`, boot and driver artifacts match this retail ROM byte for byte. The implementation follows DoomFX `spmus2.asm` module/chunk lists, `musicdrv.a` upload/decompression, `rlsound.a` streamed sample slots and `doommus.asm` / `dcom.i` metadata. Original instruments and driver code are taken from the user's ROM. New scores, resident waveform uploads and streamed BRR data use those native paths; playback is not replaced with host MIDI/WAV audio.

The new `DSEAUD4` patch profile permits only the relevant data and verified table operands. Native validation checks table relationships, chunk lengths, SPC ranges, song selections, hashes and the ROM checksum. Graphics-only and older map/campaign patches remain supported. Physical hardware was not tested here.

CLI examples (PowerShell):

```powershell
.\build\DoomSNESconv.exe --convert "Doom (USA).sfc" "levels.wad" "custom.sfc" E1M1 --merge "--music=E1M1:C:\music\score.mid" "--wav=10:C:\sounds\pistol.wav"
.\build\DoomSNESconv.exe --analyze "Doom (USA).sfc" "levels.wad" E1M1 "--music=E1M1:C:\music\score.mus" --music-voices=4 --music-seconds=60
```

Additional audio options: `--one-shot-music`, `--fit-sounds`, `--loop-sounds`, `--keep-silence`, `--no-normalize`. Waveform numbers are shown in the Sounds tab. CLI status/report files remain beside DoomSNESconv.exe.

Validation: editor self-tests include music parsing, BRR quality, retail waveform decoding, explicit fit/rejection, voice limits, project round-trip and first-map music aliasing. `tests/validate_doomsnesconv_audio.ps1` verifies custom sequence upload, active DSP voices, resident WAV upload and pistol BRR streaming in the native runtime. `SNESRECOMP_DUMP_AUDIO=1` adds ARAM/DSP snapshots to scripted state dumps for this check.



---

## Original file: editor/TOOLS-0.6.md

# DoomSNESconv 0.6 - music workstation and original-ROM assets

Keep DoomSNESconv.exe beside DoomSNESAudio.dll, preview-runtime and
editor-data. Windows x64 and .NET Framework 4.x are required. The original map,
graphics and sound conversion features are described in `TOOLS-0.5.md` in source.

## Edit the original game without a PWAD

Choose an unmodified Doom (USA) ROM. Leave PWAD empty, or click **Use original
ROM levels (no PWAD)** in Maps. Music lists the 22 retail map slots. Import music,
sounds or graphics, Analyze, then **Build ROM**. The source stays unchanged.
The export includes `.sfc`, `.dse`, `.sned` and a conversion report. Save/open
converter setup (`.snconv`) keeps staged imports and editable music source notes.

ROM-only exports expand to 4 MiB, storing new assets in Super FX banks $60-$7D;
$7E/$7F are excluded because they are CPU RAM. Every original map allocation,
episode route and difficulty gate is preserved. Choose Play preview to test
inside the tools or open the exported .sfc in a compatible emulator.
Expanded Super FX ROMs require compatible hardware or emulator support.

## Music

* **Import MID / MUS** reads a score and chooses a native instrument bank.
* **Instruments / channels** assigns each MIDI channel/program combination to a
  native sample/patch, with transpose (-48..48 semitones) and mute. Channel 10
  exposes individual GM drum notes so kick, snare and hi-hat remain independent. Choose among
  18 original level/intermission banks. Instrument audition runs the retail SPC
  driver. Bank-local sample sets and sequence capacities differ; arbitrary samples
  from different banks cannot be combined in one song in this version.
* **Auto match closest bank** compares GM instrument families to the ROM's
  available timbres. This is a musical approximation, not soundfont matching.
  Generic native patch labels retain their patch/wave numbers for auditioning.
* **Apply settings** recompiles manual assignments with the voice/time limits.
* **Auto convert / fit** tries the full duration,
  reducing voices, timing detail and velocity levels to fit SPC sequence RAM.
  If necessary it shortens the score. The report names every concession.
  **Keep instrument assignments when fitting** is enabled by default; disable it
  to also choose a new bank automatically.
* **Play source** uses the Windows MIDI synthesizer for the interpreted source
  notes; MUS timing is interpreted directly. The PC soundfont may differ from the
  original author's. MIDI/MUS pitch bends are retained for native conversion,
  including changes during held notes and MIDI RPN bend sensitivity. Native
  playback quantizes bend timing to the selected conversion clock and clamps
  pitches to the SNES DSP range. Bends add sequence bytes; check the allocation
  report after conversion. Modulation/reverb/SysEx are omitted.
* **Play converted (SPC)** renders the original SPC700 driver and DSP through the
  same audio core as gameplay. It also plays original map music when no replacement
  is staged. Preview length is adjustable up to 600 seconds; Stop cancels playback
  and discards a pending render. Instrument/score rendering runs off the UI thread.

Conversion has 1..7 music voices, with at least one DSP voice available for effects.
Dense notes can be shortened or omitted. Native timing is 30 Hz; fitting can use
coarser note placement. Sequence meters measure the selected bank's actual capacity.

## Sound effects

Load the native sample list, then choose a shared effect alias. **Preserve WAV pitch
for selected effect** measures that effect's hardware playback rate using the
original SPC driver, then resamples the WAV at that rate before BRR encoding.
This compensates for effects that play above or below 11025 Hz. Aliases sharing a
waveform still retain their intentional pitch differences. Imports are tuned to
the selected alias; a variable-pitch effect can still vary during gameplay.

Both sound preview buttons execute the original driver, including its pitch and
envelope. No editor-only playback pitch is written into game code. Silence trimming,
normalization, looping and explicit tail fitting remain available. Streamed samples
retain their 3321-byte SPC limit; resident slots retain their original allocations.

## Episode intermission artwork

Screens now lists **Episode 1**, **Episode 2** and **Episode 3 intermission** alongside
the Williams logo and title. Import a 256 x 224 PNG/BMP. Images are quantized to 16
SNES colors and converted to native 4bpp tiles, map and palette transfers. Existing
score text, splats and overlays remain part of the original game. Export PNG and
Restore original work for each screen. These screens work with PWAD campaigns and
ROM-only projects; a one-level campaign ending at the final text may never display
a normal episode-map intermission.

## Ending Text and Credits

**Ending Text** edits all three episode stories independently. Changes refresh
automatically over the corresponding original/staged intermission image using
the actual decompressed ROM font. Each story starts at column 1, row 4 and allows
30 characters per line, up to 24 rows. **Wrap to 30 columns** wraps long paragraphs.
The original byte allocations are 469, 495 and 531 bytes, including line commands
and the terminator. The status shows usage; shorten text if it exceeds the limit.
ASCII space through `~` is supported; unsupported characters are rejected.

**Credits** selects page 1 or 2 and edits text, row and column for each native entry,
with a live preview over the title artwork. Pages are independent even when the
original entries shared strings. Keep text within the 32-column, 28-row screen;
blank text hides an entry. Native entry counts are retained. New strings are
allocated in the campaign/expanded asset area. Title/background changes affect
both pages, matching the original game's shared title artwork. The original game
controls when its credits cycle appears; text editing does not change that schedule.

Invalid drafts are shown in red and block Analyze, Build and setup saving until
fixed or restored. Valid stories/credits persist in converter setups and projects.
Preview text uses native glyphs; hardware blending and display scaling can differ
slightly from the editor's enlarged image.

## Developer commands and references

```
DoomSNESconv.exe --mod-rom original.sfc modded.sfc --music=E1M1:score.mid --auto-music
DoomSNESconv.exe --mod-rom original.sfc modded.sfc --wav=10:sound.wav --fit-sounds
DoomSNESconv.exe --analyze-rom original.sfc unused --music=E1M1:score.mus --auto-music
```

The CLI uses the automatic GM/native bank matcher. Per-alias WAV pitch compensation
is currently exposed in the UI; CLI WAV imports retain the existing 11025 Hz default.

References: Randal Linden's DoomFX `musicdrv.a`, `score.a`; ArchiveBKUP's original
`MUSIC_I/L/T/O.C`, `MUSIC_B.C`, `MUSIC_D.C`, Sculptured Software `dcom.i`, `PatchList`
and `midinfo.txt`. Driver/sample bytes are read from the user's original ROM;
none are embedded in the tools or audio library.

Validation includes original-map round trips, native playback in all 18 banks,
long-score fitting, rate-correct BRR duration, expanded-ROM patch validation and
transactional rejection of altered code/maps/routes, plus episode image round trips.
The native runtime checks all three episode images/stories and both credits pages.


---

## Original file: editor/TOOLS-0.7.md

# DoomSNES tools 0.7 - native music mapping and editable HUD artwork

Windows x64. Keep DoomSNESconv.exe beside preview-runtime,
DoomSNESAudio.dll and editor-data. See DOOMSNES-TOOLS-0.6.md for the rest of
music, sound, map, story and credits editing.

## Screens, font, weapons and status bar

In Screens, click Load from base ROM. The list now includes the text font,
status bar background, digits, all 32 faces, weapon indicators, keys, and master
tile sheets for all eight weapons. Every entry states its required image size.
Export PNG first, edit that template, then Import PNG / BMP. Restore original
removes the selected replacement. PNG transparency is retained; colours are
matched to each asset's native palette, including weapon flash palettes.

The font uses 8 x 8 glyphs in ASCII order starting at space (32). Its padded
last row contains unused image space. Replacing it updates the story, credits
and menu font together. Ending Text and Credits previews use the staged font.
The faces sheet is eight 24 x 32 faces across and four rows down. Weapon sheets
contain native 8 x 8 master tiles shared by the existing animation frames;
editing a shared tile changes every frame using it. Frame shapes, positioning
and palette assignments are preserved. Padded tiles at the end of a sheet are
not stored. These imports work in ROM-only and custom campaign exports.

## Music corrections and muting

Native BSN instrument IDs are now used for matching, rather than the numeric
proximity of BRR waveform slots. In particular, patch 45 is bass and patch 46
is the kick drum. Automatic melodic assignments exclude percussion patches.
Drum conversion uses native kit pitches (for example snare 75 and hi-hat 68),
with separate kick, snare, tom, crash, ride and hi-hat choices. Missing GM
instruments and unavailable drums still use approximations within the chosen
bank; audition and Transpose remain available for adjustment.

Instruments / channels has Mute all, Unmute all, Mute channel and Unmute channel.
Muting channel 10 includes every percussion row. Checkboxes commit immediately;
bank changes and Auto match preserve mute selections. Source MIDI playback,
SPC playback and ROM compilation now use the same mute decisions. All-muted
scores compile to valid silent tracks rather than leaving an older score staged.

For a project saved by 0.6, open Instruments / channels and use Auto match
closest bank, then Use assignments. Existing saved manual assignments are
retained until you rematch; they are not silently rewritten. Auto fit preserves
mute selections even when instrument reassignment is enabled.

Reference analysis used retail SPC-driver execution and music banks extracted
from the user's original USA ROM, the original DOOM.WAD MUS scores, and
DoomFX/ArchiveBKUP source. C:\projects\midireference was empty during this build;
no external MIDI or .spc reference files were available. Hardware playback has
not been tested. ROMs and reference music are not included in this distribution.



---

## Original file: editor/TOOLS-0.8.md

# DoomSNES tools 0.8 - open modified ROMs and embedded converter branding

Windows x64. Keep DoomSNESconv.exe beside preview-runtime, DoomSNESAudio.dll
and editor-data. Earlier feature guides are DOOMSNES-TOOLS-0.7.md and
DOOMSNES-TOOLS-0.6.md.

## Open and edit a modified Doom ROM

Browse for the file in Base ROM (USA), just as for an original ROM.
Compatible Doom USA ROMs are accepted at 2 MiB or 4 MiB, including files with
a 512-byte copier header. A previous converter export can be opened without
its .dse, .sned or .snconv sidecars. Leave PWAD empty to edit the music, sounds,
graphics, ending text and credits already in that ROM. Restore original means
restore the artwork/text/sound from the selected base, including its existing
modifications. Changing base files refreshes the cached asset previews.

Build ROM writes a new .sfc and preserves the selected base file. Existing
expanded allocations are reserved; new imports use later expansion banks.
The meter reports the space available for additional imports. Previous data is
not automatically reclaimed, so repeated edits eventually exhaust expansion
space or the native audio table limits. A no-edit rebuild of a supported 4 MiB
converter export is byte-identical. Existing map routes are preserved in asset
mode. Engine signatures and map structures must retain the supported USA
layout; regional revisions and arbitrary engine/layout hacks are not supported.
Campaigns with already changed routing may not support replacing their entire
PWAD map set; use the original base to create a fresh campaign.

The binary ROM retains playable converted music, but the original MIDI/MUS
source and manual channel settings cannot be reconstructed from it. Keep your
.snconv setup if you want to resume editing those source arrangements.

## Preview and exact-base patches

Select Play preview in the tools to test a supported ROM. Keep the .dse with
its matching .sfc. The .dse patch also requires the exact base ROM it was
created against. Use the exported .sfc for external SNES testing.

## Embedded branding

DoomSNESconv.exe contains the Logo3 Windows icon, an embedded ICO resource and
an embedded original PNG. The title bar and green header load their branding
from the executable, with no loose icon or PNG file required at runtime.

No ROMs, WADs, soundbanks or reference music are included in the build.



---

## Original file: editor/TOOLS-0.9.md

# DoomSNES tools 0.9 - music timing, free sample assignment and ROM editing

Windows x64. Keep the tools, preview-runtime, sound libraries and editor-data together.

## Music

Conversion uses the SPC driver's actual timer: 50 * 255 / 256 score ticks per
second. Absolute MIDI/MUS timestamps are quantized before channel allocation,
so overlapping notes cannot push later attacks progressively off tempo.
Automatic fitting starts with a 50 Hz note grid, then tries 25 and 10 Hz.

In Instruments, every native music patch is available in every dropdown.
Automatic matching still recommends an instrument appropriate to the part.
Mixed banks pack only the chosen, unmuted instruments and their BRR samples,
loop pointers, volume/pitch/effect curves into SPC memory. If that selection
cannot fit, the converter explains the limit before writing a ROM.
Approximate or uncertain instrument identifications are labeled explicitly.

Priority runs from -10 to 10; higher values preserve that part when channels
are full. Automatic priority favors lead/bass and kick/snare over quiet pads
and cymbal tails. Notes receive initial attack protection, and closed/pedal
hi-hats choke open hats. Low-priority notes can be omitted rather than cutting
a protected melody. Seven music voices still reserve one DSP voice for SFX.
Mute all, Unmute all, and channel muting include every percussion row.

Converted tracks explicitly stop their owned DSP voice at note-off. The
converter installs an ownership-checked E8 stop command into unused diagnostic
text space in the user's SPC driver. Original engine code, song commands and
SFX are retained. The patched driver is compressed back into its original ROM
allocation and verified before export; no extra ROM space is required. Native
preview uses the same driver addition as the exported ROM. Existing staged
scores must be recompiled with Apply settings or Auto convert / fit to gain
the new timing and stops. Keep the .snconv source setup for further editing.

Timing remains limited to native SPC ticks and eight hardware DSP channels.
Notes longer than 255 score ticks currently retrigger at chunk boundaries;
original sample envelopes and natural SPC echo can also affect the sound.
Actual hardware/emulator listening tests remain useful alongside native tests.

## ROM editing

Select your original 1995 Doom SNES USA ROM in Doom SNES ROM. Compatible
asset and map edits can retain the original layout. Leave PWAD empty to
change music or artwork. Use Play preview to try the result in the tools.
Source-built ROMs with relocated engines require a separate compatible SNES
test environment.

## Wall and sprite replacements

The Super FX addresses original-ROM wall/sprite storage, not the CPU's expanded
ROM banks. The converter now respects that distinction. It moves selected,
unchanged compressed CPU-uploaded audio chunks into expansion space, preserving
all upload destinations and contents, and uses the released original-ROM space
for wall/sprite pixels. Existing shared graphic columns are protected; literal
runs and repeats use native compression. This fixes corrupted 128x128 door
replacements caused by inaccessible texture storage. New artwork still must
match the displayed dimensions and fit the available Super FX window.

Screens, HUD graphics, text and audio continue to use CPU-addressable expansion
space. The allocation meter includes the storage needed for moved chunks and
tables. Original ROMs are never overwritten. Old exports with texture pointers
already placed in inaccessible banks should be rebuilt from their original base
and saved setup; the missing original allocations cannot be inferred safely.

A ROM-only rebuild also compares map content independently of JSON field order,
preventing false reports that an unchanged map was edited.

## Validation

The original SPC driver checks for this release covered the following areas.
- native onset timing through 60 seconds, every selectable patch's DSP pitch
  and released voice state, manual priority under dense competing notes;
- mixed sample banks: preview RAM equals the ROM's native module uploads;
- 128x128 wall round trips, incompressible test artwork, Super FX bank bounds,
  and byte-identical preservation of all 48 original audio uploads;
- original editor/converter/audio/graphics regression suites and transactional
  native patch rejection, including unauthorized SPC driver changes.

Earlier feature guides: DOOMSNES-TOOLS-0.8.md, DOOMSNES-TOOLS-0.7.md and
DOOMSNES-TOOLS-0.6.md.



---

## Original file: editor/TOOLS-CONTROLS-MUSIC-TEXT.md

# Controls, music and text preview

This Windows x64 preview includes both DoomSNESconv and DoomSNESed. Use your own supported Doom SNES ROM. Keep copies of your original ROM and projects before testing.

- **Engine → Controls → Controller buttons:** enable L+R weapon cycling. Hold both shoulder buttons and press Up or Down to cycle in either direction. The weapon-order panel exposes the same setting. A translucent copy follows a weapon tile while dragging it.
- **Music → Convert / Edit:** conversion actions are above the settings; checkboxes follow the numeric settings. Import, Apply settings, Auto convert / fit and assignment rebuilds report conversion stages in a themed loading bar. MIDI, MUS and RIFF-wrapped MIDI are supported.
- **Instruments / Channels → Play parts (MIDI):** live bars show the source notes and note levels beside each assigned SNES sample. These are MIDI note levels, not measured SPC audio amplitudes. Stop clears the bars; editing an assignment stops playback. The existing one-second native sample audition remains available.
- **Engine → Actions → Linedef actions → Text triggers:** enable text actions and choose small red text at the upper left, centered red text, or story-style text. Story text reveals one character every five native video frames, including spaces, before its hold duration starts. The editor and converter simulations animate it and provide Replay text reveal.
- In DoomSNESed, choose **Display text – W1/WR/S1/SR** on a linedef and enter its text. W1 walks once, WR walks repeatedly, S1 uses once and SR uses repeatedly. Use actions require the player to face the front side within the engine's normal use distance. They play the native switch-use sound; they do not automatically change the wall texture. The text style and hold duration are shared settings, while activation is per linedef.
- **Engine → HUD counters → Notifications:** optionally show **A secret is revealed!** at the upper left or center. It uses the small red font, triggers on first discovery of each secret sector and has its own duration, independent of linedef text style.
- Sprites now offers **Add new sprites**. Sounds offers **Add new sound effects** on the persistent top action row.

The bundled PreviewEngine stays private to the tools. The ZIP contains no game ROM, personal project, or local preferences. Native tests run on Snes9x and tool-launched PreviewEngine; these checks do not replace testing on physical hardware. Physical mouse drag behavior is useful feedback for this preview: automated checks cover the ghost window, transparency, pointer feedback and drop/cancel cleanup through a controlled drag operation.


---

## Original file: editor/TOOLS-CUSTOM-ARSENAL.md

# Custom arsenal and interface update

This development build updates DoomSNESconv and DoomSNESed together. Keep the existing DLLs, editor-data, licenses and preview-runtime beside the executables. Supply your own compatible Doom SNES ROM.

## Weapons and projectiles

In DoomSNESconv, open **Engine > Weapons > Additional weapons** to create a weapon. Choose a native animation template, import/export its 320 x 256 frames, assign its firing sound, choose hitscan or a projectile, and import a pickup sprite. These are additional inventory slots: the original weapons remain available. The native inventory extension supports two additional weapons. Imported artwork still has the native tile and OAM limits shown by the editor.

Use **Engine > Objects > Projectiles > Additional projectiles** for independently named projectiles. Choose their flight/impact artwork, sounds, damage and supported native behavior, then select them on a weapon. The catalog supports up to 32 definitions; ROM space and the shared sprite budget can impose a smaller practical limit. Deleting a referenced projectile restores the weapon's native fallback.

Open **Engine > Controls > Weapon cycle order**, or the order button in the additional-weapon editor, to reorder weapons by dragging their illustrated rows or changing the position number. Added weapons appear in the same list. Fist stays first. Inventory ownership still determines which weapons can actually be selected in gameplay.

The BFG preview now shows its projectile travelling into the target group before the native secondary blast. Its target grid and statistics remain available. It models the SNES behavior; the update does not add PC BFG tracer logic.

## Weapon bobbing

The player weapon-bobbing options include horizontal only, vertical only, or both axes for walking/running. Inverted vertical bob keeps the native resting baseline and compensates for its upward movement. Firing without firing-bob uses the regular baseline, improving weapon visibility. Native ROM playback and PreviewEngine use the same exported settings.

The baseline correction was checked against bob2.sfc and native pistol artwork. Custom art must itself extend far enough below the view to cover its lower edge; the importer cannot infer missing hand pixels from a transparent image.

## In-game Text

The **In-game Text** tab edits native pickup and key-required messages. Create a named message and assign it to an available pickup, including added-weapon pickups. The preview refreshes immediately as you type, using the ROM's red font and any staged replacement of that font.

The engine displays one line of up to 27 uppercase characters. Unsupported characters are reported and block project saving/building until corrected. Messages and assignments persist in the shared project and the built ROM. DoomSNESed can reopen the same project/ROM.

## Automap and Optimization

Under **Engine > Automap**, **Cycle overlay / full map / game** changes successive map-button presses to transparent map, regular full map, then gameplay. The transparent view allows movement and weapons; the full map keeps native zoom controls. **Always visible** remains a separate choice.

Transparent-map drawing now places map pixels over weapon pixels while preserving the status bar above the map. This requires a small executable helper and native weapon draw lists, included in the ROM allocation meter. Their size depends on the loaded weapon artwork. Turning the overlay off removes these allocations. Replacing weapon artwork rebuilds the draw lists, and ROM compaction relocates both owners together. Floor-color modes remain available; their colors are opaque, and detailed maps can still be slow on the original engine.

Optimization options are organized into **Geometry**, **Compatibility**, **Concessions**, and **ROM space**. Their existing defaults and conversion behavior are preserved. Capacity failures retain the selected maps and explain the shortage; maps are not silently removed to make a build fit.

## Validation and limits

Validation includes native GSU/65816 execution, normal exports and ROM/shared-project reopening, actual editor controls, finite Snes9x sessions, and the bundled PreviewEngine. A full 22-map retail campaign with the layered map cycle fits in a 2 MiB ROM. Combining more imports or engine features can still exceed native bank/ROM limits. Physical SNES hardware was not tested.

The converter banner now reads: **The Ultimate Reality Engine asset editor & converter! :)**


---

## Original file: editor/TOOLS-INLINE-WEAPONS-LINE-TEXT.md

# Inline weapon ordering and linedef text preview

Windows x64 development preview, December 13, 2026.

In DoomSNESconv, open Engine > Controls > Weapon cycle order. Drag the large weapon tiles into order, or select a tile and change its position. Ctrl + arrow keys move the selected tile; arrow keys select another tile. Fist stays first. Added weapons appear alongside the original weapons. Their editor also contains an inline ordering tab.

The checkbox above the tiles enables holding L + R and pressing Up for the next weapon or Down for the previous weapon. Release and press the direction again to cycle again. This follows your configured order and skips weapons you do not own. The usual X weapon change still works without the modifier. The labels refer to mapped controller actions when you customize controller buttons. This option starts disabled.

To enable walk-over text, open Engine > Actions > Linedef actions > Text triggers. Choose upper-left red Doom text, centered red Doom text, or story-style text over gameplay. Set the duration in video frames and whether each line activates only once per level visit. The preview uses the built-in room and the currently staged artwork.

In DoomSNESed, draw or select a linedef and choose `255 - Display text when crossed`. Right-click it to enter the displayed text. The scene preview updates as you type. Each line can have its own message. This private editor action does not reinterpret PC PWAD action 255.

Text wraps to the gameplay viewport. Unsupported characters or text exceeding the selected style's available rows are rejected rather than silently truncated. The preview uses the ROM's font, including staged font replacements. Messages may temporarily replace ordinary pickup messages because they share the native message display. Monsters do not activate text lines.

Save a shared .sntproj through the Project menu to move between both tools. Build the ROM to install the native actions and optional controls; reopening that ROM restores the editable text and settings. The imported source ROM remains unchanged.

This preview includes tests in Snes9x and the bundled PreviewEngine, including added weapons, automap modes, HUD/mouse helpers and high detail. Physical SNES hardware was not tested. Software weapon composition and text need additional ROM space and rendering work; use the allocation report for your project.

Keep the ZIP's folders and DLLs together. Start DoomSNESconv.exe or DoomSNESed.exe. PreviewEngine is launched through the tools. Supply your own Doom SNES ROM; none is included. This is a separate preview bundle, not a GitHub release.


---

## Original file: README.md

# DoomSNESTools



Independent Windows tools for editing Doom SNES ROMs and converting Doom 1 PWAD content:



- **DoomSNESed**: map editor, sector/line properties and texture browser.

- **DoomSNESconv**: PWAD conversion plus graphics, text, MIDI/MUS and WAV replacement.

- **DoomSNESAudio.dll**: the local SPC700/APU/DSP preview engine.



The user supplies a compatible Doom SNES ROM for the game's assets and sound driver. ROMs, soundbanks and game media are not included in this source project.



## Download DoomSNESTools V0.01



Download the [Windows x64 bundle](https://github.com/Cacodemontube/DoomSNESTools/releases/download/v0.01/DoomSNESTools-V0.01-Windows-x64.zip) from the [v0.01 release](https://github.com/Cacodemontube/DoomSNESTools/releases/tag/v0.01). Extract the entire ZIP and run `DoomSNESed.exe` or `DoomSNESconv.exe`. Keep the audio DLL, editor-data and licenses alongside the programs. Windows x64 and .NET Framework 4.x are required. Supply your own compatible Doom SNES ROM.



This release includes the latest maintenance changes (file version 0.1.0.3):



- Edit the 27 automap map names and save them in projects and exported ROMs.

- Edit player startup/respawn values and enemy health, pain chance, native movement presets and damage parameters.

- Preview enemy animations with staged replacement sprites.

- Reclaim disabled campaign maps' ROM allocations for graphics, music, samples and text, with recovered space shown in the report and storage meter.

- Restore shared SPC instrument tables between imported songs and original title/intermission music.

- Stop and clean up previews when switching music imports or instrument assignments.

- Show Sky (255) with a thumbnail at the top of the ceiling picker.



The Engine tab currently exposes the verified properties listed above. Custom speeds, attack types, sound assignments and additional engine categories remain in development. Engine edits require a matching retail-layout ROM; relocated engine variants are not mapped. Physical hardware behavior has not been verified.



The bundle includes both applications and their corresponding standalone source. Source is also available as a separate release ZIP. macOS, Linux and Windows x86 binaries are not included.



## Engine development in this worktree



Unreleased Engine work adds independent normal/Nightmare enemy speeds, native attack and sound assignments, a Plasma choice in enemy Primary/Secondary attacks, ledge permissions, music routing (including Company logo), and a Weapons folder. Enemy Plasma attacks share one 1,040-byte helper across species; primary and secondary projectile choices remain independent. Imported ROMs show Plasma rather than its internal native carrier. Returning to native attacks retains the reusable helper and its meter reservation. Enemy BFG blast handling remains unfinished. Each enemy now has an Animation timing child folder for idle, walk, attack, pain and death speeds. These percentages use the loaded ROM as their baseline, update the live preview, and patch existing delay bytes without extra allocation. Shared-frame conflicts and native delay overflow are rejected. Enemy animation previews cache decoded frames, retain a fixed pixel scale across poses and refresh staged sprite edits while playing. Engine sound auditions have a Stop sound button and cancel when their selection or playback session changes. Weapon firing speed scales the complete firing animation; fists, chainsaw, pistol, shotgun and chaingun also expose native damage multipliers and random rolls, including separate berserk-fist damage. Those weapons also offer native firing-effect selection and one-second previews, including staged WAV replacements. These settings persist in projects and export into the ROM, with in-place changes counted by the storage meter. Rocket, plasma and BFG weapons can select any of the six native projectile types and change their firing effects. Shared impact-damage multipliers and rolls are available under Objects / Projectiles; these affect all enemies and weapons using that type. Objects / Items now exposes native ammo grants and capacities, backpack contents, health pickups and armor grants/limits. Automap controls expose native line/arrow colors with a ROM palette picker, including all256 colors for secret/disguised walls through a272-byte shared classifier. Its colors stay synchronized when other line colors change, and helpers already present in a loaded ROM remain reserved on reset. Rotating and fixed map orientations are also available. The background color also supports all 256 palette indices through a native bitmap fill. Optional living-enemy arrows now have their own color. Optional sector fills and transparent overlays are available. Sector fills add geometry data and may exceed available ROM space on large campaigns. Controls / Run button now offers jumping or crouching, with optional Always run. Jumping uses 2,064 ROM bytes; crouching uses 5,136. Disabling keeps each helper reserved for reuse and counted by the meter. Switching between both modes retains 7,200 bytes and may require freeing asset space explicitly. Jumping with custom gravity, broader air-movement combinations, persistent always-on overlay and remaining screen controls are still in development. Reopening a packed ROM for further imports has a known allocation issue; keep the saved project and original base ROM for repeat edits. These additions are not included in the release download above.



The current development build adds **Engine / Objects / Items / Rewards and boosts**. Each of the 22 placed pickup types can combine health, armor, all four ammo types, backpack/map/berserk flags and native timed power-ups. Enable **Use combined rewards** to replace a type's native grants. The shared reward helper uses 1,552 bytes; optional double, triple or quad damage and movement boosts add 4,624 bytes. Boosts can expire after a chosen duration or last until the next map loads. Ammo follows the shared capacities and backpack doubling. Disabled types retain their native behavior, and Clip profiles also cover soldier-dropped ammo.



**Item attraction** offers pickup selection, distance, speed and collision size. Attracted items now collect while the player stands still, using native eligibility, rewards, messages and sounds. The shared program still uses 4,624 bytes and can work alongside combined rewards and boosts. Older attraction ROMs upgrade when recompiled, with their settings retained. Moving items use the existing object pool, so crowded maps can limit attraction. The storage meter counts the actual helper allocations.



Map Names now previews the native automap/message font, including staged font graphics, while typing. Input is uppercased automatically; unsupported glyphs are rejected before export. Clear unchecked names also clears unused native rows after PWAD slot assignment, so remapping does not retain stale source-row copies. The native rows cover E1–E3; PWAD source names... provides per-marker overrides for E1–E9, including later episodes. These overrides follow best-fit native slot assignment and persist in projects/setups. Retail automap names have up to 27 characters and no generated episode/map prefix.



The storage meter shows Engine reservations and in-place changes separately near the start of its readout. Gold includes helper headers and inactive reservations; in-place patches do not use additional allocation space. Build failures show a red bar even before capacity is known.



Test the current development build at `build-evidence/jump-settings/build/DoomSNESconv.exe`. Its folder includes the corresponding native game executable for testing exported changes. The regular `build` and `dist` folders have not been updated with this development build. Hardware testing and the remaining Engine work are still outstanding.



## Build on Windows x64



Requirements: .NET Framework 4.x, CMake, Ninja and a MinGW-w64 x64 C compiler. Tools are found on PATH; a standard `C:\msys64\mingw64\bin` installation is also detected.



```powershell

powershell -ExecutionPolicy Bypass -File .\build.ps1

```



This compiles the native audio DLL from `native/src` and both C# executables into `build`. No sibling repository, Git checkout, submodule or download is needed. `editor/build_editor.ps1` also builds the DLL. To build just the DLL:



```powershell

powershell -ExecutionPolicy Bypass -File .\scripts\build_audio.ps1

```



Native intermediates go into `build-native`. Keep the executables, audio DLL, editor-data and licenses together. The native DLL is Windows x64 even if the optional C# `anycpu` target is selected. MinGW-w64 is the tested native compiler.



## Source layout



- `editor/DoomSNESed`: shared C# source and vendored geometry code.

- `native/src/doom_audio_preview.c`: the audio bridge exported to C#.

- `native/src/snes`: vendored SPC700/APU/DSP code and required headers.

- `native/UPSTREAM.json`: source provenance and hashes of the native snapshot.

- `licenses`: component licenses and original attribution.

- `tests`: offline audio comparison helper; requires a user-supplied ROM.

- `scripts`: independent native build and ZIP packaging.



The native subset was copied from the existing local DoomSNESRecomp/SNESRecomp working tree. It is maintained here independently. Original files remain in the game project so that its build is unaffected. Neither project needs the other's source to compile.



## Test and package



```powershell

.\build\DoomSNESed.exe --self-test "C:\path\Doom.sfc" .\build-evidence\self-test

powershell -ExecutionPolicy Bypass -File .\scripts\package_tools_only.ps1

```



The ZIP contains the programs, native DLL, data, notices and corresponding standalone source. Packaging reads only this project. Generated files, ROMs and user projects are ignored by Git and excluded from packaging. Do not commit proprietary game assets. Some optional regression fixtures are private user ROMs/WADs and are not distributed.



## Optional game integration



Start the private preview through DoomSNESconv or DoomSNESed.


## Licenses and attribution



Existing component licenses are retained; this extraction does not relicense upstream code. Read `LICENSE`, `editor/DoomSNESed/NOTICE.txt` and `licenses/`. These include GPL notices for DoomFX/geometry-derived material and SNESRecomp's PolyForm Noncommercial license plus its retained third-party attribution. Keep these notices with source and binary releases. Technical independence does not change those terms.



The current development work also includes native title wait-for-button, Super FX clock/multiply timing, optional pause-menu commands, and independent walking/running velocity limits. Pause-menu changes use a 272-byte owned ROM block; the other settings use existing instruction operands. Per-surface movement, expanded enemy AI and an always-on automap are still unfinished. These changes are not in the published release.



Under Engine / Player / Movement, development builds now offer momentum retention, low-speed stopping and its threshold. Increasing retention makes grounded movement more slippery. These settings use existing ROM bytes; texture-specific water/ice behavior is still being developed.



Engine / Player / View bob adds optional vertical walking camera motion with adjustable amplitude and cycle speed. It scales with movement independently of weapon bob, skips dead/airborne players, and respects feet/ceiling limits. The camera and aim helpers share 272 bytes counted by the meter; the stored eye height and collision dimensions are retained.



Engine / Objects / Projectiles now offers independent speed settings for the six native projectile definitions. Speeds range from 25% to 400% in 12.5% steps and apply to player and enemy launches. The shared helper uses 528 bytes; native first-step acceleration is retained. Very high speeds or low frame rates can reach velocity limits, where movement is bounded to prevent reversal.



Camera-bob offsets are now canceled when calculating projectile aim and melee height eligibility. Earlier camera-bob ROMs are upgraded during export using unused space in their existing helper allocation; disabling bob restores the original aiming instructions. Full gameplay testing is still pending.



Engine / Player / Movement now also offers Separate stopping momentum and Coasting momentum retained (%). This lets active movement keep one friction value while released input uses another; turning alone counts as coasting. Native airborne behavior and low-speed stopping remain in effect. The optional helper uses 112 bytes counted by the storage meter; disabling it retains its reusable allocation. Full gameplay testing remains pending.



Engine / Automap now has separate Player arrow color and Enemy arrow color pickers, plus Show enemy arrows. The optional native helper draws living enemies, including undiscovered enemies, and excludes the player, items, projectiles and dead enemies. It uses 176 bytes counted by the meter. Disabling it restores the retail player-only bitmap while retaining the reusable helper allocation. Full gameplay testing remains pending.



Engine / Automap now also offers Transparent gameplay overlay. The map button toggles lines/arrows over the native world; firing and weapon cycling keep their gameplay roles, so their map-zoom shortcuts are disabled. The background stays transparent and map lines stay opaque. The dispatcher uses 112 bytes counted by the meter; the chosen opaque background color is retained for disabling the option. Native-code, project and renderer-state checks pass, but a full gameplay test remains pending.





Engine panel responsiveness fix: starting inventory, movement and automap property reads now use bounded byte comparisons/copies instead of repeatedly walking from the beginning of the ROM. Actual panel changes measured about 60–130 ms on original and modified test ROMs. The Windows x64 tools in build/ include the fix; the previous build is retained in build-rollback-20261101-163043-before-engine-ui-fix/. Save/export regression checks passed and existing overlay ROM outputs remain byte-identical.



Unreleased development verification: combined map-name, player inventory, enemy Plasma/animation, item grants/boosts/attraction and colored automap exports now share a verified native campaign test. Modified map projects preserve a 2 MiB input's size when compilation uses no expansion allocation; existing 4 MiB inputs retain their size. Native patches for these 2 MiB modified targets use the matching target-size format. These changes are in the development bundle under `build-evidence/jump-settings/build`; regular `build` and `dist` have not been updated with this milestone.



Automap mapped-area development preview (2026-12-07): run
`build/DoomSNESconv.exe`. Engine > Automap > Sectors offers floor colors and
Precise/Fast modes. Fills follow mapped BSP areas plus the player's current
area; a computer map reveals remaining areas. Fast may leave one-pixel seams.
All22 stock maps fit2MiB with7988B of renderer/timing code. Enabled v3/v4
builds upgrade on rebuild. Build a new SFC to update an existing ROM.
In the E1M1 emulator test, Fast redraws every7/8VBlanks (normal/computer map),
versus14/16 in v4; Precise uses13/16. Other scenes can remain slower.
Main build and build/automap-preview include a compatible native preview player.
See build/PREVIEW-README.txt for validation and rollback. The published files are unchanged. The bounded high-detail stair correction is also included in this local build.



High-detail stair correction (local development build,2026-12-07): enabled old renderer formats upgrade on rebuild to bounded floors (format3). The full High1 ROM stays2MiB, retaining all22maps and its media. Four emulator stair approaches and native PC movement/firing/map-return checks passed. Low-mode control frames/player state/timing remain exact; extra floor passes can reduce high-detail frame rate. Both Windows x64 tools in build/ and build/automap-preview include this correction. See build/PREVIEW-README.txt for validation and rollback.







---

## Original file: editor/README.md

Current build: **DoomSNESed 0.6 + DoomSNESconv 0.6**. See [TOOLS-0.6.md](TOOLS-0.6.md) for new controls, converter features, output paths and current limitations.



# DoomSNESed 0.2 — Reality Engine test

DoomSNESed is an experimental Windows editor for the original SNES Doom Reality Engine. It uses adapted two-dimensional geometry routines from the local UltimateDoomBuilder-latest source and a dedicated native ROM compiler. It is not a complete port of Ultimate Doom Builder. The application UI has no upstream branding; copyright and GPL attribution remain with the source.

## Start editing

1. Extract the entire package and start DoomSNESed.exe.
2. Open your own 1995 Doom SNES USA ROM. A 512-byte copier header is accepted.
3. Select an existing level, or choose **New map**. Start empty, start with a room, or use the working door/lift examples.
4. Press **D** to draw. Click each outline corner, then click the first corner or press Enter to close it. Adjacent outlines sharing an edge automatically become connected sectors. Draw a two-point line between boundary points and press Enter to split a sector. Esc cancels; Backspace removes the last point. Nested outlines and multi-segment cutting paths are not supported in this test; use adjacent sectors and individual cuts.
5. Use **1 Things**, **2 Vertices**, **3 Linedefs**, **4 Sectors**, or **5 Surfaces**. Select on the canvas or in the right-hand list, then change properties. Drag things/vertices; wheel zooms; middle/right drag pans. Grid sizes range from 4 to 128 units.
6. Press **F5** to check the native build and its byte budget. Press **F9** to try your level in PreviewEngine.

**F6** saves an active preview patch for supported edits. Save your project separately for future work. **Export patched ROM copy** creates an .sfc for external SNES testing. Your original ROM stays unchanged.

## Native editing features

- All 22 original map slots load directly from ROM, with no PC IWAD required.
- Custom polygon sectors, including concave outlines; automatic shared portals; straight linedef sector splits; grid snapping; movable vertices; undo/redo.
- The compiler rebuilds native BSP nodes, convex areas, split segments, collision blockmap, sector/line/face/object data, reject data, and supported platform tables.
- Sector floor/ceiling heights, solid palette colours, ceiling sky, lighting, native damage/secret/light effects, and tags.
- Door, lift, moving-floor, stair and crusher presets. Presets create a starting action/tag arrangement; inspect the linked line action and sector properties to customize it. Door presets need adjoining sectors. A floor raised by the moving-floor preset needs a higher neighbour.
- Native manual/keyed/tagged doors; lifts; floor raises/lowers and changes; eight-unit stairs; supported crushers; teleport, light, normal exit and secret exit line actions. The action dropdown distinguishes Use/Open controls from walk-over triggers and once/repeat behavior. Tagged actions need a matching nonzero sector tag. Teleports also need a native destination thing in the target sector.
- SNES monsters, pickups, scenery and per-skill flags. Double-click in Things mode to place an object, then choose its type. The player start cannot be deleted. Only player/teleport starts have a stored facing angle in this format.
- ROM texture thumbnails and wall previews, front/back surfaces, offsets and a palette browser. SNES Doom floors and ceilings use solid colours rather than PC flat textures.

Surface, object, lighting and sector-effect edits preserve original geometry until you edit geometry, heights, line actions or tags. Such edits convert that map to the native rebuilding path. Original maps may exceed the compiler's output budget after conversion; F5 reports the reason. Restore selected map from ROM or Undo recovers the earlier version.

## 3D mode

Press **F3** to toggle the textured 3D preview. WASD moves, right-drag/arrows look, Q/E flies and Shift moves faster. Left-click selects the aimed surface. Ctrl + wheel changes its sector's floor height; Shift + wheel changes the ceiling. View > Preview doors open lets you inspect connected rooms behind doors; View > Reset 3D camera returns to the player start.

This editing view uses ROM wall textures and approximates lighting. Press **F9** for a gameplay preview.

## Reality Engine limits

New maps replace existing slots; they do not add episode slots. Output must fit that slot's original geometry and data allocations. Limits include 205 sectors, 1,118 linedefs, 1,056 compiled vertices, 2,438 segments, 512 areas, 63 collision lines per block and the native object pools. New/rebuilt maps reserve movable object capacity for runtime activity. Complex outlines can add BSP vertices and segments.

Custom graphics, PC WAD import/export, scripting, slopes, stacked/3D floors, unsupported PC actions and full Ultimate Doom Builder feature parity are not included. This test intentionally leaves the Reality Engine unchanged. Existing original maps and platform data remain preserved until conversion. Keep all package folders together.

## Icon, source and validation

DoomSNESed includes its own icon. Refer to the current source README for Windows x64 build instructions, dependencies and component licenses.

Self-tests cover all original maps' byte-for-byte round trip, native room compilation/reimport across all 22 slots, project validation, ROM texture decoding, concave sectors, portal welding, sector splits, native platform output, 3D surface picking and embedded icon presence. tests/validate_doomsnesed_geometry.ps1 runs generated maps in the actual game to check door/lift behavior, collision, exit transitions and concave BSP traversal. tests/validate_doomsnesed.ps1 retains the original room regression. Runtime evidence is generated locally and is not shipped with ROM content.

Format and action references are Randal Linden's DoomFX rle.i, rllevels.a, exmy.i, rlobjects.i, rlobjects.a, rlmove.a, rlmove7.a, rlsectors.a, rluse2.a and ripdoom3.asm; RL.SEC defines the verified USA ROM allocation boundaries. See DoomSNESed/NOTICE.txt for attribution.

