using System;
namespace DoomSNESed {
 // Private staging only: rewrite compiled actor references while the original
 // catalog still authorizes their old structural context. Audio shrinks later.
 internal static class AddedSoundGraphRemap {
  internal static Rom PrepareSource(Rom source,AddedSoundProject after){
   Bin.Require(source!=null&&after!=null,"Choose the source ROM and desired sound catalog.");after.ValidateSource(source);
   // Start with the compiled source graph, not pending actors/maps/artwork.
   // Those may refer to sprite directories that the normal build installs later.
   var baseline=Rom.Stage(source,(byte[])source.Bytes.Clone());
   var before=AddedSoundProject.Capture(baseline);
   var references=AddedSoundReferences.Remap(baseline,new EngineSettings(),baseline.Project.ActorDraft,before,after);
   // When the catalog grows, old compiled actor programs already fit the new
   // ID range. Keep them until the placeholder catalog exists; writing mapped
   // programs now would validate new IDs against the smaller old catalog.
   // The normal compiler installs references.Actors after audio allocation.
   if(after.Slots.Count>before.Slots.Count){var deferred=Rom.Stage(baseline,references.Bytes);AddedSoundCompaction.CopyContext(baseline,deferred);return deferred;}
   return Prepare(baseline,references);
  }
  internal static Rom Prepare(Rom source,AddedSoundReferenceResult references){
   Bin.Require(source!=null&&references!=null&&references.Bytes!=null&&references.Bytes.Length==source.Bytes.Length&&references.Settings!=null&&references.Actors!=null,"Prepare complete sound reference mappings.");
   var json=ProjectJson.Create();var staged=Rom.Stage(source,references.Bytes);
   AddedSoundCompaction.CopyContext(source,staged);
   var project=json.Deserialize<Project>(json.Serialize(source.Project));foreach(var field in typeof(Project).GetFields())field.SetValue(staged.Project,field.GetValue(project));
   staged.Project.Engine=json.Deserialize<EngineSettings>(json.Serialize(references.Settings));
   staged.Project.ActorDraft=json.Deserialize<ActorProjectDraft>(json.Serialize(references.Actors));
   staged.Project.Audio=new AudioProject();
   var target=(byte[])references.Bytes.Clone();var free=ModifiedRom.Expansion(target);
   ActorDeathSafety.Normalize(staged);ActorSoundCode.Apply(staged,target,free);
   ActorDraftExport.Apply(staged,target,free);ActorFollowupExport.Apply(staged,target,free);
   WadConverter.Checksum(target);var result=Rom.Stage(staged,target);
   AddedSoundCompaction.CopyContext(staged,result);
   var catalog=AddedSoundCatalog.Find(target);Bin.Require(catalog!=null,"Graph remap must preserve the installed sound catalog until audio rebuild.");
   if(staged.Project.ActorDraft.Actors.Count>0)Bin.Require(ActorModule.Find(target)!=null,"Graph remap lost actor ownership.");
   return result;
  }
 }
}
