using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 internal sealed class MidiPreviewEvent {internal double Time;internal int Message,Prefix=-1,Priority,Order;}
 internal static class MidiPreviewPlan {
  static bool Finite(double value){return !Double.IsNaN(value)&&!Double.IsInfinity(value);}
  internal static MidiPreviewEvent[] Build(ImportedMusic music,double seconds,MusicSettings settings){
   Bin.Require(music!=null&&music.Notes!=null&&Finite(seconds)&&seconds>0&&seconds<=600,"Choose a source score and a preview duration up to600seconds.");
   foreach(var n in music.Notes)Bin.Require(n!=null&&n.Channel>=0&&n.Channel<16&&n.Program>=0&&n.Program<128&&n.Key>=0&&n.Key<128&&n.UnbentKey>=-1&&n.UnbentKey<128&&n.Velocity>=0&&n.Velocity<128&&Finite(n.Start)&&Finite(n.End)&&n.Start>=0&&n.End>n.Start,"Invalid source MIDI preview note.");
   var notes=music.Notes.Where(n=>n.Start<seconds&&!MusicBank.Muted(settings,n)).ToArray();
   var bends=(music.PitchBends??new List<MusicPitchBend>()).ToArray();foreach(var b in bends)Bin.Require(b!=null&&b.Channel>=0&&b.Channel<16&&Finite(b.Time)&&b.Time>=0&&Finite(b.Semitones),"Invalid source MIDI pitch bend.");
   var result=new List<MidiPreviewEvent>();int order=0;
   Action<double,int,int,int> add=(time,message,prefix,priority)=>result.Add(new MidiPreviewEvent{Time=time,Message=message,Prefix=prefix,Priority=priority,Order=order++});
   var channels=notes.Select(n=>n.Channel).Distinct().OrderBy(c=>c).ToArray();var ranges=new int[16];
   foreach(int channel in channels){
    double maximum=bends.Where(b=>b.Channel==channel&&b.Time<=seconds).Select(b=>Math.Abs(b.Semitones)).DefaultIfEmpty(0).Max();int range=(int)Math.Min(127,Math.Max(2,Math.Ceiling(maximum)));ranges[channel]=range;
    // RPN0 sets pitch-bend sensitivity. Null the RPN afterward so later
    // controller traffic cannot accidentally modify it; start each channel centered.
    foreach(var cc in new[]{new[]{101,0},new[]{100,0},new[]{6,range},new[]{38,0},new[]{101,127},new[]{100,127}})add(0,0xb0|channel|(cc[0]<<8)|(cc[1]<<16),-1,0);
    add(0,0xe0|channel|(64<<16),-1,0);
   }
   foreach(var n in notes){int key=n.UnbentKey>=0?n.UnbentKey:n.Key;add(n.Start,0x90|n.Channel|(key<<8)|(n.Velocity<<16),n.Channel==9?-1:0xc0|n.Channel|(n.Program<<8),30);add(Math.Min(seconds,n.End),0x80|n.Channel|(key<<8),-1,10);}
   // Imported All Sound Off events carry a forced-stop marker on their
   // affected notes. Silence the synth before any replacement note at that
   // instant; several voices stopped together need only one channel message.
   var stops=notes.Where(n=>n.HardStop&&n.End<=seconds).Select(n=>new MusicSoundStop{Channel=n.Channel,Time=n.End}).Concat(MusicSoundStops.Read(music).Where(e=>e.Time<=seconds&&channels.Contains(e.Channel)));foreach(var stop in stops.GroupBy(e=>new{e.Channel,e.Time}))add(stop.Key.Time,0xb0|stop.Key.Channel|(120<<8),-1,15);
   foreach(var b in bends.Where(b=>b.Time<=seconds&&ranges[b.Channel]>0)){int value=(int)Math.Round(Math.Max(0,Math.Min(16383,8192+b.Semitones*8192/ranges[b.Channel])));add(b.Time,0xe0|b.Channel|((value&127)<<8)|((value>>7)<<16),-1,20);}
   return result.OrderBy(e=>e.Time).ThenBy(e=>e.Priority).ThenBy(e=>e.Order).ToArray();
  }
 }
}
