using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Copy only rebuilt allocations/hooks: other assets may now occupy old spans.
 public static class MouseLoaderPacking {
  public static byte[] Rebuild(byte[] source,int mouse,int controller,int hud){var spans=new List<Section>{new Section{Start=mouse,Size=MouseLoaderFormat.Find(source).ActualSize}};if(controller!=0)spans.Add(new Section{Start=controller,Size=ControllerPollAllocation.Size+16});if(hud!=0)spans.Add(new Section{Start=hud,Size=GameplayHudLayout.Size+16});return MouseLoaderRelocation.RelocateForPacking(source,mouse,controller,hud,spans);}
  public static int CopyHooks(byte[] rebuilt,byte[] target){var owner=MouseLoaderFormat.Find(rebuilt);Bin.Require(owner!=null,"Missing rebuilt loader ownership.");var spans=new List<Section>{new Section{Start=GameplayHudLayout.LoaderHook,Size=15}};if(owner.Hud){for(int i=0;i<3;i++)spans.Add(new Section{Start=GameplayHudLayout.DrawHooks[i],Size=GameplayHudLayout.DrawBridge(0x1f0010,i).Length});spans.Add(new Section{Start=GameplayHudLayout.CpuTickHook,Size=6});spans.Add(new Section{Start=GameplayHudLayout.CpuResetHook,Size=5});spans.Add(new Section{Start=GameplayHudLayout.CpuMirrorHook,Size=7});}int changes=0;foreach(var span in spans)for(int i=span.Start;i<span.Start+span.Size;i++){if(target[i]!=rebuilt[i])changes++;target[i]=rebuilt[i];}return changes;}
 }
}
