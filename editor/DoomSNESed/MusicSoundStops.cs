using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class MusicSoundStop {public int Channel;public double Time;}
 internal static class MusicSoundStops {
  internal static MusicSoundStop[] Read(ImportedMusic music){
   var events=(music.SoundStops??new List<MusicSoundStop>()).ToArray();
   Bin.Require(events.Length<=500000,"Too many All Sound Off events.");
   foreach(var e in events)Bin.Require(e!=null&&e.Channel>=0&&e.Channel<16&&!double.IsNaN(e.Time)&&!double.IsInfinity(e.Time)&&e.Time>=0&&e.Time<=3600,"Invalid All Sound Off event.");
   return events;
  }
 }
}
