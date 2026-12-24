using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Private coordinated relocation transaction. Copies all dependencies before
 // reclaiming anything, then rebuilds the chain in its final locations. This
 // avoids order-dependent discovery through half-rewritten predecessor links.
 public static class MouseLoaderRelocation {
  sealed class Move {public int Old,Next,Size;}
  static void Copy(byte[] target,int address,byte[] bytes){Buffer.BlockCopy(bytes,0,target,address,bytes.Length);}
  public static byte[] Relocate(byte[] rom,int mouseAddress,int controllerAddress,int hudAddress,IEnumerable<Section> free){return RelocateCore(rom,mouseAddress,controllerAddress,hudAddress,free,true);}
  internal static byte[] RelocateForPacking(byte[] rom,int mouseAddress,int controllerAddress,int hudAddress,IEnumerable<Section> free){return RelocateCore(rom,mouseAddress,controllerAddress,hudAddress,free,false);}
  static byte[] RelocateCore(byte[] rom,int mouseAddress,int controllerAddress,int hudAddress,IEnumerable<Section> free,bool rebindRenderer){
   var owner=MouseLoaderFormat.Find(rom);Bin.Require(owner!=null,"Missing owned mouse loader.");var shared=rebindRenderer&&owner.HighContext?RendererAllocation.Find(rom):null;if(shared!=null&&shared.SharedTableAddress<0)shared=null;Bin.Require(owner.Mapped==(controllerAddress!=0)&&owner.Hud==(hudAddress!=0),"Loader relocation cannot add or remove a dependency.");
   int oldController=owner.Mapped?owner.Previous-ControllerPollAllocation.Bootstrap-16:0;
   int oldHud=owner.Hud?(owner.Mapped?ControllerPollAllocation.Hud(rom,oldController+16)-16:owner.Previous-GameplayHudLayout.Bootstrap-16):0;
   int[] map=owner.Mapped?ControllerPollAllocation.Map(rom,oldController+16):null;int mask=owner.Hud?GameplayHudSettings.Mask(rom,oldHud+16):0;
   var moves=new List<Move>{new Move{Old=owner.Address,Next=mouseAddress,Size=owner.ActualSize}};
   if(owner.Mapped)moves.Add(new Move{Old=oldController,Next=controllerAddress,Size=ControllerPollAllocation.Size+16});if(owner.Hud)moves.Add(new Move{Old=oldHud,Next=hudAddress,Size=GameplayHudLayout.Size+16});
   var allowed=(free??Enumerable.Empty<Section>()).Select(s=>new Section{Start=s.Start,Size=s.Size}).Concat(moves.Select(m=>new Section{Start=m.Old,Size=m.Size})).OrderBy(s=>s.Start).ToArray();
   foreach(var span in allowed)Bin.Require(span.Start>=0&&span.Size>0&&(long)span.Start+span.Size<=rom.Length,"Invalid loader relocation free span.");
   foreach(var m in moves){Bin.Require(m.Next>=0x1f0000&&(long)m.Next+m.Size<=0x200000,"Loader relocation exceeds bank5F.");Bin.Require(m.Next+m.Size<=GameplayHudLayout.LoaderHook||m.Next>=GameplayHudLayout.LoaderHook+15,"Loader relocation overlaps the entry hook.");int end=m.Next;foreach(var s in allowed){if(s.Start>end)break;if(s.Start+s.Size>end)end=s.Start+s.Size;if(end>=m.Next+m.Size)break;}Bin.Require(end>=m.Next+m.Size,"Loader relocation destination is not owned or explicitly free.");}
   for(int i=0;i<moves.Count;i++)for(int j=0;j<i;j++)Bin.Require(moves[i].Next+moves[i].Size<=moves[j].Next||moves[j].Next+moves[j].Size<=moves[i].Next,"Loader relocation destinations overlap.");
   var target=(byte[])rom.Clone();foreach(var m in moves)for(int p=m.Old;p<m.Old+m.Size;p++)target[p]=255;
   int hp=owner.Hud?hudAddress+16:0,cp=owner.Mapped?controllerAddress+16:0;
   if(owner.Hud){Copy(target,hudAddress,EngineStorage.Wrap(GameplayHudProgram.Build(target,hp,mask),GameplayHudLayout.Kind,31));int[] hooks={GameplayHudLayout.CpuTickHook,GameplayHudLayout.CpuResetHook,GameplayHudLayout.CpuMirrorHook},offsets={GameplayHudLayout.Tick,GameplayHudLayout.Reset,GameplayHudLayout.Mirror},lengths={6,5,7};for(int i=0;i<3;i++){Copy(target,hooks[i],GameplayHudLayout.CpuBridge(hp,offsets[i],lengths[i]));Copy(target,GameplayHudLayout.DrawHooks[i],GameplayHudLayout.DrawBridge(hp,i));}}
   if(owner.Mapped)Copy(target,controllerAddress,EngineStorage.Wrap(ControllerPollAllocation.Build(cp,map,hp,ControllerPollAllocation.Chord(rom,oldController+16),ControllerPollAllocation.LegacyChord(rom,oldController+16)),ControllerPollAllocation.Kind,31));int previous=owner.Mapped?cp+ControllerPollAllocation.Bootstrap:owner.Hud?hp+GameplayHudLayout.Bootstrap:0;
   Copy(target,mouseAddress,MouseLoaderFormat.BuildWithRaster(target,mouseAddress,previous,owner.Mapped,owner.Hud,owner.Enabled,owner.Actions,owner.LookFlags,owner.CompactLook,owner.HighContext,owner.PhasePublication,owner.RasterSafe));Copy(target,GameplayHudLayout.LoaderHook,MouseLoaderFormat.Bridge(mouseAddress));if(shared!=null)RendererAllocation.RebindSharedTable(target,shared);var result=MouseLoaderFormat.Find(target);Bin.Require(result!=null&&result.Address==mouseAddress&&result.Previous==previous&&result.Actions.SequenceEqual(owner.Actions)&&result.LookFlags==owner.LookFlags&&result.CompactLook==owner.CompactLook&&result.HighContext==owner.HighContext,"Relocated loader chain did not validate.");return target;
  }
 }
}
