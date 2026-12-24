/* Audio services for the portable Mono build. SPC emulation is unchanged.
 * The stream copies submitted buffers, so no pinned managed references
 * or callbacks into the GC are needed on the audio thread. */
#include <SDL3/SDL.h>
#include <pthread.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <dlfcn.h>
#include <unistd.h>

static pthread_once_t audio_once = PTHREAD_ONCE_INIT;
static int audio_ok;
static void init_device(void) { audio_ok = SDL_InitSubSystem(SDL_INIT_AUDIO); }
static SDL_AudioStream *open_device(SDL_AudioSpec *spec) {
    pthread_once(&audio_once, init_device);
    if (!audio_ok) return NULL;
    return SDL_OpenAudioDeviceStream(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, spec, NULL, NULL);
}

typedef struct {
    void *data;
    uint32_t bytes,recorded;
    uintptr_t end;
    uint32_t flags, loops;
    void *next;
    uintptr_t reserved;
} Buffer;
typedef struct { SDL_AudioStream *stream; uint64_t bytes; } Output;
static uint64_t played(Output *out) {
    int queued = SDL_GetAudioStreamQueued(out->stream);
    uint64_t size = __atomic_load_n(&out->bytes,__ATOMIC_ACQUIRE);
    if (queued < 0 || (uint64_t)queued > size) return 0;
    return size - (uint64_t)queued;
}

int waveOutOpen(Output **slot, uint32_t device, void *format, void *callback, void *instance, uint32_t flags) {
    (void)device; (void)format; (void)callback; (void)instance; (void)flags;
    *slot = NULL;
    Output *out = calloc(1,sizeof *out);
    if (!out) return 1;
    SDL_AudioSpec spec = {SDL_AUDIO_S16,2,32000};
    out->stream = open_device(&spec);
    if (!out->stream) { free(out); return 2; }
    *slot=out;
    return 0;
}
int waveOutPrepareHeader(Output *out, Buffer *h, int size) {
    if (!out || !h || size != (int)sizeof *h) return 1;
    h->end=0;
    return 0;
}
int waveOutUnprepareHeader(Output *out, Buffer *h, int size) {
    return waveOutPrepareHeader(out,h,size);
}
int waveOutPause(Output *out) { return !SDL_PauseAudioStreamDevice(out->stream); }
int waveOutRestart(Output *out) { return !SDL_ResumeAudioStreamDevice(out->stream); }
int waveOutReset(Output *out) { return !SDL_ClearAudioStream(out->stream); }
int waveOutWrite(Output *out, Buffer *h, int size) {
    if (!out || !h || sizeof *h != (size_t)size || h->bytes>12800 || !h->bytes) return 1;
    if (!SDL_PutAudioStreamData(out->stream,h->data,(int)h->bytes)) return 2;
    h->end=__atomic_add_fetch(&out->bytes,h->bytes,__ATOMIC_RELEASE);
    return 0;
}
int DoomWavePending(Output *out, Buffer *h) {
    if (SDL_GetAudioStreamQueued(out->stream)<0) return -1;
    return played(out) < h->end;
}
int DoomWaveFlush(Output *out) { return !SDL_FlushAudioStream(out->stream); }
int waveOutGetPosition(Output *out, uint32_t *p, int size) {
    if (!out || !p || size<8) return 1;
    p[0]=2; p[1]=(uint32_t)(played(out)/4);
    return 0;
}
int waveOutClose(Output *out) {
    if (out) { SDL_DestroyAudioStream(out->stream); free(out); }
    return 0;
}

/* Short WAV effects and the About dialog. The SDL stream owns its
 * playback device. Destroying it waits for the last loop callback. */
