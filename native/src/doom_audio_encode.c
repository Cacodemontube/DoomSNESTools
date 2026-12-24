/* Windows' installed Media Foundation MP3 encoder. No third-party encoder,
 * emulator, ROM, or audio bank is included. Each session belongs to its thread. */
#define COBJMACROS
#define _WIN32_WINNT 0x0602
#include <windows.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#define API __declspec(dllexport)
typedef struct Mp3Session { IMFSinkWriter *writer; DWORD stream,rate; uint64_t frames; int com,mf; } Mp3Session;
static void release_session(Mp3Session *s){if(!s)return;if(s->writer)IMFSinkWriter_Release(s->writer);if(s->mf)MFShutdown();if(s->com)CoUninitialize();free(s);}
#define TRY(call) do { hr=(call);if(FAILED(hr))goto done; } while(0)
API int DoomMp3Open(const wchar_t *path,int rate,int bitrate,void **result){
    if(!path||!result||rate!=32000||bitrate!=192000)return E_INVALIDARG;*result=NULL;
    Mp3Session *s=calloc(1,sizeof(*s));if(!s)return E_OUTOFMEMORY;
    IMFAttributes *attributes=NULL;IMFMediaType *output=NULL,*input=NULL;HRESULT hr=CoInitializeEx(NULL,COINIT_MULTITHREADED);
    if(FAILED(hr))goto done;s->com=1;
    TRY(MFStartup(MF_VERSION,MFSTARTUP_FULL));s->mf=1;s->rate=rate;
    TRY(MFCreateAttributes(&attributes,2));
    TRY(IMFAttributes_SetGUID(attributes,&MF_TRANSCODE_CONTAINERTYPE,&MFTranscodeContainerType_MP3));
    TRY(MFCreateSinkWriterFromURL(path,NULL,attributes,&s->writer));
    TRY(MFCreateMediaType(&output));
    TRY(IMFMediaType_SetGUID(output,&MF_MT_MAJOR_TYPE,&MFMediaType_Audio));
    TRY(IMFMediaType_SetGUID(output,&MF_MT_SUBTYPE,&MFAudioFormat_MP3));
    TRY(IMFMediaType_SetUINT32(output,&MF_MT_AUDIO_NUM_CHANNELS,2));
    TRY(IMFMediaType_SetUINT32(output,&MF_MT_AUDIO_SAMPLES_PER_SECOND,rate));
    TRY(IMFMediaType_SetUINT32(output,&MF_MT_AUDIO_AVG_BYTES_PER_SECOND,bitrate/8));
    TRY(IMFSinkWriter_AddStream(s->writer,output,&s->stream));
    TRY(MFCreateMediaType(&input));
    TRY(IMFMediaType_SetGUID(input,&MF_MT_MAJOR_TYPE,&MFMediaType_Audio));
    TRY(IMFMediaType_SetGUID(input,&MF_MT_SUBTYPE,&MFAudioFormat_PCM));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_AUDIO_NUM_CHANNELS,2));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_AUDIO_SAMPLES_PER_SECOND,rate));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_AUDIO_BITS_PER_SAMPLE,16));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_AUDIO_BLOCK_ALIGNMENT,4));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_AUDIO_AVG_BYTES_PER_SECOND,rate*4));
    TRY(IMFMediaType_SetUINT32(input,&MF_MT_ALL_SAMPLES_INDEPENDENT,TRUE));
    TRY(IMFSinkWriter_SetInputMediaType(s->writer,s->stream,input,NULL));
    TRY(IMFSinkWriter_BeginWriting(s->writer));
done:
    if(input)IMFMediaType_Release(input);if(output)IMFMediaType_Release(output);if(attributes)IMFAttributes_Release(attributes);
    if(FAILED(hr))release_session(s);else *result=s;return hr;
}
API int DoomMp3Write(void *session,const int16_t *pcm,int frames){
    Mp3Session *s=session;if(!s||!pcm||frames<1||frames>32000)return E_INVALIDARG;
    IMFMediaBuffer *buffer=NULL;IMFSample *sample=NULL;BYTE *data=NULL;HRESULT hr;
    TRY(MFCreateMemoryBuffer(frames*4,&buffer));
    TRY(IMFMediaBuffer_Lock(buffer,&data,NULL,NULL));memcpy(data,pcm,frames*4);hr=IMFMediaBuffer_Unlock(buffer);data=NULL;if(FAILED(hr))goto done;
    TRY(IMFMediaBuffer_SetCurrentLength(buffer,frames*4));
    TRY(MFCreateSample(&sample));TRY(IMFSample_AddBuffer(sample,buffer));
    LONGLONG start=s->frames*10000000/s->rate,end=(s->frames+frames)*10000000/s->rate;
    TRY(IMFSample_SetSampleTime(sample,start));TRY(IMFSample_SetSampleDuration(sample,end-start));
    TRY(IMFSinkWriter_WriteSample(s->writer,s->stream,sample));s->frames+=frames;
done:
    if(data)IMFMediaBuffer_Unlock(buffer);if(sample)IMFSample_Release(sample);if(buffer)IMFMediaBuffer_Release(buffer);return hr;
}
API int DoomMp3Finish(void *session){Mp3Session *s=session;if(!s)return E_INVALIDARG;HRESULT hr=IMFSinkWriter_Finalize(s->writer);release_session(s);return hr;}
API void DoomMp3Abort(void *session){release_session((Mp3Session*)session);}
