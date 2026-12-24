# DoomSNESTools v1.0

[Download DoomSNESTools v1.0](https://github.com/Cacodemontube/DoomSNESTools/releases/tag/v1.0) for Windows x64 or x86, Linux x64, or macOS on Apple Silicon or Intel. Extract the full archive and follow the included START-HERE instructions.

[Build instructions](scripts/release/BUILD.md) are available for all five targets.

- **DoomSNESconv:** convert Doom 1 PWAD levels and edit supported engine settings, graphics, sprites, text, music and sound.
- **DoomSNESed:** edit native levels, objects, linedefs, sectors and surfaces.

Supply your own 1995 Doom SNES USA ROM. The tools can reopen compatible edits that retain its supported engine layout. No game ROM, PC IWAD or soundbank is bundled. Music and sound conversion use the local native audio library. Use **Play preview** inside either tool or test the compiled ROM in a compatible SNES emulator or on compatible hardware.

## Fitting Doom 1 PWADs

1. Open a clean 1995 Doom SNES USA ROM and choose a PWAD in **DoomSNESconv**. In **Maps**, check levels individually or use **Episode...** for a batch. Original E1M1 through E3M9 positions are kept by default. Use **Arrange maps...** to move or swap levels, inspect exits, or play M9 in sequence. **Map Names** lets you override imported titles for the automap and XBAND.
2. Open **Map advice...** to compare Simple and Enhanced at 2 MiB and 4 MiB. Check one map, the checked set or the entire PWAD. Review the reasons, likely trouble spots and proposed omissions. Save a text report if useful. Nothing is applied.
3. Choose **Simple optimization** to keep the base Doom FX renderer. Crowded views can glitch or crash. **Enhanced optimization** enables drawing protection, smaller redraw sections and distant wall scaling where applicable. These change the output ROM and can slow busy scenes. Both methods can simplify the maps. The Doom FX source is untouched.
4. Use **Compare sizes** with your current ROM fixes. Choose **Use 2 MiB** or **Use 4 MiB** to apply a plan. **Undo optimization** restores the previous settings and map selection.
5. For finer control, open **Manual settings**. You can limit reductions to objects or geometry. Optional fixes start off. Under **Optimization > ROM fixes**, choose individual changes and use **Fit with my fixes**. Clear **Use my fixes when fitting from this tab** to let **Use recommendations** choose individual fixes. The two Maps presets always use their own settings. **Analyze selection** verifies your current setup without exporting.
6. Save to a fresh name with **Build ROM**. Review the report for any omissions, substitutions and **FIT** entries. Play through every route, key, door and exit. Open the **.sned** in DoomSNESed to inspect the final geometry.

If a low outdoor ledge shows three copies of a wall or the sky, open the older Enhanced SFC in DoomSNESconv, leave PWAD empty, keep its ROM size and choose **Build ROM** with a new filename. The tools recognize the earlier drawing protection and correct how it draws the sky. Fresh Enhanced conversions include this correction.

After optimization, select a map and open **View risks...**. Check **Open doors** and **All openings**, then use **Openings...** to test a specific door or moving sector group. In DoomSNESed, choose **View > View risks...** to visit a marked angle in 3D. A clean-base PWAD project also lets you choose a drawing mode here and select **Apply to project**. A crowded view can freeze an unprotected renderer. Optional drawing limits and smaller redraw sections protect against known overflows. Extreme views can still slow down or hide distant detail. Preview changes to steps, strips and shelves before applying them.

With substitutions enabled, the converter can skip unused sectors, clear inactive switches and reconnect tag-zero teleporters. It checks for a single-player destination on each skill. Review the report for the affected linedefs and any reductions to enemies or pickups. **Shared matching sectors** means separate areas with identical static properties can reuse one record.

**2 MiB** is the default. Best-fit batches on the original USA ROM can share the 22 original map allocations across up to 27 map positions. When space runs out, the optimizer compares combinations across episodes. For less simplification, clear **Fit more maps in 2 MiB** under **Optimization > ROM space** and optimize again. **4 MiB** writes a 4,194,304-byte Super FX ROM for compatible emulators. Mesen is recommended. Both sizes have the same per-level RAM limits. Keep the original PWAD and read the [manual](docs/DoomSNESTools-Manual.md) for conversion details and command-line options.

**Music** lists the playable destinations, including E1M6, E2M2, E2M5, E2M7 and E3M5 when filled. Pick a slot to play its ROM song or replace it with a MIDI, MUS or RMI file. Imported replacements follow their source maps when rearranged. Reopening a built ROM also lists its playable slots.

For longer MIDI, MUS and RMI scores, open **Music > Convert / Edit** and try **Auto convert / fit** with **Original** sample quality. **Keep the ending** can simplify dense passages to preserve duration. Check the report for omitted notes or smaller instrument matches. You can turn off instrument substitutions or keep your current assignments.

For older shared projects with an embedded PWAD, open the **.sntproj**, review **Arrange maps...**, then save a new project and ROM. The tools retain native map edits and repair exposed blank wall surfaces with similar materials. The report describes the substitutions. A compiled ROM alone may lack the source markers required to recover a previous arrangement.

## Intro, demos and campaign previews

- In **DoomSNESconv > Engine > Screens and menus > Difficulties and episodes**, enable **Customize New Game**. Check the choices to show or use **Only** for a single difficulty or episode. Empty episodes disappear automatically. Click a preview to test the skull. In the compiled ROM, press **Start** during play and select **New Game**.
- **Continuous campaign** on that same page skips episode selection. Choose a difficulty at startup to begin on the first included map. Every difficulty can reach the end. Health, armor, weapons and ammo carry across episode boundaries. Keys reset per map. XBAND practice and demos keep their own startup flow.
- In **DoomSNESconv > Engine > Screens and menus > Title screen > Startup**, enable **Sculptured Software logo sound** for the original intro effect.
- In **Demo playback**, choose a level and record gameplay. The list shows each clip's ROM cost. Enable playback and choose a shuffled round or list order. Save a shared project to keep your recording names.
- Only selected campaign levels are compiled. Excluded levels use empty map entries. DoomSNESed also hides recognized placeholder rooms from older builds.
- **Play preview** and **F9** use the bundled PreviewEngine for 2 MiB games. Open a saved 4 MiB ROM directly in a compatible emulator, or choose one when starting an expanded preview. Mesen is recommended. Demo recording uses the bundled runtime.

See the [DoomFX source comparison](docs/Reality-Engine-Candidates.md#additional-source-based-possibilities) for more features the engine could support.

## Controls, XBAND and map inspection

- In **DoomSNESconv > Engine > Controls > Controller buttons**, enable **L + R + Up / Down weapon cycling**. Hold both shoulders, then tap Up or Down to cycle through owned weapons without turning. Use C + V with the arrows in PreviewEngine.
- In **Engine > Screens and menus > XBAND practice**, enable **XBAND level select** for the post-title Mode 7 list and intermission music. Move with Up and Down. Confirm with Start or a face button. Turn off **Timer and roulette** to wait indefinitely.
- In **DoomSNESed**, press **F8** for monster sight, blast cover, collision cells or spawn capacity. Double-click a result to select its object or line.
- See the [Reality Engine feature notes](docs/Reality-Engine-Candidates.md) for distance sounds, melee reach, ammo costs, shuffled starts and the map inspection controls.

## Manual

Use the [user manual](docs/DoomSNESTools-Manual.md), also available as [PDF](docs/DoomSNESTools-Manual.pdf) and [Word](docs/DoomSNESTools-Manual.docx). The expanded reference integrates useful workflows from the archived feature guides. The Markdown renders directly on GitHub with chapter links and Outline navigation. A standalone HTML reader is generated as `docs/index.html`, ready to serve from a GitHub Pages docs folder; creating it does not publish or enable a website. All formats share the same source. Check the build date in TOOLS-VERSION.txt if a setting is missing from an older download.

**ROM space:** the base ROM may lack room for an individual feature or a combination of modifications. Custom single-level or multi-level campaigns can free space depending on their maps and assets. Analyze checks the exact build; custom maps do not guarantee that all combinations fit. Contiguous bank space, SPC RAM and object limits also apply.

Extract an entire binary bundle before running either application. Keep its libraries, editor-data, tools, licenses and preview-runtime together. Preserve your original ROM and saved project when testing changes.

## Source and build

Windows x64 builds use .NET Framework 4.x, CMake, Ninja and MinGW-w64. The optional Aero glass helper additionally uses MSVC and a Windows SDK. On a machine where PowerShell scripts are permitted by its normal policy, run `./build.ps1`; intermediate native files go to build-native and applications to build. Do not disable Defender or change security policy to run a blocked command.

- editor/DoomSNESed: shared C# applications and vendored geometry.
- native: independently maintained audio sources, provenance and bundled dependencies.
- scripts: native compilation, packaging and manual rendering.
- tests: regression sources; some fixtures require the user's own ROM/media and are not distributed.
- docs: current manual plus historical reference and exact archived guides.
- licenses: component licenses and original attribution.

Run `python scripts/render_manual.py` to regenerate PDF, DOCX and the HTML reader with Python's standard library. The historical notes are preserved for reference and may describe obsolete behavior. Use the current manual for instructions. Binary packaging omits source by default; `-IncludeSource` explicitly requests a developer snapshot.

## Releases and testing

Existing published downloads are on the [GitHub releases page](https://github.com/Cacodemontube/DoomSNESTools/releases). Local build/dist folders are separate from published releases. No source or binary is uploaded merely by building locally.

Test exported ROMs before sharing them. Automated emulator/runtime checks do not replace physical hardware testing. Retain the supplied licenses and notices with any redistribution.

## Licenses and attribution

Existing component licenses are retained. Read LICENSE, editor/DoomSNESed/NOTICE.txt and licenses. These include GPL notices for DoomFX/geometry-derived material and SNESRecomp's PolyForm Noncommercial license and third-party attribution. Technical independence does not change those terms.