typedef struct {
    SDL_AudioStream *stream;
    uint8_t *pcm;
    uint32_t length;
} Sample;
static void SDLCALL loop_sample(void *context, SDL_AudioStream *stream, int add, int requested) {
    Sample *s=context;
    (void)requested;
    while (add>0) {
        if (!SDL_PutAudioStreamData(stream,s->pcm,(int)s->length)) break;
        add-=(int)s->length;
    }
}
void DoomSampleClose(Sample *sample) {
    if (sample) {
        if (sample->stream) SDL_DestroyAudioStream(sample->stream);
        SDL_free(sample->pcm);
        free(sample);
    }
}
Sample *DoomSamplePlay(const uint8_t *wave, int length, int repeat) {
    if (!wave || length<=0) return NULL;
    Sample *s=calloc(1,sizeof *s);
    if (!s) return NULL;
    SDL_AudioSpec spec={0};
    SDL_IOStream *file=SDL_IOFromConstMem(wave,(size_t)length);
    if (!file || !SDL_LoadWAV_IO(file,true,&spec,&s->pcm,&s->length) ||
        !s->length || s->length>0x7fffffffu) goto fail;
    s->stream=open_device(&spec);
    if (!s->stream || !SDL_PutAudioStreamData(s->stream,s->pcm,(int)s->length)) goto fail;
    if (repeat) {
        if (!SDL_SetAudioStreamGetCallback(s->stream,loop_sample,s)) goto fail;
    } else if (!SDL_FlushAudioStream(s->stream)) goto fail;
    if (SDL_ResumeAudioStreamDevice(s->stream)) return s;
fail:
    DoomSampleClose(s);
    return NULL;
}

/* Optional system LAME encoder. The caller commits the temp file only
 * after a successful flush. Paths are UTF-8 on the portable build. */
typedef struct {
    void *library, *encoder;
    FILE *output;
    int (*encode)(void *,short *,int,unsigned char *,int);
    int (*flush)(void *,unsigned char *,int);
    int (*close)(void *);
} Mp3;
void DoomMp3Abort(Mp3 *s) {
    if (!s) return;
    if (s->encoder) s->close(s->encoder);
    if (s->output) fclose(s->output);
    if (s->library) dlclose(s->library);
    free(s);
}
int DoomMp3Open(const char *path,int rate,int bitrate,Mp3 **session) {
    *session=NULL;
    Mp3 *s=calloc(1,sizeof *s);
    if (!s) return -2;
#ifdef __APPLE__
    s->library=dlopen("/opt/local/lib/libmp3lame.dylib",RTLD_NOW);
#else
    s->library=dlopen("libmp3lame.so.0",RTLD_NOW);
#endif
    if (!s->library) { DoomMp3Abort(s); return -1; }
    void *(*init)(void)=dlsym(s->library,"lame_init");
    int (*rate_in)(void *,int)=dlsym(s->library,"lame_set_in_samplerate");
    int (*rate_out)(void *,int)=dlsym(s->library,"lame_set_out_samplerate");
    int (*br)(void *,int)=dlsym(s->library,"lame_set_brate");
    int (*channels)(void *,int)=dlsym(s->library,"lame_set_num_channels");
    int (*params)(void *)=dlsym(s->library,"lame_init_params");
    s->encode=dlsym(s->library,"lame_encode_buffer_interleaved");
    s->flush=dlsym(s->library,"lame_encode_flush");
    s->close=dlsym(s->library,"lame_close");
    if (!init || !rate_in || !rate_out || !br || !channels || !params ||
        !s->encode || !s->flush || !s->close) goto fail;
    s->encoder=init();
    if (!s->encoder || channels(s->encoder,2)<0 || rate_in(s->encoder,rate)<0 ||
        rate_out(s->encoder,rate)<0 || br(s->encoder,bitrate/1000)<0 || params(s->encoder)<0) goto fail;
    // LAME re-reads the initial frame when finalizing its seek table.
    s->output=fopen(path,"w+bx");
    if (!s->output) goto fail;
    *session=s;
    return 0;
fail:
    DoomMp3Abort(s);
    return -2;
}
int DoomMp3Write(Mp3 *s, short *pcm, int frames) {
    if (!s || !pcm || frames<=0 || frames>32000) return -3;
    unsigned char data[48000];
    int n=s->encode(s->encoder,pcm,frames,data,sizeof data);
    return n>=0 && fwrite(data,1,n,s->output)==(size_t)n ? 0 : -3;
}
int DoomMp3Finish(Mp3 *s) {
    if (!s) return -3;
    unsigned char data[8192];
    int n=s->flush(s->encoder,data,sizeof data);
    int ok=n>=0 && fwrite(data,1,n,s->output)==(size_t)n && fflush(s->output)==0;
    void (*tags)(void *,FILE *)=dlsym(s->library,"lame_mp3_tags_fid");
    if (ok && tags) tags(s->encoder,s->output);
    if (ferror(s->output) || fflush(s->output)) ok=0;
    if (fclose(s->output)!=0) ok=0;
    s->output=NULL;
    DoomMp3Abort(s);
    return ok ? 0 : -3;
}

