/* Host-owned DoomFX controller recording. No guest memory is modified.
 * One call per native ConvertJOY entry, never per presentation frame.
 * Format follows rlplayer.a RECORDDEMO: LE16 poll count, LE16 JOY word.
 */
#ifndef DOOM_TOOLS_DEMO_RECORD_H
#define DOOM_TOOLS_DEMO_RECORD_H
#include <stdint.h>
#include <string.h>

enum { TOOLS_DEMO_BYTES = 4096 };
typedef struct ToolsDemoRecorder {
    uint8_t bytes[TOOLS_DEMO_BYTES];
    unsigned size;
    uint64_t polls;
    uint16_t map;
    int started, stopped;
    const char *reason;
} ToolsDemoRecorder;

static uint16_t tools_demo_word(const uint8_t *p) {
    return (uint16_t)(p[0] | ((uint16_t)p[1] << 8));
}
static void tools_demo_put(uint8_t *p, uint16_t value) {
    p[0] = (uint8_t)value; p[1] = (uint8_t)(value >> 8);
}
static void tools_demo_stop(ToolsDemoRecorder *r, const char *reason) {
    if (!r->stopped) { r->stopped = 1; r->reason = reason; }
}
static void tools_demo_poll(ToolsDemoRecorder *r, uint16_t buttons,
                            uint16_t device, uint16_t map, uint16_t health,
                            uint16_t exit_level) {
    if (r->stopped) return;
    if (device & 255) { tools_demo_stop(r, "mouse input is not a controller recording"); return; }
    /* Slot IDs span three nine-map episodes. DoomSNESconv validates which
     * of the 27 entries are present before launching this private image. */
    if (map >= 27) { tools_demo_stop(r, "unsupported campaign map"); return; }
    if (r->started && map != r->map) { tools_demo_stop(r, "map changed"); return; }
    if (buttons & 0x3000) { tools_demo_stop(r, "Start or Select pressed"); return; }
    if (exit_level) { tools_demo_stop(r, "level ended"); return; }
    if (r->started && (!health || (health & 0x8000))) {
        tools_demo_stop(r, "player died"); return;
    }
    buttons &= 0xfff0;
    if (!r->started) { r->started = 1; r->map = map; }
    if (r->size) {
        uint8_t *last = r->bytes + r->size - 4;
        uint16_t count = tools_demo_word(last);
        if (tools_demo_word(last + 2) == buttons && count < 65535) {
            tools_demo_put(last, (uint16_t)(count + 1)); r->polls++; return;
        }
    }
    if (r->size == TOOLS_DEMO_BYTES) {
        tools_demo_stop(r, "4096-byte recording limit reached"); return;
    }
    tools_demo_put(r->bytes + r->size, 1);
    tools_demo_put(r->bytes + r->size + 2, buttons);
    r->size += 4; r->polls++;
}
#endif
