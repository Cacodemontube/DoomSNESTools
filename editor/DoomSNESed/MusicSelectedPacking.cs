using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Remove bank payload only after native voice admission has decided which
 // source parts are actually audible. Keep every authored assignment editable.
 public static class MusicSelectedPacking {
  public static MusicSettings Prepare(ImportedMusic input,MusicSettings settings,List<MusicNote>[] voices){
   if(settings.SourceRom==null||!settings.CompactSamples||settings.Assignments.Count==0)return settings;
   var used=new HashSet<int>();foreach(var note in voices.SelectMany(v=>v)){int index=settings.Assignments.FindIndex(a=>a.Channel==note.Channel&&a.Program==note.Program&&(a.Key<0||a.Key==note.Key));if(index<0)return settings;used.Add(index);}
   if(used.Count==0||settings.Assignments.Where((a,i)=>!a.Mute&&!used.Contains(i)).Count()==0)return settings;
   var candidate=ProjectJson.Create().Deserialize<MusicSettings>(ProjectJson.Create().Serialize(settings));var muted=candidate.Assignments.Select(a=>a.Mute).ToArray();for(int i=0;i<candidate.Assignments.Count;i++)if(!used.Contains(i))candidate.Assignments[i].Mute=true;
   var audible=new ImportedMusic{Notes=input.Notes.Where(n=>used.Any(i=>{var a=candidate.Assignments[i];return a.Channel==n.Channel&&a.Program==n.Program&&(a.Key<0||a.Key==n.Key);})).ToList(),PitchBends=input.PitchBends,SoundStops=input.SoundStops,Seconds=input.Seconds,QuarterSeconds=input.QuarterSeconds};
   MusicSampleQuality.PrepareLimits(audible,candidate);MusicLibrary.Prepare(settings.SourceRom,candidate);if(candidate.Origin>=settings.Origin)return settings;
   MusicPitchCalibration.Prepare(settings.SourceRom,audible,candidate);for(int i=0;i<candidate.Assignments.Count;i++)candidate.Assignments[i].Mute=muted[i];return candidate;
  }
 }
}