/* Raw MIDI audition. SPC conversion always uses the cartridge's sound
 * bank. The source player uses the OS synthesizer or a local SF2 bank. */
#ifdef __APPLE__
/* These public AudioToolbox C entry points require no Objective-C bridge. */
typedef struct { uint32_t type, subtype, maker, flags, mask; } Description;
typedef struct {
    void *lib,*graph,*synth;
    int (*send)(void *,uint32_t,uint32_t,uint32_t,uint32_t);
    int (*stop)(void *),(*dispose)(void *);
} Midi;
int midiOutShortMsg(Midi *m,uint32_t v) {
    return m->send(m->synth,v&255,(v>>8)&127,(v>>16)&127,0);
}
int midiOutReset(Midi *m) {
    for(unsigned c=0;c<16;c++) midiOutShortMsg(m,0xb0u+c+(120u<<8));
    return 0;
}
int midiOutClose(Midi *m) {
    if(m){
        if(m->graph){m->stop(m->graph);m->dispose(m->graph);}
        if(m->lib)dlclose(m->lib);
        free(m);
    }
    return 0;
}
int midiOutOpen(Midi **out,int id,void *callback,void *instance,int flags){
    (void)id;(void)callback;(void)instance;(void)flags;
    *out=NULL;
    Midi *m=calloc(1,sizeof *m);
    if(!m)return 1;
    m->lib=dlopen("/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox",RTLD_NOW);
    if(!m->lib)goto fail;
    int (*create)(void **)=dlsym(m->lib,"NewAUGraph");
    int (*add)(void *,const Description *,int *)=dlsym(m->lib,"AUGraphAddNode");
    int (*connect)(void *,int,unsigned,int,unsigned)=dlsym(m->lib,"AUGraphConnectNodeInput");
    int (*open)(void *)=dlsym(m->lib,"AUGraphOpen");
    int (*info)(void *,int,Description *,void **)=dlsym(m->lib,"AUGraphNodeInfo");
    int (*init)(void *)=dlsym(m->lib,"AUGraphInitialize");
    int (*start)(void *)=dlsym(m->lib,"AUGraphStart");
    m->stop=dlsym(m->lib,"AUGraphStop");
    m->dispose=dlsym(m->lib,"DisposeAUGraph");
    m->send=dlsym(m->lib,"MusicDeviceMIDIEvent");
    if(!create||!add||!connect||!open||!info||!init||!start||!m->stop||!m->dispose||!m->send)goto fail;
    /* aumu/dls  -> auou/def , Apple manufacturer appl */
    Description synth={0x61756d75,0x646c7320,0x6170706c,0,0};
    Description output={0x61756f75,0x64656620,0x6170706c,0,0};
    int a=0,b=0;
    if(create(&m->graph)||add(m->graph,&synth,&a)||add(m->graph,&output,&b)||
       open(m->graph)||connect(m->graph,a,0,b,0)||info(m->graph,a,NULL,&m->synth)||
       init(m->graph)||start(m->graph))goto fail;
    *out=m;return 0;
fail:
    midiOutClose(m);return 1;
}
#else
typedef struct {
    void *lib,*settings,*synth;
    SDL_AudioStream *stream;
    int (*noteon)(void *,int,int,int),(*noteoff)(void *,int,int);
    int (*cc)(void *,int,int,int),(*program)(void *,int,int),(*bend)(void *,int,int);
    int (*reset)(void *);
    int (*write)(void *,int,void *,int,int,void *,int,int);
    void (*drop_settings)(void *),(*drop_synth)(void *);
} Midi;
static void SDLCALL mix_midi(void *user,SDL_AudioStream *stream,int add,int requested){
    (void)requested;
    Midi *m=user;
    short samples[1024*2];
    while(add>0){
        int frames=add>=4096?1024:(add+3)/4;
        if(m->write(m->synth,frames,samples,0,2,samples,1,2)!=0)break;
        if(!SDL_PutAudioStreamData(stream,samples,frames*4))break;
        add-=frames*4;
    }
}
int midiOutShortMsg(Midi *m,uint32_t v) {
    int c=v&15,k=(v>>8)&127,d=(v>>16)&127;
    switch(v&0xf0){
        case 0x80:m->noteoff(m->synth,c,k);break;
        case 0x90:if (d) m->noteon(m->synth,c,k,d); else m->noteoff(m->synth,c,k);break;
        case 0xb0:m->cc(m->synth,c,k,d);break;
        case 0xc0:m->program(m->synth,c,k);break;
        case 0xe0:m->bend(m->synth,c,k+(d<<7));break;
    }
    return 0;
}
int midiOutReset(Midi *m){return m->reset(m->synth);}
int midiOutClose(Midi *m) {
    if(m){
        if(m->stream)SDL_DestroyAudioStream(m->stream);
        if(m->synth)m->drop_synth(m->synth);
        if(m->settings)m->drop_settings(m->settings);
        if(m->lib)dlclose(m->lib);
        free(m);
    }
    return 0;
}
int midiOutOpen(Midi **out,int id,void *callback,void *instance,int flags){
    (void)id;(void)callback;(void)instance;(void)flags;
    *out=NULL;
    const char *names[]={getenv("DOOMSNESTOOLS_SF2"),"/usr/share/sounds/sf2/default-GM.sf2",
        "/usr/share/sounds/sf2/TimGM6mb.sf2","/usr/share/sounds/sf2/FluidR3_GM.sf2",
        "/usr/share/soundfonts/default.sf2","/usr/share/soundfonts/FluidR3_GM.sf2",
        "/usr/share/soundfonts/FluidR3_GM.sf3","/usr/share/sounds/sf3/default-GM.sf3"};
    const char *bank=NULL;
    for(unsigned i=0;i<sizeof(names)/sizeof(names[0]);i++){
        if(names[i]&&*names[i]&&!access(names[i],R_OK)){bank=names[i];break;}
    }
    if(!bank)return 2;
    Midi *m=calloc(1,sizeof *m);
    if(!m)return 1;
    m->lib=dlopen("libfluidsynth.so.3",RTLD_NOW);
    if(!m->lib)goto fail;
    void *(*settings)(void)=dlsym(m->lib,"new_fluid_settings");
    int (*rate)(void *,const char *,double)=dlsym(m->lib,"fluid_settings_setnum");
    void *(*create)(void *)=dlsym(m->lib,"new_fluid_synth");
    int (*load)(void *,const char *,int)=dlsym(m->lib,"fluid_synth_sfload");
    m->drop_settings=dlsym(m->lib,"delete_fluid_settings");
    m->drop_synth=dlsym(m->lib,"delete_fluid_synth");
    m->reset=dlsym(m->lib,"fluid_synth_system_reset");
    m->noteon=dlsym(m->lib,"fluid_synth_noteon");
    m->noteoff=dlsym(m->lib,"fluid_synth_noteoff");
    m->cc=dlsym(m->lib,"fluid_synth_cc");
    m->program=dlsym(m->lib,"fluid_synth_program_change");
    m->bend=dlsym(m->lib,"fluid_synth_pitch_bend");
    m->write=dlsym(m->lib,"fluid_synth_write_s16");
    if(!settings||!rate||!create||!load||!m->drop_settings||!m->drop_synth||
       !m->reset||!m->noteon||!m->noteoff||!m->cc||!m->program||!m->bend||!m->write)goto fail;
    m->settings=settings();
    if(!m->settings)goto fail;
    rate(m->settings,"synth.sample-rate",44100.0);
    m->synth=create(m->settings);
    if(!m->synth||load(m->synth,bank,1)<0)goto fail;
    SDL_AudioSpec spec={SDL_AUDIO_S16,2,44100};
    m->stream=open_device(&spec);
    if(!m->stream||!SDL_SetAudioStreamGetCallback(m->stream,mix_midi,m)||
       !SDL_ResumeAudioStreamDevice(m->stream))goto fail;
    *out=m;return 0;
fail:
    midiOutClose(m);return 1;
}
#endif
