/* Compact PreviewEngine entry point. Preserve the tools gate, ROM checks,
 * native timing, patched cartridge bootstrap and the desktop input/recording
 * path. The ROM owns the renderer, mirror orientation, actors, HUD and rules. */
#include "host_main.h"
#include "common_rtl.h"
#include "game_rtl.h"
#include "beam_frame_driver.h"
#include "doom_editor.h"
#include "doom_native_mouse.h"
#include "doom_ppu_state.h"
#include "doom_rotations.h"
#include "snes/snes.h"
#include "snesrecomp_rom_identity.h"
#include <string.h>

extern int PreviewEngineAuthorize(int argc, char **argv);

/* Interface points shared with the full game's renderer. A native mirror
 * cartridge already compensates the mouse, so never reverse a second time. */
bool DoomRendererMirrorControls(void) { return false; }
void DoomRotationsNativeOverrides(const uint8_t *base, const uint8_t *edited) {
    (void)base; (void)edited;
}

void GameRunOneFrame(void) { snes_beam_frame_driver_run_frame(); }
void GameDrawPpuFrame(void) {
    /* The desktop fallback can request the pixel renderer on every field.
     * The optimized tile spans and palette cache live in the scanline path. */
    g_snes->ppu->renderFlags |= kPpuRenderFlags_NewRenderer;
    snes_beam_frame_driver_draw_ppu_frame();
}
void GameSessionReset(void) {
    snes_beam_frame_driver_reset();
    DoomNativeMouseReset();
}
static void BeforeFrame(void) {
    DoomEditorBeforeFrame();
    DoomNativeMouseBeforeFrame();
}
static void Shutdown(void) {
    DoomNativeMouseReset();
    DoomEditorShutdown();
}

/* The host can still resume its own snapshots. Keep the beam, CPU and PPU
 * upload ports, and reject snapshots with a different compositor layout. */
static const uint8_t state_id[8]={'D','S','T','P','R','V',1,0};
static bool Preflight(const void *p, size_t n) {
    return n >= sizeof(state_id) &&
        !memcmp((const uint8_t *)p+n-sizeof(state_id),state_id,sizeof(state_id));
}
static void Save(SaveLoadInfo *sli) {
    uint8_t id[sizeof(state_id)];
    snes_beam_frame_driver_save_state(sli);
    RtlSaveExecutionState(sli);
    if (!DoomPpuSaveLoadAccess(g_snes->ppu,sli)) RtlStateStreamFail(sli);
    memcpy(id,state_id,sizeof(id));
    sli->func(sli,id,sizeof(id));
}
static void Load(SaveLoadInfo *sli, uint32_t version) {
    (void)version;
    bool valid=snes_beam_frame_driver_load_state(sli);
    valid=RtlLoadExecutionState(sli) && valid;
    valid=DoomPpuSaveLoadAccess(g_snes->ppu,sli) && valid;
    uint8_t id[sizeof(state_id)]={0};
    sli->func(sli,id,sizeof(id));
    if (!valid || memcmp(id,state_id,sizeof(id))) RtlStateStreamFail(sli);
}
static void Loaded(uint32_t version) {
    (void)version;
    RtlApplyExecutionState();
}
const RtlGameInfo kGameInfo={
    .title="doom", .run_frame=GameRunOneFrame, .draw_ppu_frame=GameDrawPpuFrame,
    .save_name_prefix="preview", .session_reset=GameSessionReset,
    .snapshot_preflight=Preflight, .state_save_extra=Save,
    .state_load_extra=Load, .on_state_loaded=Loaded
};

#undef main
int main(int argc, char **argv) {
    int access=PreviewEngineAuthorize(argc,argv);
    if (access>=0) return access;
#ifndef _WIN32
    /* The desktop host resolves keybinds.ini relative to argv[0]. The tool
     * supplies a writable session directory. Keep signed bundles immutable. */
    if (argc>0) argv[0]="PreviewEngine";
#endif
    if (!DoomEditorConfigure(&argc,argv)) return 2;
    SnesDesktopHostGame host={
        .display_name="PreviewEngine", .window_title="PreviewEngine",
        .region=SNESRECOMP_ROM_REGION, .rom_file=SNESRECOMP_ROM_FILE,
        .expected_sha256_hex=SNESRECOMP_ROM_EXPECTED_SHA256,
        .expected_crc32_hex=SNESRECOMP_ROM_EXPECTED_CRC32,
        .game_id=SNESRECOMP_ROM_GAME_ID, .build_version="tools-preview",
        .game_info=&kGameInfo, .num_players=1, .sram_path="saves/save.srm",
        .on_reset=DoomNativeMouseReset, .on_rom_loaded=DoomEditorRomLoaded,
        .before_run_frame=BeforeFrame, .on_shutdown=Shutdown,
        .input_event=DoomNativeMouseEvent, .input_suspended=DoomNativeMouseSuspended
    };
    if (DoomEditorModifiedSha()) {
        host.expected_sha256_hex=DoomEditorModifiedSha();
        host.expected_crc32_hex=DoomEditorModifiedCrc();
    }
    return snesrecomp_desktop_main(&host,argc,argv);
}
