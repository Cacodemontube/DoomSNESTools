using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
namespace DoomSNESed {
    public sealed class MidiPreview:IDisposable {
        [DllImport(GameIntegration.OutputLibrary)]static extern int midiOutOpen(out IntPtr device,int id,IntPtr callback,IntPtr instance,int flags);
        [DllImport(GameIntegration.OutputLibrary)]static extern int midiOutShortMsg(IntPtr device,int message);
        [DllImport(GameIntegration.OutputLibrary)]static extern int midiOutReset(IntPtr device);
        [DllImport(GameIntegration.OutputLibrary)]static extern int midiOutClose(IntPtr device);
        static readonly SemaphoreSlim deviceGate=new SemaphoreSlim(1,1);
        IntPtr device;Task playback;readonly CancellationTokenSource cancel=new CancellationTokenSource();readonly object sync=new object();readonly Action<int> messageSink;bool closed;
        public MidiPreview(){}
        internal MidiPreview(Action<int> sink){if(sink==null)throw new ArgumentNullException("sink");messageSink=sink;}
        void Write(int message){if(messageSink!=null)messageSink(message);else Bin.Require(midiOutShortMsg(device,message)==0,"MIDI playback could not send a message.");}
        bool Send(MidiPreviewEvent e){lock(sync){if(closed)return false;if(e.Prefix>=0){Write(e.Prefix);if(closed)return false;}Write(e.Message);return true;}}
        public Task Play(ImportedMusic music,double seconds,MusicSettings settings=null,Action started=null){
            lock(sync){
                if(closed)throw new ObjectDisposedException("MidiPreview");
                if(playback!=null)throw new InvalidOperationException("Create a new player for each MIDI preview.");
                var token=cancel.Token;
                playback=Task.Run(async delegate{
                    IntPtr opened=IntPtr.Zero;bool leased=false;
                    try{
                        if(messageSink==null){await deviceGate.WaitAsync(token).ConfigureAwait(false);leased=true;}
                        token.ThrowIfCancellationRequested();var events=MidiPreviewPlan.Build(music,seconds,settings);token.ThrowIfCancellationRequested();
                        if(messageSink==null){int result=midiOutOpen(out opened,-1,IntPtr.Zero,IntPtr.Zero,0);if(result!=0){opened=IntPtr.Zero;token.ThrowIfCancellationRequested();throw new InvalidOperationException("MIDI synthesizer could not be opened. Check the audio output and system MIDI setup ("+result+").");}}
                        lock(sync){if(closed)return;device=opened;}
                        token.ThrowIfCancellationRequested();if(started!=null)started();var watch=Stopwatch.StartNew();
                        foreach(var e in events){int delay=(int)((e.Time-watch.Elapsed.TotalSeconds)*1000);if(delay>0)await Task.Delay(delay,token).ConfigureAwait(false);if(token.IsCancellationRequested||!Send(e))return;}
                    }catch(OperationCanceledException){}
                    finally{
                        // The worker owns reset/close. Keep the device lease until
                        // cleanup ends, so replacing a preview cannot race it.
                        try{if(opened!=IntPtr.Zero){midiOutReset(opened);midiOutClose(opened);}}
                        finally{lock(sync){device=IntPtr.Zero;}if(leased)deviceGate.Release();}
                    }
                });return playback;
            }
        }
        public void Dispose(){lock(sync){if(closed)return;closed=true;}
            // Task.Delay cancellation may execute the rendering continuation
            // inline. Keep its potentially slow MIDI reset/close off the UI.
            Task.Run(()=>cancel.Cancel());
        }
    }
}
