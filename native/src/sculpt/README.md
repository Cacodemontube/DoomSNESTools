# Sculptured visual intro source

This is a ca65/65816 port of the original DoomFX `sculpt.a` visual sequence,
using the original Sculptured Software logo artwork. Original engine source
credit belongs to Randal Linden / Sculptured Software. See the repository's
[DoomFX source license](../../../editor/DoomSNESed/licenses/DoomFX-GPL-3.0.txt).

The source retains the bitmap construction, VRAM readback, DMA transfers,
window/HDMA light sweep, red slash and fades. Conditional branches use equivalent
inverse-branch/JMP pairs; assembler width directives and REP/SEP transitions are
explicit. The optional original sound-driver calls are excluded. This is a
visual intro, without that separate logo sound.

Normal tool builds embed the checked-in code, artwork and relocation descriptor
under `editor/DoomSNESed/assets`; they need no ROM, external source archive or
assembler. To verify those assets from this independent source directory:

```
python native/src/sculpt/rebuild.py --ca65 PATH/ca65 --ld65 PATH/ld65 --check
```

The script uses the source assembler and linker from [cc65](https://cc65.github.io/).
The original compressed artwork is extracted from the checked-in art payload
into a temporary build directory. No installation, system PATH changes or
in-memory compilation are used. The resulting 1,788-byte visual program,
3,770-byte art payload and 102 relocations must match the embedded data.

`sculpt.cfg` assigns independent reference addresses to code and artwork.
The tool relocates the program to native CPU bank 5F; artwork can occupy another
native ROM bank. Both allocations and the startup hook are regenerated together.
The startup wrapper keeps the original Williams initializer before optionally
calling the Sculptured sequence. Its WRAM scratch is used before the normal
engine/HUD/controller/mouse helpers are loaded.

Changing program layout or embedded content also requires updating the owned
allocation version/migration rules and the corresponding native tests, so
previously exported ROMs remain readable.
