/* Included only by the tools-only desktop host. Existing interpreter hooks
 * capture native input polls without altering guest CPU/RAM or game timing. */
#ifndef DOOM_TOOLS_DEMO_CAPTURE_H
#define DOOM_TOOLS_DEMO_CAPTURE_H
#include "tools_demo_record.h"
#include "snes/interp_bridge.h"

static ToolsDemoRecorder tools_demo_recording;
static char tools_demo_output[4096];

static void ToolsDemoCaptureHook(CpuState *cpu, uint32_t pc) {
    ToolsDemoRecorder *r = &tools_demo_recording;
    const uint8_t *ram = cpu->ram;
    if (r->stopped) return;
    if (pc == 0x7e203c) {
        if (r->started) tools_demo_stop(r, "game restarted");
        return;
    }
    if (pc == 0x7e210b) {
        if (r->started && tools_demo_word(ram+0x716)) tools_demo_stop(r, "level ended");
        return;
    }
    if (pc != 0x7e291a) return;
    /* After the native LDA/AND prefix. Owned demo playback jumps here after
     * installing its JOY word too, allowing an independent replay audit. */
    static const uint8_t continuation[] = {0xd0};
    if (memcmp(ram+0x291a,continuation,sizeof continuation)) {
        tools_demo_stop(r, "unsupported controller converter");
        return;
    }
    if (tools_demo_word(ram+0x7f08)==0xd39a && tools_demo_word(ram+0x7f06)>=2) {
        tools_demo_stop(r,"native playback finished"); return;
    }
    tools_demo_poll(r,tools_demo_word(ram+0x6b1),tools_demo_word(ram+0x6b3),
                    tools_demo_word(ram+0x6d1),tools_demo_word(ram+0x700),
                    tools_demo_word(ram+0x716));
}

static void ToolsDemoCaptureFinish(void) {
    if (!tools_demo_output[0]) return;
    ToolsDemoRecorder *r = &tools_demo_recording;
    if (!r->stopped) tools_demo_stop(r, "preview closed");
    char temporary[4200], report[4200];
    snprintf(temporary,sizeof temporary,"%s.partial",tools_demo_output);
    snprintf(report,sizeof report,"%s.txt",tools_demo_output);
    if (r->size) {
        FILE *f = fopen(temporary,"wb");
        int okay = 0;
        if (f) { okay = fwrite(r->bytes,1,r->size,f)==r->size; if (fclose(f)) okay=0; }
        if (!okay || rename(temporary,tools_demo_output)) {
            fprintf(stderr,"[tools-demo] could not save recording\n");
            remove(temporary); return;
        }
    }
    FILE *f = fopen(report,"wb");
    if (f) {
        fprintf(f,"DoomFX native controller recording\nMap=%u\nPolls=%llu\nBytes=%u\nStop=%s\n",
                (unsigned)r->map,(unsigned long long)r->polls,r->size,r->reason);
        fclose(f);
    }
    fprintf(stderr,"[tools-demo] %u bytes, %llu native polls: %s\n",r->size,
            (unsigned long long)r->polls,r->reason);
}

static void ToolsDemoCaptureInit(void) {
    const char *path = getenv("DOOM_TOOLS_RECORD_DEMO");
    if (!path || !path[0]) return;
    if (strlen(path) >= sizeof tools_demo_output) {
        fprintf(stderr,"[tools-demo] recording path is too long\n"); return;
    }
    FILE *existing = fopen(path,"rb");
    if (existing) { fclose(existing); fprintf(stderr,"[tools-demo] refusing to replace existing recording\n"); return; }
    snprintf(tools_demo_output,sizeof tools_demo_output,"%s",path);
    if (!interp_bridge_add_pre_opcode_hook(0x7e291a,ToolsDemoCaptureHook) ||
        !interp_bridge_add_pre_opcode_hook(0x7e210b,ToolsDemoCaptureHook) ||
        !interp_bridge_add_pre_opcode_hook(0x7e203c,ToolsDemoCaptureHook)) {
        tools_demo_stop(&tools_demo_recording,"input hook capacity exceeded");
    }
    atexit(ToolsDemoCaptureFinish);
}
#endif
