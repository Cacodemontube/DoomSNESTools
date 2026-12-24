# DoomSNESTools user manual

DoomSNESconv and DoomSNESed V1.0 for Windows x64

## Read this before building a ROM

**ROM space warning:** The base Doom SNES ROM has limited remaining space. Some features may not fit even when enabled alone. A combined set of modifications may also exceed available space. Custom single-level or multi-level mods can leave more room for these features, depending on their maps and assets. Use Analyze to check the exact configuration. Custom levels do not guarantee that every combination will fit.

Free space can be split between banks. A native helper can require one contiguous block in a particular bank; the total number of free bytes is therefore not a guarantee of success. Enlarging the SFC file does not remove the engine's RAM, map or object limits. No levels are removed automatically to make a build fit.

Keep your original ROM, source PWAD and saved project. Work on copies. Test exported ROMs before sharing them. Emulator checks do not replace testing on physical hardware.

## Contents

- [Read this before building a ROM](#read-this-before-building-a-rom)
- [Getting started](#getting-started)
- [Projects and safe iteration](#projects-and-safe-iteration)
- [Importing PC levels](#importing-pc-levels)
- [Optimization and allocation](#optimization-and-allocation)
- [Map editing in DoomSNESed](#map-editing-in-doomsnesed)
- [Graphics and sprites](#graphics-and-sprites)
- [Music conversion and editing](#music-conversion-and-editing)
- [Sound effects](#sound-effects)
- [Finding settings in Engine](#finding-settings-in-engine)
- [Running stamina](#running-stamina)
- [Enemy flinching, knockback and movement stun](#enemy-flinching-knockback-and-movement-stun)
- [In-game text and notifications](#in-game-text-and-notifications)
- [Exporting SNES levels to a PC PWAD](#exporting-snes-levels-to-a-pc-pwad)
- [Detailed project workflow](#detailed-project-workflow)
- [Campaign and optimization reference](#campaign-and-optimization-reference)
- [Map editing reference](#map-editing-reference)
- [Graphics reference](#graphics-reference)
- [Music reference](#music-reference)
- [Sound-effect reference](#sound-effect-reference)
- [Engine behavior reference](#engine-behavior-reference)
- [Appearance and preview runtime](#appearance-and-preview-runtime)
- [Documentation on GitHub](#documentation-on-github)
- [Troubleshooting](#troubleshooting)
- [Licenses and development notes](#licenses-and-development-notes)

## Getting started

Extract the entire Windows x64 bundle. Keep editor-data, tools, licenses, preview-runtime and the audio library beside the applications. Run DoomSNESconv.exe to convert or modify assets and engine settings. Run DoomSNESed.exe to edit maps.

Supply your own 1995 Doom SNES USA ROM. You can reopen compatible edited copies that retain the supported engine layout. Game ROMs, PC IWADs, soundbanks and game artwork are not supplied. Native previews read assets from your ROM. Launch PreviewEngine through either tool.

Choose the ROM under Doom SNES ROM. A PWAD is optional when modifying an existing campaign's graphics, music, sounds or supported engine settings. Use a Doom 1 PWAD when importing PC levels. The original source ROM is an input; select a separate output when building.

## Projects and safe iteration

Use the shared project save/open commands to preserve your work across sessions and tools. Keep the project's referenced ROM and imported files available. A project preserves settings; building produces the playable ROM. A compiled ROM alone cannot recover every original PC texture, script or source-editing choice.

The saved project is the preferred starting point for another edit. Reopening a supported modified ROM also reads recognized embedded settings. An older or incompatible source-engine layout may only support read-only level extraction; this does not enable native engine editing for that layout.

## Importing PC levels

Choose a PWAD and select the maps to include. Check the native positions, textures, objects and reported substitutions. Uncheck maps you do not need to free eligible storage for other assets. A one-map campaign ends with the Episode 3 story.

Choose **Maps > Map advice...** to compare methods, or **Analyze selection** to verify your current settings before building. Review substitutions carefully. A visually similar replacement can behave differently in the game.

PC monster-only blocking is removed during substitution. An explicit impassable flag still blocks movement. One-sided walls remain solid. The converter omits masked middle textures on two-sided portals, such as fences, by default. Their blocking flags can remain. Other unsupported content still requires the corresponding substitution option.

Map geometry, sector counts and movable/fixed objects have independent engine limits. Converting scenery into actors uses movable slots. Reducing artwork does not solve an object-capacity error. Simplify the map or convert fewer objects when those limits are exceeded.

### Fitting oversized PWADs

Start with a clean 1995 Doom SNES USA ROM. On the **Maps** tab, click a map name to inspect its layout. Use its checkbox or the space bar to include it. **Episode...** can select a whole episode or add or remove one from the checked maps. **All**, **None** and **First only** are also available. With no PWAD, you can still edit the base game's assets and settings.

1. For a recommendation before changing anything, choose **Map advice...**. The report compares both methods at 2 MiB and 4 MiB with your staged assets and Engine settings. See the analysis steps below.

2. Select **Simple optimization** or **Enhanced optimization** to fit the checked maps together. Both may simplify geometry, remove objects or use substitutions. Canceling a fit keeps your previous settings. **Compare sizes** checks both cartridge sizes with the currently selected ROM fixes. You can also get this comparison when extra space would keep more maps or detail.

3. Select **Use 2 MiB** or **Use 4 MiB** to apply a plan. **Back to map** leaves your current settings in place. If only one plan is needed, the optimization button can apply it directly. Review **Optimization > ROM fixes** before building. **Undo optimization** restores the settings and selection you had before the last plan or preset.

4. Switch between **Show original** and **Show SNES layout**. Green marks the player start and orange marks exits. Review the limits beside the drawing and open **View report** for changes and warnings.

5. Choose **Build ROM** and save to a new name. The optimizer itself writes no game files. Keep the PWAD as your source.

### Getting advice for one map or a campaign

Open **Maps > Map advice...** next to **Arrange maps...**. It is available for a PWAD with a base ROM. You can inspect a map without including it in your build.

- **Analyze map** checks the map in the drop-down, starting with the highlighted map. A single level gets a detailed scan of floors, walls and doors. A single-map PWAD starts automatically.
- **Analyze checked** tests just the checked levels together. **Whole PWAD** tests every map, including unchecked ones. Neither changes your list. A campaign uses a faster scan of each map. Large campaigns can take several minutes.
- **Campaign summary** shows the suggested method and size, the number of maps retained and the maps left out in each trial. One rendering method applies to the whole ROM. Individual recommendations show which levels benefit from extra protection.
- Select a map to see its recommendation, layout changes, substitutions and estimated problem views. **Review** means a fit or the drawing checks need attention. Use **View risks...** for a closer look. Try a map alone to distinguish a per-map limit from a campaign storage problem.
- **Copy report** copies the entire report. **Save report...** writes a text file. Close the window and choose the desired levels, size and method in **Maps**. Analysis applies no settings.

The all-openings scan can combine doors or lifts that never open at the same time. The long-distance check uses map dimensions. An estimate can flag a blocked sight line or miss a moving view. Playtest the locations in the report. More ROM space cannot raise the drawing limits.

### Map positions, names and exits

A map named E1M6 in a PWAD starts at E1M6 in the game, even though the original cartridge skipped that level. The optimizer can store a large map in a different part of the ROM without changing its number. The same applies to E2M2, E2M5, E2M7 and E3M5. For markers beyond Episode 3, confirm the proposed free positions before building.

Open **Maps > Arrange maps...** to see the SNES position, PWAD source, automap and XBAND name, normal exit and any secret exit together. **Move up** and **Move down** swap neighbors. Alt+Up and Alt+Down do the same. For an exact position, choose **Destination**, then **Move** to use an empty position or **Swap** to exchange two maps. **Apply order** saves the arrangement in the current session. **Restore PWAD order** returns to the source positions. Save a shared **.sntproj** to keep your choices across sessions.

Normal exits advance to the next enabled position. If you leave E1M6 unchecked, E1M5 leads to E1M7. A level with a normal exit and a supported secret switch can send you to M9 of the same episode. M9 returns to the next normal map. For example, E1M3 can lead to E1M4 directly or via E1M9. The original dispatch supports one such secret route per episode. If there are several, review the first eligible route in the window. Additional switches become normal exits. Use **Play M9 in sequence** for a straight run, or leave M9 unchecked to make its switches normal exits.

DoomSNESconv reads sector tag 666 on E1M8 and counts the Barons present on each skill setting. Killing the last Baron lowers the tagged floors to their lowest adjacent floor heights. The E1M8 trigger and E2M8 Cyberdemon exit follow their maps when moved. If you change the bosses, their death behavior or the floor tags, test the encounter again. The engine has a shared limit of 48 tasks, including active floors, lifts, doors and other effects.

**Map Names** reads classic HUSTR_E#M# titles from a PWAD's DEHACKED strings section when available. Change a title here to override it for that source map. The title follows the map when it moves. The native font supports uppercase text and up to 27 characters per name. The original table holds 292 bytes including 27 terminators. The converter can clear unused stock titles first and allocate a larger table for a named PWAD if needed. The report shows its cost. Confirm the final names under **MAPS / AUTOMAP AND XBAND**.

To update an older shared conversion, open the **.sntproj** containing its PWAD. The tools use its stored source markers to recover positions and retain saved geometry. Check the names and exits, then choose **Save project as...** and build a new ROM. Old ROMs without source markers cannot identify the original PWAD order reliably. Reimport the PWAD for a fresh conversion.

Some PC maps leave a section of wall untextured because a step, window or adjacent surface hides it. Simplification can expose it. The converter fills these gaps using nearby wall or sector materials and preserves sky openings. Review any wall repairs and texture substitutions in the report. The chosen material is an approximation. Inspect doors, windows, stairs and moving floors in DoomSNESed and in the game.

### Checking old sector links and teleporters

With substitutions enabled, the converter ignores sector records that no linedef uses. Old tags and effects on those records no longer take up space in the native tag table. If a switch points only to an unused sector, repair its target in the PWAD. The report lists the affected tags and source sectors.

A switch with a nonzero tag that never had any matching sector does nothing in PC Doom. The converter can clear the inactive action while keeping the wall and its blocking flags. It can also clear an untagged lift call facing a raised platform when another tagged control lowers that platform. Review **SUBSTITUTION** entries and test that control from the playable side.

Teleporters with tag zero can share a new tag with their original destination sectors. The converter preserves sector search order and checks for a destination on each skill. If a skill is missing, check the tag on the destination sector and the difficulty flags on the teleport destination (PC thing 14). A multiplayer-only destination cannot serve a single player.

**Shared matching sectors** means disconnected static areas use the same record for identical properties. The **FIT** lines separately describe any enemy or item reductions for each difficulty. Check combat, supplies and return routes even when the map layout looks unchanged.

### Choosing optional ROM fixes

A fresh PWAD import starts with four optional fixes off. **Simple optimization** keeps them off and preserves the base Doom FX renderer. Crowded views can glitch or crash. **Enhanced optimization** enables drawing protection, smaller redraw sections and a longer scale table where needed. These change the output ROM and can cost space and frame rate. Neither preset requests compact enemy sight. Small windows show **Simple fit** and **Enhanced fit**. The original source files are untouched.

Select **ROM fixes...** on the **Maps** page or open **Optimization > ROM fixes** to choose individual changes. A manual change checks **Use my fixes when fitting from this tab**. **Fit with my fixes** keeps those switches while fitting the maps. Clear the checkbox to use **Use recommendations**, which selects fixes for the retained maps and can include compact enemy sight. The two buttons on **Maps** always apply their own presets. **Analyze selection** checks your current manual settings. Review **ROM FIXES** in the report before building.

Map-specific boss triggers are separate from drawing fixes. For example, a PWAD may need the last Baron to lower several tagged floors. Simple asks before applying a fit that requires a change to that logic. Decline to leave the settings alone. Existing mods and separate Engine settings still apply.

- **Protect drawing memory** lets floor and wall records share space and guards the lists used for visible walls, objects and clipping. Closed walls block the view. Where two sky ceilings meet at a low ledge, the sky stays visible above it. This addresses known freezes at opening doors and in large outdoor areas. Leave it off to test the original routines. An overloaded view can corrupt the picture or freeze the game.
- **Redraw crowded views in smaller sections** also selects drawing protection. A crowded view can be drawn in narrower sections down to three columns. This helps keep walls visible as pillars lower. Extra drawing passes can slow the game. Clear this box while keeping protection on to trade some visibility for speed.
- **Extend the scale table for distant walls** can correct distorted distant walls or sprites. A shared table needs a contiguous block of ROM space. Check the build report to confirm it fitted.
- **Use compact enemy sight tables when space is tight** lets a packed 2 MiB campaign use one group number per sector. An equivalent comparison in the game reads the groups. This applies only to generated visibility data when normal tables would take too much room.

These switches control the optional native changes on supported PWAD conversions. Normal map data, exit routing, explicitly selected engine options and the 4 MiB cartridge format still apply. The scans and geometry settings work independently. Save a shared project to retain your choices. To remove an existing game-code change, rebuild from the clean USA base and the project or original PWAD. Opening an already modified SFC can retain the code already in it.

**Repeated sky above a low ledge**

If you see three copies of a wall or the sky above an outdoor ledge in an older Enhanced build, open its SFC as **Doom SNES ROM** in DoomSNESconv. Leave **PWAD** empty, keep the same ROM size and choose **Build ROM** with a new filename. If the tools recognize the old drawing protection, the new ROM corrects the sky in standard and high detail. You can also rebuild from a clean base and your PWAD using **Enhanced optimization**.

The correction keeps the original floor and ceiling heights and needs no extra ROM space. In **View risks...**, estimates include the scenery visible over the ledge. Test the view from both sides while moving and turning.

### Checking risky views

A map can fit the cartridge and still run out of drawing memory when you turn. In **DoomSNESconv**, choose **Maps**, check the levels and choose an optimization method. Select a map name and choose **View risks...**. The first map preview uses a quick scan. The separate window samples more positions and angles, so its peak can change. You can also inspect a saved campaign.

1. Choose **Floors and ceilings** to find areas with many steps and overlapping surfaces. The original drawing strip had room for 40 records. Amber marks estimates over 40, blue marks 32 through 40 and green marks fewer than 32. Drawing protection can borrow spare wall space.
2. Choose **Wall load** to check long views through many boundaries. This estimate covers 72 high-detail columns. Above 340 actual crossings, protected high detail can divide the view into smaller passes at full resolution.
3. Choose **Open doors** to see how much of the map can become visible once doors move. Look for large changes between **Start** and **Doors**. A door directly ahead of the start can expose a difficult view even on a small map.
4. Choose **All openings** for a stress test. This also looks past closed sectors that might never open during play. Red marks estimates over 168 visible wall segments. Amber marks 134 through 168. These numbers measure a different part of the renderer from the 40 floor records.
5. Pick a numbered position or click open ground. The arrow shows the facing direction. Drag with the right mouse button or use the slider to turn. **Worst angle** finds a busy direction at your location. **Zoom in** separates nearby markers.
6. Open **Openings...** to simulate specific doors and closed sector groups at the same camera angle. Try **None**, **Doors only** and **All**, then tick individual rows to test switches one at a time. Gold marks visible boundaries. Cyan marks the selected group. Compare the estimate for one full view with the busiest three-column section. **Use this view** transfers just the position and direction. The preview leaves map data and heights unchanged.
7. In **DoomSNESed**, open the level and choose **View > View risks...**. Select a position and use **Go to view in 3D** to inspect it. This moves the camera and leaves the player start unchanged.

When a converted **.sntproj** or **.sned** uses a clean USA base, DoomSNESed shows the project's drawing mode in **View > View risks...**. Choose **Original drawing**, **Protect drawing memory** or **Protect and redraw crowded views**, then select **Apply to project**. The recommendation describes the selected map. Your choice applies to the whole campaign. Save your project and build a new ROM. The drawing selector is unavailable when inspecting an already compiled SFC.

With drawing protection enabled, the renderer can omit distant surfaces or objects at 168 visible segments or 63 occupied sectors. Standard detail also limits a 36-column pass to 680 wall crossings. At extreme angles a dark gap can remain, even with redraws enabled. Very deep stacks may keep the cutoff to avoid long stalls. Check the report for any unavailable protections and test new ROMs from a fresh boot.

To reduce the workload, choose an adjustment and use **Preview change**. Start with empty raised strips. Other options include strips with pickups, short steps and unreachable shelves. Compare the counts and inspect the map before applying a change. It can affect floor heights, appearance, movement and sight lines.

**Apply to** runs optimization again with the map selection. **Restore layout** removes the adjustment. **Undo optimization** restores the last setup. Saved map edits and objects-only fitting keep their geometry.

The estimates sample selected viewpoints. They cannot cover every combination of doors, lifts, sprites and camera heights. From a fresh boot, turn both ways, fire and approach each marked area with doors open. If a heavily exposed area still causes trouble, break up long sight lines with solid corners in the editor. Both cartridge sizes have the same limits on drawing memory.

### Choosing a cartridge size

**2 MiB** is the default for a stock base. A best-fit batch can share the original 22 map allocations among up to 27 playable positions. The converter places each map's geometry separately from its objects and collision data. Each block must still fit within one bank.

When all checked levels do not fit, the planner compares groups of maps across episodes. It tries replacing a larger map with smaller ones, favors a balanced selection with episode starts and finales, then tries to restore detail without dropping a map. The search is bounded. Review the recommended roster before accepting it. **Build ROM** keeps the checked levels or reports why they cannot fit. A compatibility pointer for a campaign starting outside E1M1 does not consume another whole level.

**Optimization > ROM space > Fit more maps in 2 MiB** is selected by default. When an extra level could fit, the optimizer can merge plain surfaces, simplify steps and reshape static edges. Review the **FIT** entries. Check stairs, doors, switches and movement carefully. Clear this option and optimize again to favor map detail. Changing cartridge size can restore automatically omitted levels for comparison. An explicit change to the checked list takes precedence.

**4 MiB** always writes a 4,194,304-byte SFC, even if the same project fits at the standard size. Choose an emulator with expanded Super FX support. Mesen is recommended. The tools write the FX3 cartridge header and register mapping directly into the saved file. Open that SFC directly in the emulator. No local installation path is required for conversion. This option is intended for compatible emulators and may run faster than original hardware.

With a supported original USA base, **4 MiB** can use all 27 positions when the data fits. The Super FX processor can address one additional MiB. Other space is available to CPU assets. If an allocation leaves out a map, the planner can retry with smaller collision tables. Both cartridge sizes have the same limits on object counts, level working memory and SPC memory. Select high detail before optimizing if you plan to use it. It has a smaller map buffer and needs additional ROM space for drawing code.

For a high-detail level that still exceeds that buffer, **Fit oversized maps** can make one more attempt if layout changes are allowed. It aligns steps to a different grid, simplifies short edges in stages and tests partitions between existing corners. Those partitions add no new walls. The step and edge changes can affect paths, so check the FIT entries, stairs, doors and switches before sharing the ROM.

If a batch fits one map at a time, try **Map advice... > Analyze checked** with the whole selection checked. It checks which blocks the maps can share, then tries compiling the selected campaign with your assets. Review the two size plans before applying one. The report identifies any maps that could not be included. Reduce the selection or simplify a level if both plans exceed a limit. If you switch from an accepted 2 MiB plan to 4 MiB without editing the selection, the converter rechecks maps left out for space. Run the selected optimization again to compare the larger layouts. Manually unchecked maps stay unchecked.

### Manual fitting

Select **Manual settings** to open **Optimization**. **Keep layout** disables automatic reductions and reported substitutions. **Fit large maps** permits both. Use **Geometry**, **Compatibility**, **ROM fixes**, **Concessions** and **ROM space** to fine-tune settings. The size setting is shared with **Maps**. **Analyze selection** checks your choices without exporting.

**Fit oversized maps** is off by default. When enabled in **Concessions**, choose whether it may reduce both the layout and object population, just objects, or just the layout. Separately enabled cleanup, substitutions and population caps still apply. The converter preserves geometry returned from DoomSNESed. Resolve any remaining limits in the editor or return to the PWAD to import it again.

- **Populations.** The game has room for 84 placed moving objects per skill when 16 slots are reserved for projectiles, and 180 fixed objects. Fitting reduces only the pools that exceed their limit. It spreads the remaining objects across the level and protects starts, keys, teleport destinations, weapons, power-ups and bosses. Check the FIT entries for each skill. Removed enemies and supplies can change the difficulty.
- **Geometry.** The planner first tries the imported layout. For an oversized level it can share records for disconnected static sectors. More aggressive passes can merge surfaces, change lighting, round steps, close decorative windows, straighten walls or shorten running gaps. These changes can affect sight lines, drops and the timing of jumps. The report lists the actual pass used.
- **Space.** The planner measures the map after building its visibility tree and collision grid. It checks up to 205 sectors, 1,118 linedefs and 1,056 vertices including new split points. The combined rendering buffer for segments and subsectors can run out before those limits. High detail leaves less room for the map. Try standard detail first.
- **Storage.** A verified unused map block can hold extra geometry, sector or collision data, or one shared scale table for distant walls. This consumes space otherwise available for assets. Watch for warnings if the table cannot fit. A larger ROM cannot increase the game's working memory.

Open the new **.sfc** or **.sned** in DoomSNESed. Verify keys and teleports, check that doors and lifts are usable, and walk the entire route to the exit. A successful build establishes that the map fits. It cannot establish that every puzzle, encounter or shortcut plays the same as on PC.

For a command-line conversion from the tools folder, substitute your own paths in this example.

`DoomSNESconv.exe --convert "Doom (USA).sfc" "MyMap.wad" "MyMap.sfc" --merge --allow-substitutions --fit`

Use **--fit** for both kinds of reduction, **--fit-objects** for population changes only or **--fit-layout** for layout changes only. Omit these flags to decline automatic reductions. **--allow-substitutions** permits replacement of unsupported PC content. Add **--4mb** to build the expanded cartridge. Use **--recommend** with the ROM and PWAD paths to get a report for the standard size, and repeat with **--4mb** to check expanded map storage. Use **--analyze** with the chosen maps and options to check the final allocation.

The command-line **--convert** and **--analyze** operations leave optional ROM fixes off unless requested. **--fit** alone gives no permission to change these routines. Choose **--view-guards**, **--redraw-views** (includes guards), **--long-walls** or **--compact-sight**. **--rom-fixes** permits all four where applicable. Use **--favor-detail** for gentler 2 MiB fitting. When using **--recommend**, pass **--keep-fixes** with no fixes to see a plan that keeps them off. The recommendation command only writes a report.

`DoomSNESconv.exe --convert "Doom (USA).sfc" "MyMap.wad" "MyMap-protected.sfc" --merge --allow-substitutions --fit --redraw-views --long-walls`

## Optimization and allocation

Start with the least destructive settings. Review texture substitutions, sector merging, lighting simplification, object trimming and campaign selection separately. Retain the source PWAD so that you can compare results and rebuild.

The allocation meter distinguishes maps, graphics, music, sound samples and engine reservations. In-place patches change existing bytes; they do not consume another allocation. Retained inactive helpers still occupy space for reuse. Reclaimed artwork reduces net usage only when the old data is actually reusable.

A red failure state is not a successful build. Read the report for the requested allocation, eligible bank, largest free span and any shortfall. Explicitly reduce content or disable features and run Analyze again. Do not infer free RAM or contiguous ROM space from the SFC file size.

## Map editing in DoomSNESed

Open a supported ROM or project and choose a map. Sector mode shows the internal sector number. The flat picker includes Sky (255). Press **F8** or click **Inspect** to check monster sight, blast cover, collision or spawns without editing the map. Press Esc to return.

Right-click properties provide line flags, actions, tags and textures, or sector heights, actions, tags, lighting and surfaces. Use Ctrl selection where multiple-line editing is offered. Verify the selected objects before applying a shared change. Arrow keys move the map view.

Save your project before patching a ROM. Adding actors needs available movable-object capacity and sufficient ROM allocation for the map's object data. These are separate limits. The editor reports a failure rather than overwriting neighboring assets.

## Graphics and sprites

Graphics groups the title, company and intermission screens, fonts, weapon artwork, status bar and faces, and other supported native graphics. Use the displayed dimensions and preview for the selected asset. Import replacement images with suitable sizes and review the converted palette, transparency and tile layout.

Sprites provides existing enemy, object and item frames and the Add new sprites action. Adding images does not by itself create a new enemy definition. Configure an actor in Engine and assign its frames there. Replacement dimensions and frame placement affect how an animation looks; inspect the sequence before exporting.

Compressed/size-oriented imports trade palette detail or representation for space where supported. The decoded native format determines the ROM cost; a PNG's disk size is not its final SNES allocation. Use Analyze and the meter to compare alternatives.

## Music conversion and editing

**Choose where the music plays.** Open **Music** after selecting your maps. The list includes the company logo when supported, the title and intermission, and each playable map in destination order. The original game leaves E1M6, E2M2, E2M5, E2M7 and E3M5 empty. Filling any of these positions adds it to Music and to the music order settings in Engine. The ROM supplies a default song for each position.

**Replace a track.** Select the map and choose **Play converted (SPC)** to hear its current score. Use **Import MIDI / MUS** to load a MIDI (.mid or .midi), Doom MUS (.mus) or RIFF MIDI (.rmi) file. Save a shared project to keep the editable score. You can also reopen a compiled ROM with the PWAD field empty and replace the music on its playable maps.

**Move a map.** If the list shows E1M6 (from E1M1), the level will play in E1M6. An imported replacement moves with the source map when you use Arrange maps. Without a replacement, you hear the destination's ROM song. Unchecking a map sets its replacement aside until you select it again. When a song is shared, replacing it on one map leaves the other assignments alone. All 27 maps and three scenes can have assignments, subject to the available ROM space and music modules.

Use **Convert / Edit** to adjust conversion settings. **Auto convert / fit** searches for a way to keep the song within SPC memory. It leaves the original score unchanged. See **Fitting a longer score** for the controls that affect duration and instruments.

Conversion reads tempo changes, sustain, velocities and channel volume. Native conversion translates the score to the engine's available voices and timing. Unsupported MIDI synthesis features cannot be reproduced exactly. Read the report for omitted or shortened notes, timing choices, voice allocation, sample-bank selection and sequence bytes.

Six voices preserve room for game sound effects; an eight-voice conversion shares those resources with effects. A report showing fewer voices can be correct when the score has less overlap. Notes are not duplicated merely to fill the channels.

In Instruments / Channels, choose a suggested or manually selected native sample, mute channels and adjust priority. Percussion uses its own note/sample assignments. Play parts (MIDI) shows source-note activity; these bars are not measured SPC output amplitudes. Use native sample auditions and SPC playback to judge the converted result.

The themed conversion bar describes analysis, timing/voice preparation and encoding. Per-voice details identify the voice, note count, duration and processing of sample changes, volume, rests and bends. A completed conversion report is retained for review. Music export offers the supported full-song/loop count choices.

## Sound effects

Import WAV data into a chosen sound slot, or use Add new sound effects where available. Review auto-fit, duration, pitch and the native audition. Native playback rates can differ between slots; listening to the original WAV alone is insufficient to judge the in-game result.

Imported sound data must fit both the ROM allocation and the native sample/bank limits. The sample meter is not a promise that every combination of engine helpers, levels and sounds will fit. Assign the imported sound to the relevant actor or weapon where the corresponding sound property is offered.

Use Export sample to save the selected decoded sound as WAV. Export does not recreate a lossless original recording from an already compressed native sample.

## Finding settings in Engine

Engine begins with collapsed categories. Select a root or folder to read its overview and open a linked subsection. Search by a feature name; press Enter to move through matches. Familiar older paths remain searchable after the folder organization changes.

### Player

Starting conditions contains inventory and other startup settings. Movement and surfaces contains movement-related settings and Stamina. Camera and weapon motion groups viewbob and weapon bob. Sounds and visual feedback groups the player's audio and visual effects.

### Objects

Enemies and actors contains stock enemies and additional actor definitions. Items and rewards groups pickups and power-ups. Projectiles and blast effects groups shared projectile and explosion behavior. Stock enemies expose health, flinching, supported movement/attack choices, sounds and animation timing.

Flinching identifies pain chance clearly. Stock enemies use a percentage control; custom actor data uses the engine's raw 0..255 chance scale. A high pain chance still depends on the native hit/state rules; it is not a guarantee that every possible event interrupts an animation.

### Weapons

Open **Engine > Weapons > Stock weapons** and select a weapon. Choose **Ammo per shot** for a gun or **Reach limit** for Fist or Chainsaw. The simulation responds to your changes. See Weapons, projectiles and blast previews for the limits and examples.

### Environment and Actions

Environment groups doors, lifts, floors, stairs, ceilings, crushers and lighting. Open **Distance sounds** to choose near, middle and far samples for a sound event. Drag the listener to hear the result. Actions controls activation and sector effects. Edit the map geometry in DoomSNESed.

**Mirror mode** in Engine > Environment reverses the world and automap from left to right across all levels. Turning and strafing follow the view. Weapons, messages, the status bar and menus keep their normal orientation. This is a display and controls option in the ROM. Your map coordinates and artwork stay intact. Disable it and rebuild to restore the usual view.

World motion and texture timing changes the native floating-enemy tracking/opening steps, reusable-switch reset countdown and animated-texture rate. Animation can update every 1, 2, 4 or 8 native ticks, or remain frozen; these settings preserve the shared game clock and use existing ROM instructions.

Environment / 3D floor and ceiling textures enables an experimental native renderer, separate from automap floor drawing. Enable it to create a generated stone tile, then import a 64 x 64 PNG or BMP for the default texture or a selected native surface color. The converter matches image colors to the loaded ROM palette; normal native distance lighting still applies. Floor and ceiling surfaces sharing a color share that texture. Value 255 remains the native sky panorama and is read-only here; use Skies to change its artwork. Export PNG saves a 64 x 64 tile, or the sky's original dimensions when sky is selected.

Identical tiles share storage. Each unique tile uses 4096 pixel bytes and a 32-byte owner, plus a shared code/table allocation that must fit bank 5E. Disabling retains editable artwork and restores solid floors; Reset pending edits returns to the loaded ROM's state. Save a shared project to preserve imports for later changes. Analyze checks the final fit: this feature can exceed the remaining space of a full original campaign, so explicitly choose fewer custom campaign maps or reduce other assets when needed. No levels are removed automatically. Both normal and high-detail rendering are supported; combining this experimental renderer with vertical look is currently rejected. Textured rendering adds substantial Super FX work and can lower the frame rate compared with solid floors. Test your own maps, especially sky openings, doors and stairs, before sharing a ROM.

### Controls

Open **Engine > Controls > Controller buttons**. Enable **L + R + Up / Down weapon cycling**. In gameplay, hold both shoulders to stop walking, strafing and turning. Tap Up for the next weapon you own or Down for the previous one. Release the direction before the next tap. The order wraps around and skips weapons you have yet to collect. Release both shoulders to move normally. The regular X button still works. For scripted inputs, allow at least two video frames per press and two per release. The game can miss a one-frame tap.

Try it with PreviewEngine's default keys. Hold **C + V** and tap the Up or Down arrow. After picking up the shotgun, test both directions. If you have remapped the controller, use the buttons assigned to L, R, Up and Down. Check **Controls > Weapon cycle order** for the order. The pause menu uses its own commands.

To repair an earlier tools ROM with this setting enabled, open that ROM and use **Build ROM** to make a new SFC. The converter recognizes the earlier cycling code and replaces it on export. Retain the old file as a backup.

### Hardware

Hardware contains supported Super FX and rendering settings. High detail can cost rendering time and additional native helpers. The ROM-space warning applies to a single hardware feature as well as combinations. Test the exact final ROM; emulator overclocking changes performance observations.

### Screens, menus and music

Screens and menus controls supported title, demo, pause and intermission flow. Graphics edits their artwork; the text tabs edit supported screen text; Music edits scores and scene assignments. Music routing in Engine does not reconvert a score.

Startup flow lets you show or skip copyright and title screens and select an enabled starting map by name. Check this choice after changing a campaign. Skipping copyright preserves audio and hardware initialization. Skipping the title disables the title menu, the XBAND list and automatic demos. Enabling one of these restores title display.

**Choose difficulties and episodes for New Game**

1. Open **Engine > Screens and menus > Difficulties and episodes**. With **Customize New Game** off, the ROM keeps the original rules. The two easiest difficulties offer Episode 1, Hurt Me Plenty adds Episode 2, and the two hardest offer all three episodes.

2. Turn on **Customize New Game**. Check the difficulties and episodes you want. **Only** keeps just that row in its column. **Enable all** selects every difficulty and every episode with maps. An episode without maps stays hidden. If you add maps later, recheck the episode list before building.

3. Click either preview or focus it and press Up or Down to move the skull. The preview uses the ROM lettering. A hidden choice leaves a gap in the artwork. The skull skips the gap and wraps between visible rows. A single choice stays selected. Previewing a choice does not set the starting difficulty.

4. Build the ROM. During play, press **Start**, choose **New Game**, select the difficulty and confirm the episode. Each episode begins on its first included map. To include only two Episode 1 maps, check those maps on the Maps tab and turn on customization.

**Play one continuous campaign**

On the same page, turn on **Continuous campaign** and check the difficulties you want. The right pane shows the first included map and the map counts by episode. A normal start goes straight to the skill screen after the title. Choose a difficulty and press **A** to start. **New Game** during play uses the same skill list. Neither path asks for an episode. XBAND practice and automatic demo playback keep their own startup flow.

The campaign begins at its first included map on every difficulty. Health, armor, weapons and ammunition carry over when you enter another episode. Keys reset at the start of each level. The campaign keeps its exit routes, secret destinations, story screens and final ending. Use **Arrange maps** to change the order. Clear **Continuous campaign** to return to the episode choices.

With episode selection enabled, the normal start keeps the configured map and difficulty when available. Otherwise it uses the first enabled choice. Keep at least one difficulty and one episode with maps. If a change on the Maps tab leaves none, correct the choice before building.

To omit map data from the ROM, change the Maps selection. Save a shared project to keep your settings or reopen a compatible ROM built with this feature. Clear **Customize New Game** to restore the original menu. These options use existing space in supported USA-layout ROMs.

**Sculptured Software logo and sound**

Open **Engine > Screens and menus > Title screen > Startup**. Turn on **Sculptured Software logo sound** to show the logo and play its original light-sweep effect. Leave **Show Sculptured Software logo** on and turn off the sound for a silent sweep. The Williams logo has its own switch. The cue uses the existing sound bank, so turning it on costs no extra ROM space once the logo is installed.

**Record a demo and build a playlist**

1. Open **Engine > Screens and menus > Demo playback**. Choose an enabled **Level**. When working from a PWAD, the list follows the checked maps. In a shared project it follows the saved native campaign.

2. Click **Record gameplay...**. Play the level in the private PreviewEngine window with the keyboard or a controller. Close the preview or choose **Stop and import**. The editor appends the clip and keeps your normal starting level. The recorder also stops at Start or Select, death, a level change or restart, 4,096 input bytes or 15 minutes. Disable native mouse and look options for capture because the format stores controller input only.

3. Pick a row to change its name or edit its controller steps. **Polls** measures how many times the game reads the input. Long holds use a single step up to 65,535 polls. **Import...** reads a raw DoomFX recording. **Export...** writes the selected input stream to a .demo file. Choose the correct map when importing a raw stream. Use **Assign level** to change the selected row without adding a clip. Re-record after changing geometry or movement rules.

4. Enable **Play demos after title** and set the title delay. **Shuffle each round** plays every recording once in a shuffled order and avoids an immediate repeat between rounds. Turn it off to follow the list from top to bottom. A button during the title countdown starts the normal game. Input during a demo returns to the title. The idle playlist, permanent title, title menu and XBAND selection are alternative startup choices.

5. Check the per-row ROM bytes and total at the bottom. The total includes the shared player. A map-specific clip uses its input bytes plus 40 bytes of directory and header data. You can add up to 32 clips, each up to 1,024 steps, as space permits. Only one clip needs to be in working memory at a time. Disabling playback retains the clips. Use **Remove** to free their space. Reassign or remove a clip if you disable its map.

6. Save a shared .sntproj to keep the names and PWAD map associations. A compiled ROM retains the recordings, native map assignments, order and playback settings. Names are generated when you open the ROM on its own. Older single-demo projects still follow their original starting map until you assign a specific level.

**Title screen menu**

Under Engine > Screens and menus > Title screen, enable **Title-screen menu** for a panel on the title. Press Start to open it. Up and Down move the highlight. Press A on NEW GAME to begin or B to go back. Left, Right and A switch the selected audio option. Choose audio rows under Pause menu. The title menu, XBAND level list and idle demo are mutually exclusive.

The preview uses the current title artwork. Click Start or the image, then click a row or use the arrow keys. With the image focused, Enter opens or closes the panel, A chooses and B goes back. Previewing a selection leaves the project and ROM unchanged.

### One-controller XBAND practice

In **Engine > Screens and menus > XBAND practice**, set **XBAND level select** to True. The normal startup screens play. Press a button at the title or let it fade. The map names zoom into view in Mode 7 while the ROM's intermission music plays. This is a local, single-player menu. You only need controller 1.

- Move with **Up** and **Down**. Holding a direction scrolls through the choices. Press **Start**, **A**, **B**, **X** or **Y** to start the highlighted level. The list follows the enabled SNES positions in **Arrange maps** and uses the same map names as the automap.
- **Timer and roulette** defaults to True. Set **Countdown (seconds)** from 1 to 99. The default is 15. The clock starts when the zoom finishes. When it reaches zero, the skull cycles through the list, slows and selects a map. **Select** starts the spin early. A one-map campaign starts the only map when time runs out.
- Turn **Timer and roulette** off to choose at your own pace. The timer disappears and Select cannot start a spin. The screen waits for confirmation.
- The converter preview lets you click a name or use Up and Down. Use Back and Start to replay the zoom. Space or the Spin button starts or stops a sample spin when timing is enabled. In the ROM, a spin runs to completion. The preview estimates PWAD slots until conversion assigns them.
- **Player start** defaults to Player One. Choose **Shuffle Once Per Level** to keep a selected deathmatch start through deaths and restarts. Choose **Shuffle On Every Respawn** to roll again. The same spot can be chosen twice. Enable shuffling before importing a PWAD to keep its deathmatch markers. The converter tests skill flags, clearance, hazardous floors and solid objects, then uses Player 1 if no marker passes.
- Multiplayer items lets you collect the extra weapons, ammo, keys and power-ups flagged for multiplayer. Multiplayer enemies adds monsters marked the same way. Both honor skill flags. The USA campaign has 76 flagged pickups and no extra flagged monsters. Use DoomSNESed to mark enemies or supply them in a PWAD. Enable the matching option before building a PWAD so the converter keeps those objects.
- Hide enemies (XBAND rules) keeps Player 1 and fixed objects while suppressing all other movable actors, including friendly actors. This turns off Multiplayer enemies. Re-enable Multiplayer enemies to cancel that rule. A map that needs a boss kill may have no usable exit with enemies hidden.

Ordinary objects take priority if the native limits of 84 movable or 180 fixed objects are exceeded. Check Report for skipped extras and usable starts by skill. For example, E1M7 skips 7, 8 and 7 extra pickups on easy, medium and hard. The item and enemy switches use the existing loader. The standalone level list reserves 1,536 bytes in bank 1F and spawn shuffle needs space for its code and map masks. Analyze before building. A smaller campaign may make room for features that cannot fit all the original maps.

System information optionally restores a separate source-style boot diagnostics screen, using the ROM's existing font and text renderer. It waits for held controller buttons to be released, then shows for the selected time or until a new button press. It follows the chosen copyright/title flow afterward. It reserves 1072 bytes in native bank 5F and no additional RAM. Disabling retains its reservation. The source engine's generic Super FX processor and RAM labels describe the native hardware; this screen is separate from gameplay counters.

Pause cheat controls optionally adds native inventory and timed-powerup commands. Pause the game, hold L+R, then use a combination below. Release all buttons before using the ordinary pause menu again. Commands run once per changed combination, only while the Super FX is stopped and the player is alive. Global controller remapping applies before these logical button names. Mouse menu input is unchanged. This option uses 1584 bytes in bank 5F, no additional RAM or movable-object slots, and is off by default. Disabling retains its reservation. These are native pickup effects; permanent god mode and noclip are not supplied.

- L+R+A: weapons, ammunition, armor and keys. L+R+Up grants weapons, ammunition and armor while keeping current keys.
- L+R+B: restore health to at least 100. L+R+X: armor 200. L+R+Left: give and select the chainsaw.
- L+R+Down: computer area map. L+R+Right: berserk, health and the fist.
- L+R+Y: timed invulnerability. L+R+A+Up: radiation protection. L+R+X+Left: invisibility. L+R+X+Down: light goggles.

Powerup duration controls the native timers, with a default of 60 nominal seconds. Native timer updates still determine the effect's actual duration.

### Automap

Choose native lines, sector floor drawing and supported transparent overlay behavior. Floor visibility follows the configured discovery/map rules. Full-campaign floor geometry can require substantial space. Transparent drawing and additional overlays also cost rendering time.

The optional game/transparent-map/full-map cycle changes successive automap-button presses. Inspect overlay placement and status-bar behavior in a built ROM. Keep ordinary lines available when testing an optional floor mode.

### HUD and status bar

Engine / HUD and status bar groups layout, faces, counters, notifications and message timing in one place. Gameplay counters and notifications can show FPS, engine frame number, level time, enemy and secret totals. The timer displays HH:MM:SS.mmm; turn Show milliseconds off for HH:MM:SS. Native ticks limit its resolution. FPS decimals are rounded from native elapsed ticks; they do not increase measurement resolution.

HUD and status bar / Debug counters exposes the supported object/task and position diagnostics. It does not activate every compiled-out DoomFX debugging feature. Extra rows require drawing time. Enable only the information you need.

## Running stamina

Open Engine / Player / Movement and surfaces / Stamina. Enable the feature and choose the running capacity. Running while moving depletes it; walking refills it. On exhaustion, movement returns to walking speed. Capacity is 1..300 seconds in native ticks.

Show stamina meter, under Engine / HUD and status bar / Gameplay counters and notifications, displays STAMINA NN% with the small red in-game font. Turn it off to retain stamina behavior without that row. The meter uses the active native font, including a supported replacement. Pause freezes the gameplay timer and stamina update.

Stamina reserves native helper space and one inactive movable-object slot for its per-level state. The HUD meter can require its shared drawing allocation too. Disabling an already installed helper retains its allocation for reuse. Analyze reports the actual combined cost.

## Enemy flinching, knockback and movement stun

Open Engine / Objects / Enemies and actors, then choose a stock enemy or an added actor. Flinching contains Pain chance. Stock enemies display their native chance as a percentage; added actor programs use their native 0..255 threshold.

Player damage response contains Player knockback and Player movement stun (seconds). Knockback is 0..127; zero disables it. Stun lasts 0..300 seconds in native ticks. Stun suppresses walking and running while leaving turning, firing and Use available. Existing momentum is not erased, and a shorter new stun does not replace a longer active one. These responses respect the player's native death and invulnerability checks.

Contact instantly kills player is a separate, optional setting for each stock enemy or added actor. It requires a live, solid actor and physical body overlap. Walls, closed portals and separated heights prevent the contact death. Native crouching changes the body height used by this check. Sprite artwork size does not define the collision bounds.

Contact death respects native invulnerability, but armor and difficulty do not weaken an enabled instant kill. Normal attack damage remains separate. It uses native ROM helper space without adding a sound sample or a movable state record. Disabling an installed helper retains its allocation for reuse; a build from your original ROM without the feature does not reserve it.

Enemy responses apply to direct attacks and tracked projectile hits. A separately configured projectile response takes precedence over the shooter's response. All-zero projectile response settings leave the enemy response available. A projectile pushes in its travel direction. Native blast damage and blast targeting remain separate settings; these controls do not add PC BFG tracers.

Open Objects / Projectiles and blast effects for stock projectile properties or additional projectile definitions. Additional projectiles have their own Player damage response controls. To make a direct-hit push without health damage, set the damage multiplier to zero and choose DirectHit as the impact behavior. A blast callback can still cause separate radius damage.

Responses reserve native helper space. Movement stun shares one inactive movable state slot with stamina. Tracking enemy shots also uses a fixed ownership record for each live tracked shot. If the required runtime slots are full, native hits continue but an extra response can be omitted. Analyze checks ROM allocation; crowded scenes also need gameplay testing. Test these optional changes in an emulator and on the target hardware before sharing a finished mod.

## In-game text and notifications

Text sections preview supported messages with the native font as you edit. Pickup/key messages and story/credits text have different native layouts and limits. Unsupported characters or overlong native fields must be corrected before export.

Engine / Actions / Linedef actions / Text triggers enables display-text actions. DoomSNESed offers W1/WR walk-over and S1/SR Use triggers. Use actions require the front side and native use distance. Style and hold duration are shared; activation and text are assigned per line. A text action does not automatically replace a switch texture.

Engine / HUD and status bar / Gameplay counters and notifications / Notifications offers A secret is revealed! at the upper left or center, with an independent duration. It triggers on first discovery of a secret-marked sector. It uses the small red font rather than the story-screen font.

## Exporting SNES levels to a PC PWAD

Choose Export PWAD beside Build ROM. The separate window reads the saved ROM; build pending map edits first. Choose map slots and their PC E#M# names. Registered Doom supports episodes 1..3; episode 4 requires Ultimate Doom.

PC texture mode restores the known SNES-to-PC wall names and maps native floor colors to editable PC flat names. Review these mappings: native solid colors do not uniquely identify the original PC floor artwork. Sky exports as F_SKY1. Lost source information cannot be reconstructed automatically.

SNES artwork mode copies supported walls/skies and generates solid flats. It needs your own Doom/Ultimate Doom IWAD to retain the complete texture/flat definitions and switch/animation dependencies. Retain SNES palette also recolors PC sprites and interface graphics. Leave it off to preserve the normal PC palette.

Objects / enemies maps native types to PC Doom thing numbers; zero omits an object. New native actors need an appropriate PC substitution. Native AI, engine patches, weapons, audio and scripts are not standard Doom 1 PWAD features and are not copied as such.

The exporter rebuilds classic nodes and blockmaps using bundled ZDBSP. It validates map tables, indices, BSP references and output structure before saving. Unusual maps can still need review in a PC editor or source port. A missing stored reverse surface uses front-side textures and is listed in the report.

### Legacy ROMs and corrupted maps

Some older source-tool ROMs support read-only extraction after their map tables and bounded records are validated. Invalid map slots are omitted individually and reported; valid slots remain selectable. This fallback does not weaken the normal native editing checks.

For older layouts, use PC texture names if native artwork export is unavailable. Check **Report** for the list of included and skipped maps before opening the PWAD in your PC editor.

### Export progress and errors

The themed loading bar and timestamped Report log describe map encoding, geometry counts, PC name restoration or native artwork conversion, classic node building, validation, output bytes and saving. The report remains readable while export options are locked.

A failed export keeps the processing log and adds the error. A successful export reaches 100% and names the saved file. The source ROM and IWAD are not overwritten. Load the resulting PWAD with your own PC Doom IWAD; it is not a standalone game.

## Detailed project workflow

### A shared editable project

Use Project > Save project in DoomSNESconv, or File > Open project in DoomSNESed, to work with the shared .sntproj format. In the converter, Ctrl+S saves, Ctrl+Shift+S chooses another project name, and Ctrl+O opens a project. A project is the editable working document; Build ROM produces a playable result from it.

A shared project retains editable native maps, campaign selection, conversion options, staged graphics, music, sound replacements, text, actor definitions and Engine settings. An imported PWAD is retained in compressed form. Once replacements are saved into the project, the original PNG, WAV or MIDI import files are not needed to rebuild those saved replacements. Keep the originals anyway when you may want to revise their quality or conversion choices.

The base Doom SNES ROM stays separate. The project records its identity. If the ROM moves, locate the same base when prompted; selecting a different modified ROM is not a substitute for restoring the project's original input. Keep the project and its base together in your own backups. The friend-test ZIP does not contain your ROM or project.

Some object-capacity and native allocation failures can remain in editable map drafts so you can save, reopen and repair them. That does not make the draft playable: building still checks those limits. Invalid geometry or unsupported source data can prevent preparation sooner. Read the named map and skill in an error rather than assuming it describes the map currently visible in the editor.

### Moving between the tools

Save the shared project before opening it in the other tool. Reopen the latest saved file after returning. Two running windows do not synchronize their unsaved drafts. Use descriptive project filenames for experiments, especially before changing the campaign map list or deleting actors and sound slots.

A compiled .sfc is useful for playing and reopening supported ROM modifications, but it does not preserve all original authoring decisions. A .sntproj is the preferred way to continue a combined map, graphics, music and Engine project. Older .sned and .dse files serve different map/project or runtime patch purposes; renaming one does not turn it into a shared project.

Reimporting the source PWAD can replace the prepared native map edits. Save a separate project first when you need both the hand-edited version and a new conversion. Asset and Engine drafts are separate from that decision; inspect the resulting map selection and conversion report before exporting.

## Campaign and optimization reference

### Disabled maps and reclaimed space

The compiler writes only the selected campaign levels. Empty positions use the engine's empty entry, which can free storage for other assets. If a campaign starts after E1M1, the native startup pointer at E1M1 shares the first level's data for compatibility. DoomSNESed and the demo picker list that map once. The last normal exit leads to the Episode 3 ending.

When reopening an older converted ROM, the tools check the campaign route and the compiled room data before hiding old placeholder rooms. Save a new ROM to remove verified placeholders. A small room you designed yourself is kept. Save the original source and project if you plan to restore excluded maps later. The compiler preserves shared and protected data.

A successful one-map build normally remains a 2 MiB ROM. Freed space is available inside that image. Maps still have their own format, object and geometry limits, and music still has its separate SPC RAM budget. Original-ROM asset mode and a project without an explicit campaign selection can preserve the full original campaign.

Choose the included levels yourself. Automatic recommendations are a starting point for the current inputs, not a promise that every later Engine or graphics edit will fit. Re-run Analyze after adding new actors, sprites, sounds or native helpers. The report explains shortages without silently removing levels.

### Choosing compromises deliberately

Keep a source-quality project and create a second project for size experiments. Change one category at a time: selected maps, geometry simplification, object counts, graphics encoding, music voice/detail choices, then additional Engine helpers. Compare the output report as well as the meter. A smaller source PNG or MIDI file does not directly measure native ROM or SPC usage.

Sector merging can save data only when the relevant heights, textures, lighting and actions are compatible. Tags link lines to sector behavior; compacting tag numbers should preserve those links. Inspect special rooms and moving floors after any geometry optimization. A technically valid map can still change its intended play if you remove a barrier, object or action that was part of a puzzle.

PC-only behavior needs an explicit compromise. The converter's supported substitutions omit monster-only blocking rather than turning it into an impassable wall for everyone. Masked middle portal textures such as fences can be omitted during substitution. That can change the appearance or accessibility of a source map, so inspect the affected areas in the native editor and test the ROM.

## Map editing reference

### Selection, movement and native numbers

The grid's arrow-key movement helps navigate the map. Ctrl-click lines to build a multi-selection when applying shared line values or textures. Check the current selection before editing: a line can have different front/back surfaces, and a portal's available surfaces differ from a one-sided wall.

Use the line and sector property windows to edit native action, tag and texture values together. The native internal sector number is useful when comparing a converter report or old development-tool data with the editor's visible geometry. It identifies the native sector record; it is not a new linedef tag or a PC Doom editor's unrelated numbering scheme.

Sky is the native value 255. Select the visual sky entry in a supported flat picker rather than approximating it with a colored floor. Other native color/flat values and wall texture IDs use their own catalogs. A number from a PC WAD texture list is not automatically the same asset number in SNES Doom.

### Map changes and objects

Clipboard and map-editing operations should be followed by a geometry check and a test export. Use Undo for a recent draft change; keep a saved project before replacing a whole room or importing a new PWAD version. An editing preview helps spot disconnected geometry, offsets and missing textures before native compilation.

Select a supported monster or pickup in Objects mode and set **Multiplayer only** in its properties. Keep the appropriate skill flags checked. Regular single-player rules skip this object. To include it in solo play, enable Multiplayer enemies or Multiplayer items in DoomSNESconv under Engine > Screens and menus > XBAND practice. The flag is preserved in native map data and in exported Doom PWAD things.

Use **DeathMatchStart** (object type 4) for a potential solo shuffle location. Keep a normal Player 1 start. Apply skill flags to each marker. In the spawn inspector, a blocked marker has a reason such as low headroom, a nearby wall or an overlapping solid object. Test the exported level after changing its geometry or actors.

Adding an actor requires a movable-object slot. Ordinary scenery and pickups can use the fixed pool instead. Converting a decorative object or barrel into an actor changes its pool use even when the sprite looks identical. Capacity is checked per map and skill; the largest total is not the only constraint.

Large sprite dimensions do not automatically enlarge collision. Set actor body dimensions deliberately and test narrow doors, ceilings, ledges and player contact. A wide billboard may overlap a wall visually even when its smaller collision body is valid. Corpses and death/removal behavior deserve their own movement test.

## Graphics reference

### Import size, encoding and palette

Read the native dimensions next to the selected asset before importing. A PNG or BMP is decoded into pixels and then encoded for the selected native asset type. Wall columns, sprite billboards and tiled screens have different storage rules. Matching an image's width and height is necessary for many replacements, but it does not guarantee that the image has the same encoded cost as the original.

The size-oriented encoding option uses the supported native representation and palette constraints. Keeping more colors or a less compact representation can cost more ROM space. Compare Analyze results for the same asset with the available encoding choices; do not judge by the compressed PNG's size on disk. Keep an unmodified exported image as a visual reference.

Palette changes can affect other graphics that share that palette. Inspect the title, HUD, weapon and sprite previews after changing shared colors. A transparent sprite background must remain transparent in the native result; painting it black can make a visible rectangle. Preview the actual converted asset rather than relying only on the source image editor.

### Weapon frame canvases

Weapon frames can be exchanged through a 320x256 reference canvas, matching the old full-frame artwork workflow. The large frame is an editing/placement canvas; the native result is still packed into the weapon's tiles. Use the export option to recover the full-size reference layout, edit that layout, then import through the weapon-frame conversion controls.

Preserve the expected weapon position and transparent background when round-tripping a frame. Check each animation frame, including muzzle flash and recoil/cocking poses. Changing animation behavior can skip a frame without deleting its artwork. Test both the idle and firing sequences; a correct single-frame preview does not prove that the entire animation is aligned.

### Sprites, keys and HUD artwork

Replace an existing sprite when you want to keep its native actor role. Use the new-sprite/actor workflow when you need a separate definition and have enough room. A sprite frame index, an actor type, and an actor's animation state are different things: adding artwork does not by itself create a new enemy behavior.

Keys, status faces, weapon graphics and the small red message font belong to the Graphics controls for their corresponding native assets. Their palette and layout constraints differ from a title screen. Inspect key colors against their in-game blue/red/yellow meanings and verify status faces across the health ranges.

## Music reference

### Sources, assignments and stock tracks

Select the intended music target before importing or replacing a score. Level music, title music, company-logo music and intermission/story-related music are separate assignments. Editing one target does not automatically replace every tune that can follow it. Test transitions such as starting a level, pausing/resuming, exiting to intermission and reaching episode text.

The editor can work with supported stock music from the loaded ROM as well as imported scores. Keep the editable source in your project when available. A native sequence does not retain every original MIDI event or authoring channel in a form that can be reconstructed perfectly. Rebuilding an already converted track may make different voice-admission decisions from editing its original source.

MIDI, MUS and supported RIFF MIDI inputs describe notes and instruments rather than the SNES samples themselves. Assignments translate those instruments into the ROM's available banks and sample definitions. Bank-specific variants can share a sample number while differing in sound. Audition the selected sample and the converted sequence before judging the full arrangement.

### Voices, priority and timing

Six music voices leave the usual two SPC voices available for effects. Eight-voice music is an explicit choice and can compete with effect playback. The reported allocated count reflects actual admitted overlapping notes: unused tracks are omitted rather than filled by duplicating notes. A sparse source can legitimately use fewer voices than its chosen maximum.

Channel priority influences which notes survive when simultaneous demand exceeds the voice budget. Increase an essential melody, bass line or rhythm channel and rebuild the conversion; changing the priority does not rewrite a previously saved ROM by itself. Use the musical result and the omission/shortening report together. A visual note-activity meter represents source or converted note activity, not measured acoustic loudness at every DSP output.

Tempo changes, note lengths, sustain, velocities and supported pitch bends are translated into the native driver's timing and pitch commands. The native clock and finite sequence space impose quantization and event limits. Extremely dense bends, long sustain passages and many overlapping notes can require simplification. Modulation, reverb or SysEx that the converter omits should not be expected to reappear in the ROM.

### Fitting a longer score

Start with **Original** sample quality and six voices. In **Convert / Edit**, leave **Pack only selected instrument samples** and **Pack voice tracks by instrument** on. Select **Auto convert / fit**. It opens a file picker when the slot has no imported score. Otherwise it refits the current score. The report shows the original and retained duration and how much sequence space remains. Repeating patterns, long rests and better placement of notes across voices can save sequence space while keeping the original BRR sample rates.

- **Keep the ending, simplify busy parts if needed** spreads reductions through the song if the full arrangement will not fit. It can combine doubled notes and omit less important notes. Turn it off to favor a denser passage from the start.
- **Try smaller SNES instruments for automatic matches** lets the converter try related instruments already in the game. A different sample can change the tone. The report lists each substitution. Turn this off to keep the suggested sound, or enable **Keep current instrument assignments** to protect your edits.
- **Allow fewer voices to keep the full song** gives the automatic pass another option. Leave it off to keep the requested voice budget.

Check the duration, retained notes, timing and bank in the report. Listen through busy passages and pitch bends. Reaching the final beat can still involve shortened or omitted notes. For a score that remains too large, try simpler dynamics, fewer simultaneous parts or a shorter passage. Half and Quarter quality are optional changes to the samples.

The ROM allocation meter and the peak SPC sequence budget answer different questions. A ROM can have free bytes while the selected song and instrument bank cannot fit in audio RAM. Conversely, a small sequence can coexist with large ROM sample imports. Check the sequence report, bank allocation and final ROM report separately.

### Playback and export

Rebuild after changing instrument assignments or priority, then audition the result from a clean playback start. Stop playback when comparing another import. The project preserves the editable choices separately from the native sequence written to the ROM. If a replacement works in the editor, also test it after saving the ROM and entering a level; intermission and pause transitions are separate paths.

Choose a finite song pass or the available loop-count export option for an audio render. Looping preview and an exported one-pass recording are different choices. Give exports distinct filenames so that a previous listening reference remains available. The tool's sample audition is short by design; it is not the complete converted song.

## Sound-effect reference

### Native sample slots and pitch

Choose the destination sample/effect deliberately before importing a WAV. Several game effects can share one sample while using different native rates or pitch settings. Replacing that shared sample can change more than the one sound name currently selected. Compare its preview with the effect as heard in-game.

Auto-fit adapts an import to the selected slot's supported sample budget and rate constraints. BRR block alignment, looping and native playback frequency determine the final data and pitch. A WAV's original sample rate is not a promise that every SNES effect will replay it at that same pitch. Audition with the destination effect's native settings when that is the intended replacement.

Keep enough attack detail for short effects, and avoid a long silent tail when space is limited. Excessive trimming can make a shot or impact feel cut off; excessive gain can distort the encoded sound. Use the source WAV and the exported native-decoded WAV as comparison references. Sample export is WAV only.

### Added effects and actor assignments

Adding a sample and assigning an effect are separate steps. Give a new sound a clear name, then select it in the actor/enemy or weapon/projectile sound property that should trigger it. Alert, pain, death, attack and impact callbacks occur at different native points. Choosing an alert sound does not change the actor's attack sound automatically.

Deleting or rearranging added slots requires reference remapping. Save the project first and inspect affected assignments afterward. A sample meter shows storage pressure, not a guarantee of available runtime voices or correct callback timing. Test overlapping music, gunfire and enemy sounds in a crowded scene.

## Engine behavior reference

### Enemies, actors and damage

Health and pain chance control different things. Health determines survival; pain chance controls the native opportunity to enter a flinch reaction. A zero-damage hit can still carry an explicitly configured movement response. Contact instant kills are independent of normal attack damage and respect the native invulnerability guard.

Friendly, docile and selected-target behavior changes target eligibility. Docile actors can move without seeking attacks; a friendly actor can target eligible enemies. Flying/hovering behavior, ledge departure and body dimensions must be tested with the map's ceilings and floors. These are native engine rules and supported helpers, not an unrestricted PC source-port actor scripting language.

For a barrel actor, the native barrel-explosion death behavior provides its blast callback, sound and removal sequence. Its death-blast and ranged damage can share a native word. Review both properties when changing either. Authoring a different death sequence can intentionally remove the explosion behavior.

### Weapons, projectiles and blast previews

Open **Engine > Weapons > Stock weapons**. Damage, cadence, firing sound, projectile choice and visible animation frames have separate settings. Check the actual firing and reload timing after hiding a frame.

- **Ammo per shot** on the pistol, shotgun, chaingun, rocket launcher, plasma gun and BFG accepts 0 to 127. Zero gives free shots. **Full backpack** shows how many attacks the configured capacity buys. The pistol and chaingun can charge different amounts from the same bullets. A pistol costing five rounds fires ten times from 50 bullets. With fewer than five left it cannot fire. The native fallback checks what the player owns and can afford. Restoring all six standard costs restores the original ammo routine.
- **Fist** and **Chainsaw** have separate reach limits. Height limit applies to both. The defaults are 64 units of reach and 42 units of height. Set either limit from 0 to 127. Distance along the longer horizontal axis and absolute height difference must each be strictly below their limits. With 64 reach, 63 passes and 64 misses. Zero prevents hits. Drag the target horizontally for distance and vertically for height, or focus the target and use the arrow keys. The map can still obstruct a hit.

Native blast targeting uses its supported distance and line-of-sight rules. Ordinary rocket/barrel radius behavior and the BFG's secondary blast are distinct. The BFG controls retain SNES Doom behavior; they do not add a PC tracer fan. Secondary damage and the projectile's damage can share a native value.

The weapon/projectile/BFG simulations are bounded editing aids. Cover, target health and example random outcomes help explain an edit, but a simulation is not a full native map/AI execution. Check the saved ROM too, particularly for simultaneous blasts, immunity, friendly targeting and crowded object pools.

### Movement and environment

Walking/running limits, movement scale, momentum retention and low-speed stopping affect different parts of motion. A slippery floor-color rule can override grounded friction. View sinking changes the camera over a selected floor color; it does not create liquid volume or underwater physics by itself.

Weapon bob and view bob are independent. Inverted weapon bob reverses the weapon's motion, while camera view bob moves the view. Choose the supported speed/cycle and amplitude controls separately. Jump/crouch use the selected native Run-button behavior; a key remapping changes the physical button that supplies that action.

The focused movement scene is a lightweight editing renderer using its reference room, loaded ROM assets and staged replacements. Automatic demonstrations are finite; interactive mode continues until Stop or leaving the pane. It illustrates the selected movement, stance, gravity and bob values without booting the ROM. Play preview is the separate full-runtime check.

Doors, lifts, floors, ceilings, lighting and sector actions have distinct native timing/step fields. Changing a global movement step can affect several actions that share that implementation. A line action needs the correct activation, tag and sector arrangement. A selectable source constant is not evidence that every unused development-only switch can be patched into the retail engine.

### Native status bar layout

Open Engine / HUD and status bar / Status bar layout, then choose Edit status bar layout. This button appears only on the layout page. The visual editor follows the selected theme, including its controls, side panel and labels. Move or hide the ammo, health, armor, key icons, weapon indicator and face sprites. Positions are local to the native 216 x 32 status-bar area. The editor constrains every component to that area and retains its native tile count and size. Overlaps are allowed; the preview shows the result so you can arrange the components yourself.

Drag a component in the visual editor or enter its X/Y position. Show this component controls visibility. Reset selected to stock restores its original position and visibility. Preview ammo, health, armor, face and weapon variants are examples only and do not change gameplay values. Staged status-bar graphics, digits, keys, weapon indicators and faces are used in the preview.

The background artwork and its printed AMMO/HEALTH/ARMOR labels remain in place. Edit that artwork separately in Graphics when making a different arrangement. Layout changes use the existing sprite table and the native dynamic-ammo vertical-position operand; no additional drawing helper, ROM allocation or sprite slots are needed. Hidden elements preserve both coordinates through ROM and shared-project import, so re-enabling restores their position. Native fist/chainsaw ammo suppression and ongoing digit/key/weapon updates remain active.

### Native message and status-face timing

Open Engine / HUD and status bar / Message timing. Pickup message duration and locked-door message duration are independent native tick counts. The retail default is 180, roughly three seconds at the usual 60 Hz video timing. Zero suppresses that class of message; it does not remove a pickup reward or bypass a required key. Line-text triggers and secret notifications retain their own duration controls.

Status face timing edits the surviving native expression holds, 1..255 ticks. The original source's GetItem and Hit labels are misleading: the artwork identifies those groups as pain and heavy-damage ouch. New-weapon grins are a separate group. Changing an unused table does not activate its gameplay trigger.

Open Engine / HUD and status bar / Status faces / Status face timing or Status face events, then use Edit status-face animations to select any of the 32 SNES face images, change step timing, reorder steps and see a live preview. The editor uses the native list capacities: one step per special expression and sixteen per idle health band. It edits existing bytes and preserves list terminators. Its preview repeats the selected list at 60 ticks per second; a gameplay expression instead returns to idle when its native list ends. Staged face artwork appears in this preview. Frames are cached while the window is open.

Open Status face events under HUD and status bar / Status faces and enable pain, weapon grin and ouch to activate the unused expressions. Losing up to20 health in an update selects pain; losing more than20 selects ouch. Acquiring a previously unowned weapon selects the grin. Selecting another owned weapon does not count as a pickup, and starting inventory does not trigger a grin. New-weapon grins take priority over damage expressions; ouch takes priority over ordinary pain. Death and invulnerability override these expressions. The five special-expression variants use 81–100+, 61–80, 41–60, 21–40 and 1–20 health. Existing idle animation retains the SNES engine's original health selection.

Holding the logical fire button continuously for 120 nominal ticks (about two seconds) also uses the pain/rampage face for the current health band. Fire is the native Y action after button remapping; Run is a separate B action and does not trigger it. It stays displayed while fire remains held; releasing fire resets the delay and returns to idle. Short bursts do not accumulate. Damage and new-weapon expressions take priority, with death and invulnerability still overriding them. This is included in the existing Status face events toggle. Previously compiled face helpers are recognized and upgraded when the ROM is rebuilt.

Pain and ouch use a default hold of 60 nominal ticks (about one second); the new-weapon grin uses 120 ticks (about two seconds), following PC Doom's expression timing. Existing ten-tick defaults upgrade when enabling or rebuilding status-face events. Custom ROM durations and explicit settings in Status face timing or the frame editor are preserved. Ouch is protected from smaller damage reactions during its hold, and damage does not cut short a weapon grin. Death and invulnerability still take precedence.

Status face events require 2,096 bytes in GSU bank5E and one inactive movable state slot, separate from the processing and sector lists. Sustained-fire behavior reuses that allocation and state slot. A map restart clears its history. When the dynamic pool is full, the controller falls back to native animation. Disabling retains its ROM helper for later reuse; an already allocated state slot lasts until the map resets. Analyze checks exact ROM placement. A feature by itself or combined with other mods may exceed the remaining full-campaign space; custom single/multi-level projects can free space. No levels are removed automatically.

PC Doom's ST_updateFaceWidget and ST_calcPainOffset were references for missing event/history logic; SNES face art and native data tables remain in use. The intended positive health-loss test is used for ouch, rather than copying the original PC source's reversed-subtraction bug. Reference: https://github.com/id-Software/DOOM/blob/master/linuxdoom-1.10/st_stuff.c

### Palette animation steps

Open Engine / Player / Sounds and visual feedback / Palette animations. Each existing native step has a palette number and a duration from1 to32767 native ticks. Palette0 is normal,1–8 are red damage palettes,9–12 are gold pickup palettes and13 is radiation green. Assign the step numbers in your preferred order to change a sequence. Normal, radiation, berserk, four pickup intensities and eight damage intensities are available, with51 steps in total. The berserk base state shares the last step of its three-step animation. Native list capacities, pointers, terminators and event triggers stay intact. These changes add no ROM allocation and work with the separate Palette effects tint-strength controls.

### Native sound and hearing

Open **Engine > Environment > Sound and hearing**. Hearing cutoff uses the greater of the absolute X and Y distances. Its range is 0 to 1,024 world units with a default of 1,024. Zero silences spatial world effects. Direct player and interface effects bypass this cutoff.

World volume and priority ranges from 0 to 255 and defaults to 254. It sets close-range volume and scales distance falloff beyond 254 units. Player volume and priority defaults to 255 and applies to the player-sound callback. The volume byte also sets queue priority.

Under **Engine > Environment > Distance sounds**, select one of 28 shared events, such as Door Opening. Assign a Near, Middle and Far effect. The listener bar shows the resulting ranges in map units. Drag and release the listener, or set a distance and click Listen. Reset event restores this event's values from the loaded ROM. Every caller of the event uses the same samples.

The thresholds use sound volume. At or below **Far maximum** the engine selects Far. Up to and including **Middle maximum** it selects Middle. Above that it selects Near. Far must be lower than Middle and both must be below 255. With default gain and thresholds 128 and 208, the door switches from Near to Middle at 308 units and from Middle to Far at 502 units. The cutoff at 1,024 silences it. Changing world gain can make a range disappear.

Effects per update sets the native queue limit from 1 to 8, default 8. This leaves the SPC music voice count unchanged. Original uses the retail priority algorithm. Prefer louder replaces the quietest queued effect only if the new one is louder. Older sounds win ties. Keep first preserves the initially queued effects.

The distance sample table, queue settings and player-callback volume use existing ROM bytes. Custom hearing or world gain needs a 304-byte helper in GSU bank 5E. Once installed it retains its reservation when restored to defaults. Imported sounds need their own space. Check Analyze for the complete set of edits.

### Damage and armor rules

Open Engine / Player / Damage and armor. Damage received sets the percentage applied on the easiest skill before armor; the native default is 50%. Set it to 100% to remove the easy-skill reduction or 0% to prevent ordinary health and armor damage on that skill. Other skills keep their incoming damage. Each percentage stage rounds down.

Damage absorbed sets the share paid from armor, capped at the armor points remaining. The native default is 50%; 0% leaves armor untouched and absorbs nothing, while 100% protects health until armor runs out. SNES Doom tracks one armor amount rather than separate absorption grades for different armor pickups.

These rules retain the native invulnerability and death guards, health/death handling, pain sounds and palette callbacks. Knockback and stun remain independent and may still occur when ordinary damage is zero. Instant-contact death bypasses ordinary damage percentages. Damaging floors that use the native player-damage routine also use these rules.

Changed percentages require 304 contiguous bytes in GSU bank5E and no additional RAM. Resetting an already modified ROM to 50% / 50% retains its helper for reuse. Analyze reports placement failures; a full campaign or combination of features may not fit even when a smaller custom campaign does.

### Damaging floors and damage exits

Open Engine / Actions / Sector actions / Damage and timing. Low, medium and high damage amounts continue to use their native handlers, including custom sector actions. Enable Independent floor-damage clock to choose a separate interval of 1–18,000 ticks (60 ticks per nominal second). The default interval is 60. The clock advances once per active engine update, carries remaining phase across variable frame times, and resets with the map. At most one hit occurs per engine update. The shared one-second timer and lighting tasks keep their timing.

The independent clock reserves 1,584 bytes in GSU bank5E and one inactive movable state slot, separate from linked sector objects and processing lists. If the pool is full, damage falls back to the native shared timer. Grounded-player, radiation-suit, normal-sector and death protection checks remain. Disabling retains the helper for reuse; its state slot is released on map reset. The feature is off by default.

Exit below health sets the threshold used by native exit-damage sector11 and custom Exit damage profiles. The native default is 11: finish when health falls below 11. Values 1–127 are supported. The check runs after the native damage/protection handling, and the next-level command remains 11 independently of the chosen threshold. Changing the threshold reserves another 144 bytes in bank5E and no RAM.

These features may not fit alongside other changes in a full base-ROM campaign. Analyze reports the actual allocation; custom single/multi-level projects can free space. Existing levels are never removed automatically.

### Teleport behavior

Open Engine / Environment / Teleport behavior. Keep horizontal momentum preserves the native fixed-point X/Y velocities. Keep entering angle retains the object's facing instead of taking the destination teleport spot's angle. Allow crossing from either side enables both crossing directions for the native once/repeat handlers; once-only lines still mark themselves used. Destination coordinates, height, tags, object eligibility and native sector-list removal/addition are preserved. These options edit existing bytes and add no helper allocation.

## Appearance and preview runtime

### Shared appearance preferences

Choose **Theme** in DoomSNESconv or **View > Theme** in DoomSNESed. You can also pick a theme on first startup. Both tools share the saved appearance. Select a theme to preview it on the open windows. Choose **Apply** to save it. **Cancel**, Escape and the close button restore the previous appearance. Aero glass adjusts automatically.

**Windows Media Player Visualizer** uses a moving plasma background. Adjust the Red, Green and Blue sliders or enter numbers from 0 to 255. Changes appear while you drag. Apply saves both the color and the theme. You can try Classic green and return to the visualizer in the same picker. Your previous color stays available.

The background targets 30 frames per second. It stays visible as you switch pages and pauses in hidden or minimized windows. Windows composites the animation inside each tool window, so the theme picker and other dialogs stay accessible. The program leaves the map, artwork, buttons and input fields live. The converter reuses the loaded ROM for asset previews and reads a fresh copy for a build.

Keep `DoomSNESAero.dll` beside both executables for the full-window effect. If that helper or Windows composition is unavailable, the banner and theme preview still animate. The visualizer works without audio or PreviewEngine.

Mac OS 9 Platinum uses a gray beveled interface, striped active title bars and classic left-side close control. Mac OS X Aqua follows the early OS X design with pinstripes, rounded buttons, blue progress fills and red/yellow/green window controls on the left. Both are original-drawn Windows application themes. They do not make these Windows binaries run on a Mac.

Window close/minimize/maximize actions still follow the Windows application lifecycle. An appearance switch should retain the current document and settings. If a dialog is too small at your display scale, restore or enlarge the window and report the exact theme, scaling and screenshot; theme artwork must not make an important input unreadable.

### Native source-based authoring tools

These additions target the verified retail engine layout. A relocated source-built engine or an unrecognized code signature can prevent a setting from being applied. Save a shared `.sntproj` project to retain staged changes across both tools. Some features may not fit the complete original campaign, even when they fit a smaller custom campaign.

- **Automap zoom** is under Engine > Automap > Display and behavior > Zoom. Starting zoom, Minimum zoom and Maximum zoom are percentages of the native scale of 8192 (100%). The supported range is 3.125% to 399.988%. Changing a limit adjusts the starting value to keep it valid. Starting and minimum zoom reuse existing bytes. A custom maximum reserves 144 bytes in bank 5F. Resetting that maximum retains the reusable helper.
- **Interaction distance** is under Engine > Player > Starting conditions > Startup and respawn > Interaction. Use / operate reach accepts 1 to 63 native map units. The original value is 48. This changes interaction range independently of collision bounds. Front-side checks, native line-list limits and Use text triggers stay intact.
- **Fixed scenery animation** is under Engine > Objects > Enemies and actors > Scenery and barrels. Select an unconverted object and click Fixed animation. Choose 1, 2 or 4 consecutive frames and the first sprite ID. Every frame must exist within IDs 0 to 255. The preview uses the shared native animation period. This changes the fixed object's image sequence without using a movable slot. Imported artwork still takes ROM space.
- **Actor transitions** are under Engine > Objects > Enemies and actors > Additional actors. Add or select an actor or an enemy copy. Open Frames > State transitions. Pick a node to change its next timed living pose or select a frame and set a hold of 1 to 127 ticks. Timed loops are supported. Death cleanup and attack callback order are protected. Apply stages the changes. Cancel discards the dialog edits.

### Lighting and shading lookup

In DoomSNESconv, load a compatible Doom SNES ROM and open Engine > Environment > Lighting and shading lookup. The editor appears on the page. Enlarge opens the same settings in a bigger window. The separate Lighting page controls light changes over time.

1. Choose a darkness row and a wall or sprite. The left preview shows the artwork, including any replacement you have staged. The right preview shows that artwork with the selected lookup row applied.
2. Click a pixel in either preview or select one of the 256 grid cells. Both images select the original color index. You can also use the arrow keys to move around the grid and press Enter to edit the destination.
3. Set the destination palette index from 0 to 255. The shaded preview updates immediately. Reset cell restores that one entry from the loaded ROM. Changes stay staged when you switch tabs or close the enlarged view.
4. To change the regular darkness rows together, choose Loaded ROM shadows, Full bright, Stronger shadows or Softer shadows and click Apply preset. These presets leave the two special rows alone. Open and Save transfer all 34 rows as a JSON preset, including the special rows.

The table uses 8,704 existing ROM bytes. Its entries control world shading. Screen palettes and tint effects have separate settings.

### Flying in DoomSNESed

Open the 3D view with F3. With the default Ultimate Doom Builder controls, point the mouse up and hold E to climb. Point down and hold E to descend. D flies backward. S and F strafe at the current height. Page Up and Page Down move straight up or down. Shift speeds up forward, backward and sideways movement. Looking around by itself keeps the camera in place. Press Tab to release or recapture the mouse.

View > Editor controls also offers Ultimate Doom Builder (WASD), where W flies forward and S flies backward. With Original DoomSNESed, hold the right mouse button to look, use W and S for flight, and use Q and E for height. This only moves the editor camera. It leaves the player start and exported gameplay unchanged.

### Inspecting maps in DoomSNESed

Open a map and press **F8** or choose **View > Map inspection**. Select a test in the right pane. **Fit test** frames the current selection. The mouse wheel zooms and a middle-button drag pans. Double-click a result or choose **Edit selected** to return to the relevant object or line. Press F8 or Esc to close inspection.

- **Monster sight**. Left-click the observer and right-click the target. You can also use From and To. The panel shows the sector pair and the REJECT bit. A set bit blocks sight immediately. An allowed pair can still be blocked by walls, steps and ceiling heights. Inspect the crossing list and try Preview doors open.
- **Blast cover**. Click to place an impact. Hold Shift to avoid snapping to objects. Choose Rocket / barrel for native square ranges, BFG secondary for its separate cover test, or Test radius for a fixed range. Select a result to see the line that shields it. In the original engine the rocket or barrel range can differ by target slot. The two outlines show the smallest and largest ranges. The SNES BFG secondary blast has no distance cutoff and skips Player 1.
- **Collision grid**. Choose an actor. Left-click the start and right-click the destination. The overlay displays the BLOCKMAP cells and lines tested for this route. Red marks forward blockers. Gold shows reverse-only blockers. Check wall clearance against actor size and compare both directions on stairs and ledges.
- **Spawns and capacity**. Select Easy, Medium or Hard and a practice rule. Inspect Player 1, shuffle markers and skipped objects. The filter can show all objects, loaded objects, multiplayer extras, over-capacity entries or objects inactive at this skill. A marker with D is usable. X indicates a skipped or blocked entry.

Inspection reads the current map. It uses the original REJECT and BLOCKMAP where available and rebuilds them for edited geometry. Inspection controls leave your project unchanged. The overlays estimate starting conditions. Movement, sliding, changing doors and live monster decisions can change what happens during play. Use F5 to check the map and F9 to play it.

### Editor action links, rehearsal and scene budgets

In DoomSNESed, View > Trigger-to-sector links draws arrows from triggers to their native targets. Alt+click an arrow to select its trigger. View > Inspect action links lists targets and warnings, with buttons to select the trigger or all target sectors. Manual doors target the back sector. Tagged motion follows the compiler's lists. Stairs follow the native adjacency chain. Donuts include the compiler's extra sector. Light and teleport tag 0 matching is preserved. The inspector reports missing targets, ignored manual-door tags and missing teleport destinations.

Select a linedef and choose View > Rehearse selected linedef action. A separate 3D view uses a copy of the edited map for doors, lifts, moving floors, stairs, crushers, light changes and teleport destinations. The panel shows activation, phase and elapsed time. Pause freezes rehearsal. Reset starts a fresh copy. Teleport rehearsal offers Follow destination. The rehearsal uses native integer frame-rate compensation and staged environmental settings. It omits actor obstruction, damage, AI, sounds and inventory checks. Closing it leaves saved geometry and undo history untouched.

View > 3D scene-budget overlay displays estimates and observed peaks as you move. View > Scene budgets and sampled peaks measures the current camera or scans valid sector centers at eight headings and offers a text report. Closing the scan cancels further sampling. The tool reads sprite, task, platform and toggle capacities from the loaded ROM. Segment and floor or ceiling capacities come from mapped RAM pool sizes and record lengths. The retail pools contain 168 records of 62 bytes and 40 records of 86 bytes respectively. Unknown mappings are marked unavailable.

The visibility estimates use sampled portal rays. Segment candidates include native compiler splits on visible lines. Plane candidates include both sides of visible sectors. This can overestimate draws, while narrow openings and unsampled positions can hide peaks. Potential tasks, platforms and switch resets describe possible simultaneous map activity. Use warnings to identify areas to test in the game.

### PAL source inventory (inspection only)

The local DoomFX tree has17 explicit `usePAL` references across9 files. The corresponding files in `ArchiveBKUP/HD/source` have identical normalized text;their line endings differ. These references form six areas,not17 independent user options. The master switch in this source snapshot is0. This inspection adds no PAL conversion or region toggle to the tools.

| Area | Source locations | What PAL changes |
| --- | --- | --- |
| Master build switch | `rage.i:36` | `usePAL equ0`;1 selects PAL conditional assembly. |
| Gameplay tick compensation | `rlirq.a:759`;`rlmain.a:87,232` | Adds a fractional counter to the per-frame gameplay count,with resets on initial play and unpause. The accumulator uses the high byte of `(60-50)*65536/50`,namely51,so it periodically adds a logical tick to approximate60 ticks on50 physical frames. |
| CPU RAM and variable initialization | `rlram1.a:42,177,183`;`vars.a:64` | Allocates `VBlankCountF` only in PAL and moves `_TitleCount` outside the normal `VarsEnd` range;the ordinary variable initializer clears `_TitleCount` only for non-PAL. This changes symbol addresses and reset behavior. |
| Startup,title and game-over credits | `rage.a:30,241`;`title.a:42,121,128` | Initializes PAL title sequencing,adds two game-over credit displays,omits the non-PAL title-count increment,and changes timeout/button-wait handling according to `_TitleCount`. The source uses360- and600-frame waits;these must not be described as exact real seconds without checking the video rate. |
| Music-driver command handshake | `musicdrv.a:424,427` | Changes the quick command's CPU timeout counter from40 to100. This is a communication timeout,not a replacement music tempo or sample-rate table. |
| Legal-screen wait (disabled source block) | `legal.a:77,80` | Contains non-PAL59 versus PAL179 wait counts,but the enclosing `ifn0` block is disabled in this source snapshot. It is not proof of an active PAL startup delay. |

Important follow-up before any PAL implementation: the same IRQ path still increments `VBlankTotal` once and uses a60-count level timer outside the PAL fractional-counter block. Other native timers and tool-generated HUD/music/preview code also contain60-based assumptions. A PAL implementation would need a separate timing and RAM-layout validation,not a header-byte-only patch. The recovered `usePAL` branches do not provide a software selector for the physical console's video hardware. Neighboring `useOCEAN` and `useIMAGINEER` switches identify distribution variants;they are separate from `usePAL`. No claim is made here that a USA ROM has already been converted or tested as a PAL retail ROM.

### Rollback for the visualizer and engine expansion

The build's `ROLLBACK-LOCATION.txt` records the verified pre-change archive and its SHA256. Close both tools before restoring. The archive contains the previous managed build under `build/`, plus the previous editor source and documentation. Extract the previous `build/` files back into this project's build folder to roll back the runnable tools; restore source/docs only when intentionally rolling back development too. Keep the archive until you are satisfied with the new build. Distributable bundles are not replaced by ordinary build updates.

The original fast build before the visualizer was first added is preserved separately at `rollbacks/FAST-UI-BEFORE-VISUALIZER.zip`. Keep this archive during evidence cleanup. It contains runnable files at the archive root; close both tools and restore those files into `build` if you want to return to the pre-visualizer build. It is separate from the current optimization rollback.

### Compact PreviewEngine

Choose **Play preview** in DoomSNESconv or press **F9** in DoomSNESed. A 2 MiB image uses the included PreviewEngine. Keep the preview-runtime folder with both applications. For a 4 MiB image, select a Super FX emulator when prompted. Mesen is recommended. This choice lasts for the session. Building a ROM never starts the emulator.

New 4 MiB exports open directly in compatible emulators. For older expanded ROMs with the original cartridge header, Play preview checks the engine and creates a temporary FX3 copy as needed. Your original stays intact. The tools remove the temporary copy after the emulator closes. Timing in expanded mode can differ from original hardware.

Recording a demo always uses the private PreviewEngine session because it captures the native controller polls. The regular preview shortcut and the recorder run separately.

In DoomSNESed, F6 saves the active preview patch. Keep the exact source ROM that matches any .dse patch. A patch with engine changes may need the matching compiled SFC or a private temporary copy reconstructed after validation. If validation fails, choose the correct original or rebuild the project. Preview snapshots are specific to their runtime version. Keep a project file for editing.

Keyboard gameplay works without a controller. Connecting a supported controller automatically gives it the gameplay controls; disconnecting returns to keyboard input and releases held controller buttons. Keyboard window/system shortcuts remain separate. This automatic selection does not change the SNES button assignments encoded in your ROM.

Default SNES-button keyboard bindings are: arrow keys for the D-pad; A for Y/fire, Z for B/run, X for A/use, S for X/weapon cycling, C/V for L/R strafing, Enter for Start/pause, and Right Shift for Select/automap. A ROM with remapped SNES actions can change those action meanings. The preview creates keybinds.ini beside itself when absent; edit its SNES-button bindings and restart the preview to customize the keyboard. Existing user bindings are retained.

The smaller runtime still has an audio renderer and native game state. Test ROM gameplay and transitions even when a lightweight editing simulation looks correct. The executable's size reduction is not extra ROM space for your mod. A disabled feature in the PC preview does not remove that feature's data from the SFC.

## Documentation on GitHub

The Markdown manual is suitable for GitHub's rendered file view. Its headings provide an automatic Outline, and the Contents links provide direct chapter navigation. Keep relative links beside the manual when copying it into another repository. PDF and Word are provided for offline reading and printing.

docs/index.html is a standalone, responsive reading version generated from the same manual. It can be served as the docs-folder entry point of a GitHub Pages site, without the application or a ROM. Publishing or enabling Pages is a separate repository action; preparing this file does not publish anything to your account.

Useful material from the old feature notes has been integrated into the workflow and reference chapters above. The history folder preserves the original notes and their hashes. Those historical notes can contain superseded paths, experiments and old limitations; use the current manual for present controls and supported behavior.

## Troubleshooting

Allocation failed: read the eligible bank and largest contiguous span, not just total free bytes. Disable unneeded campaign slots explicitly, reduce imports or change features. Re-run Analyze. See the ROM-space warning at the beginning of this manual.

Object capacity exceeded: reduce movable actors or fixed objects in the named map/skill. Converting a barrel or scenery into an actor changes its pool use. An object limit is different from ROM file size.

If a sequence is too large for the SPC, try **Auto convert / fit** at Original quality with **Keep the ending** enabled. Review the note and instrument changes. Audition the result and test transitions to the stock title and intermission music.

Unsupported ROM: keep the original and project. A playable emulator ROM can still use an unmapped engine layout. Read-only PWAD extraction supports selected validated legacy layouts; it does not promise every engine modification can be imported.

Report a problem with the tool version, exact settings, error/report text and reproducible steps. Share only files you are entitled to distribute. Preserve rollback builds until the replacement passes your own testing.

## Licenses and development notes

Keep the bundled licenses and NOTICE with distributions. Exported game assets remain subject to their own licenses. ZDBSP source/attribution, geometry code and native audio/runtime notices are separate from this user manual.

This manual documents the current candidate's verified controls. Development notes and historical release guides are retained separately; planned native combat features are not presented as working controls before their implementation and runtime checks are complete.
