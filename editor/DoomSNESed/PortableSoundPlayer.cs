#if TOOLS_UNIX
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace DoomSNESed {
    // All four call sites use in-memory RIFF data. SDL copies it before
    // returning, so closing the source stream never invalidates playback.
    internal sealed class SoundPlayer : IDisposable {
        [DllImport("DoomSNESMedia.dll",CallingConvention=CallingConvention.Cdecl)]
        static extern IntPtr DoomSamplePlay(byte[] data,int length,int repeat);
        [DllImport("DoomSNESMedia.dll",CallingConvention=CallingConvention.Cdecl)]
        static extern void DoomSampleClose(IntPtr sample);
        readonly byte[] wave;
        IntPtr active;
        public SoundPlayer(MemoryStream data) {wave=data.ToArray();}
        public void Load() {
            if(wave.Length<12)throw new InvalidDataException("This sample is empty.");
        }
        void Start(bool loop) {
            Stop();Load();
            active=DoomSamplePlay(wave,wave.Length,loop?1:0);
            if(active==IntPtr.Zero)throw new InvalidOperationException("The audio device could not play this sample.");
        }
        public void Play(){Start(false);}
        public void PlayLooping(){Start(true);}
        public void Stop(){
            if(active!=IntPtr.Zero)DoomSampleClose(active);
            active=IntPtr.Zero;
        }
        public void Dispose(){Stop();}
    }
}
#endif
