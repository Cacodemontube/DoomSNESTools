using System;using System.Linq;
namespace DoomSNESed {
 // Prepares changed sound layouts for the normal project compiler while
 // keeping the source image and pending project isolated from intermediate work.
 internal static class AddedSoundRecompile {
  internal static bool Needed(Rom source){
   var draft=source.Project.Audio==null?null:source.Project.Audio.Added;if(draft==null||draft.ReferenceKeys==null)return false;
   draft.ValidateSource(source);int originals=draft.SourceSoundCount-107;
   bool prefix=draft.Slots.Count>=originals&&draft.Slots.Select((s,i)=>i<originals?s.SourceEffect==107+i:s.SourceEffect==-1).All(v=>v);
   return draft.Slots.Count==0||!prefix||!draft.ReferenceKeys.SequenceEqual(draft.Slots.Select(s=>s.Key));
  }
  internal static Rom Prepare(Rom source){
   Bin.Require(source!=null&&source.Project.Audio!=null&&source.Project.Audio.Added!=null,"Choose an edited sound catalog.");
   var after=source.Project.Audio.Added;after.ValidateSource(source);
   Bin.Require(after.ReferenceKeys!=null,"Changed sound layout requires a saved reference order.");
   var mapped=AddedSoundReferences.Remap(source,source.Project.Engine,source.Project.ActorDraft,after);
   // Actual imported samples are installed by the normal audio pass, after map
   // reclamation. This intermediate catalog supplies only the new ID context.
   var silence=WavImport.Encode(new short[16],false);
   var placeholders=after.Slots.Select((s,i)=>new AddedSoundDraft{Name="Staged "+i,TemplateEffect=25,Data=(byte[])silence.Clone()}).ToArray();
   byte[] baseImage;
   if(after.SourceSoundCount==107)baseImage=(byte[])source.Bytes.Clone();
   else {
    var graph=AddedSoundGraphRemap.PrepareSource(source,after);var recovered=AddedSoundSource.Open(graph);
    if(placeholders.Length==0){var modules=AddedSoundModules.Prepare(recovered.Normalized,new[]{new AddedSoundDraft{Name="Native context",Data=silence}},recovered.Music);baseImage=NativeAudioSnapshot.Build(recovered.Normalized,modules,recovered.Free).Image;}
    else baseImage=AddedSoundImage.Build(recovered.Normalized,placeholders,recovered.Free,recovered.Music,recovered.CompactTables).Image;
   }
   var session=Rom.Stage(source,baseImage);var json=ProjectJson.Create();var project=json.Deserialize<Project>(json.Serialize(source.Project));
   foreach(var field in typeof(Project).GetFields())field.SetValue(session.Project,field.GetValue(project));
   session.Project.SourceSha256=session.SourceHash;session.Project.Engine=mapped.Settings;if(session.Project.Engine.Messages!=null)session.Project.Engine.Messages.SourceSha256=session.SourceHash;if(session.Project.Engine.Weapons!=null)session.Project.Engine.Weapons.SourceSha256=session.SourceHash;if(session.Project.Engine.Projectiles!=null)session.Project.Engine.Projectiles.SourceSha256=session.SourceHash;session.Project.ActorDraft=mapped.Actors;
   var bound=AddedSoundProject.Capture(session);
   if(bound.Slots.Count==0)foreach(var entry in after.Slots)bound.Add(entry.Name,entry.Data,entry.TemplateEffect);
   else for(int i=0;i<bound.Slots.Count;i++){bound.Slots[i].Name=after.Slots[i].Name;bound.Slots[i].TemplateEffect=after.Slots[i].TemplateEffect;bound.Slots[i].Data=(byte[])after.Slots[i].Data.Clone();}
   bound.RememberReferences();session.Project.Audio.Added=bound.Slots.Count==0?null:bound;
   return session;
  }
 }
}


