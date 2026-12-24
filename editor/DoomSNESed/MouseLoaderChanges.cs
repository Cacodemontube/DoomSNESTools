using System;using System.Linq;
namespace DoomSNESed {
 // Capture the validated outer owner before changing any predecessor code or
 // hooks. Rebuild all affected dependencies before attempting discovery again.
 public static class MouseLoaderChanges {
  static int Write(Rom source,byte[] target,int address,byte[] data){int changes=0;for(int i=0;i<data.Length;i++){if(source.Bytes[address+i]!=data[i])changes++;target[address+i]=data[i];}return changes;}
  static void Refresh(Rom source,byte[] target,int kind,int address){foreach(var block in source.EngineBlocks.Where(b=>b.Kind==kind))block.Data=Bin.Slice(target,address,block.Data.Length);}
  public static int Link(Rom source,byte[] target,MouseLoaderFormat owner,int controller,int hud){Bin.Require(owner!=null,"Missing mouse loader dependency snapshot.");int previous=controller!=0?controller+ControllerPollAllocation.Bootstrap:hud!=0?hud+GameplayHudLayout.Bootstrap:0;int changes=Write(source,target,owner.Address,MouseLoaderFormat.BuildWithRaster(target,owner.Address,previous,controller!=0,hud!=0,owner.Enabled,owner.Actions,owner.LookFlags,owner.CompactLook,owner.HighContext,owner.PhasePublication,owner.RasterSafe));changes+=Write(source,target,GameplayHudLayout.LoaderHook,MouseLoaderFormat.Bridge(owner.Address));Bin.Require(MouseLoaderFormat.Find(target)!=null,"Updated mouse loader dependencies did not validate.");Refresh(source,target,MouseLoaderFormat.Kind,owner.Address);return changes;}
  public static int UpdateHud(Rom source,byte[] target,MouseLoaderFormat owner,int hud){int changes=0,controller=owner.Mapped?owner.Previous-ControllerPollAllocation.Bootstrap:0;if(controller!=0){changes+=Write(source,target,controller-16,EngineStorage.Wrap(ControllerPollAllocation.Build(controller,ControllerPollAllocation.Map(target,controller),hud,ControllerPollAllocation.Chord(target,controller),ControllerPollAllocation.LegacyChord(target,controller)),ControllerPollAllocation.Kind,31));Refresh(source,target,ControllerPollAllocation.Kind,controller-16);}return changes+Link(source,target,owner,controller,hud);}
 }
}
