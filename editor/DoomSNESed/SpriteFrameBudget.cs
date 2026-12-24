using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class SpriteFrameCost {
  public int Id,StripBytes,UnsharedBytes;public string Name;public string[] Actors;
 }
 public sealed class SpriteFrameBudget {
  public int StripBytes,HeaderUpperBound;public SpriteFrameCost[] Frames;
  public static SpriteFrameBudget Measure(Rom rom,SpriteProjectDraft draft,ActorProjectDraft actors,IEnumerable<GraphicReplacement> staged){
   draft.Validate();Bin.Require(actors!=null&&actors.Actors!=null,"Choose an actor draft before measuring sprite references.");
   var effective=draft.Replacements();foreach(var change in staged??Enumerable.Empty<GraphicReplacement>()){if(change==null||change.Screen!=0||!change.Sprite||change.Id<232||change.Id>=draft.Count)continue;var frame=draft.Frames[change.Id-232];Bin.Require(change.Width==frame.Width&&change.Height==frame.Height&&change.Pixels!=null&&change.Pixels.Length==frame.Width*frame.Height,"Custom sprite override dimensions do not match its frame.");effective[change.Id-232]=change;}
   var plan=new GraphicColumnPlan(rom,effective,false);var owners=new Dictionary<GraphicColumnPlan.Column,HashSet<int>>();foreach(var image in effective)for(int x=0;x<image.Width;x++){var c=plan.Find(image,x);var root=c.Parent??c;HashSet<int> ids;if(!owners.TryGetValue(root,out ids))owners[root]=ids=new HashSet<int>();ids.Add(image.Id);}
   var result=new SpriteFrameBudget{StripBytes=owners.Keys.Sum(c=>c.Data.Length),HeaderUpperBound=effective.Count*2+effective.Sum(g=>2+g.Width*3)};
   result.Frames=effective.Select(image=>new SpriteFrameCost{Id=image.Id,Name=draft.Frames[image.Id-232].Name,StripBytes=NativeColumnCodec.Estimate(image),UnsharedBytes=owners.Where(p=>p.Value.Count==1&&p.Value.Contains(image.Id)).Sum(p=>p.Key.Data.Length),Actors=actors.Actors.Where(actor=>Enum.GetValues(typeof(EnemyPose)).Cast<EnemyPose>().SelectMany(p=>ActorSpriteFrames.Frames(rom.Bytes,actor.Program,p)).Any(f=>f.Sprite==image.Id)).Select(actor=>actor.Name).ToArray()}).ToArray();return result;
  }
 }
}
