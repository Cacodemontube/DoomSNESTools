using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Proposed CPU WRAM reservations. Static compatibility is checked here;
 // generated loader installation and live ownership are separate gates.
 public static class NativeDemoWorkspace {
  public const int OriginalCodeStart=0x2000,OriginalCodeBytes=0x31ab,State=0x7f00,StateBytes=32,Code=0x7000,CodeBytes=0x600,Data=0x8000,DataBytes=4096;
  public sealed class Range {public string Name;public int Start,Bytes;public Range(string name,int start,int bytes){Name=name;Start=start;Bytes=bytes;}}
  public static Range[] Ranges(){return new[]{new Range("demo state",State,StateBytes),new Range("demo executable",Code,CodeBytes),new Range("demo recording",Data,DataBytes)};}
  static bool Overlap(Range a,Range b){return a.Start<b.Start+b.Bytes&&b.Start<a.Start+a.Bytes;}
  public static void Check(IEnumerable<Range> occupied){
   Bin.Require(Code==NativeDemoStepCode.ProposedCode&&State==NativeDemoStepCode.ProposedState&&Data==NativeDemoStepCode.ProposedData&&StateBytes>=NativeDemoStepCode.StateBytes,"Demo executable and workspace declarations disagree.");
   var demo=Ranges();var existing=occupied.Concat(new[]{new Range("original variables/stack",0,OriginalCodeStart),new Range("original CPU code",OriginalCodeStart,OriginalCodeBytes)}).ToArray();
   foreach(var area in demo.Concat(existing))Bin.Require(area.Start>=0&&area.Bytes>0&&(long)area.Start+area.Bytes<=65536,"CPU WRAM range is invalid: "+area.Name);
   for(int i=0;i<demo.Length;i++){foreach(var other in existing)Bin.Require(!Overlap(demo[i],other),demo[i].Name+" overlaps "+other.Name+".");for(int j=0;j<i;j++)Bin.Require(!Overlap(demo[i],demo[j]),"Demo WRAM reservations overlap.");}
  }
  public static void CheckParts(IEnumerable<MouseBootstrapCode.Part> parts,bool mapped,bool hud){
   var ranges=parts.Select(p=>new Range("owned input helper "+p.Wram.ToString("X4"),p.Wram,p.Bytes.Length)).ToList();
   if(mapped)ranges.Add(new Range("controller mapper",ControllerPollCode.Wram,ControllerPollCode.Size));
   if(hud)ranges.Add(new Range("HUD CPU helpers",GameplayHudLayout.WramTick,256));
   Check(ranges);
  }
  public static string VerifyLoaderContext(byte[] rom){
   Bin.Require(!RomLayout.SourceBuilt(rom),"Demo WRAM ownership is not mapped for relocated source engines.");
   Bin.Require(Bin.Matches(GameplayHudLayout.LoaderNative,0,new byte[]{0xa2,0,0,0xa0,0,0x20,0xa9,0xaa,0x31,0x8b,0x54,0x7e,0x5c,0xab,0x60}),"Original CPU copy declaration changed.");
   var mouse=MouseLoaderFormat.Find(rom);if(mouse!=null){
    int f=mouse.LookFlags;MouseBootstrapCode.Part[] parts=mouse.PhasePublication?NativeLookPhasePublicationCode.Parts(rom,mouse.Mapped,mouse.Hud,mouse.Enabled,(f&1)!=0,(f&2)!=0,(f&4)!=0,mouse.Actions,mouse.HighContext,mouse.RasterSafe):f==0?MouseBootstrapCode.Parts(rom,mouse.Mapped,mouse.Hud,mouse.Actions):mouse.CompactLook?NativeLookCompactBootstrapCode.PartsWithContext(rom,mouse.Mapped,mouse.Hud,mouse.Enabled,(f&1)!=0,(f&2)!=0,(f&4)!=0,mouse.Actions,mouse.HighContext):NativeLookBootstrapCode.PartsWithContext(rom,mouse.Mapped,mouse.Hud,mouse.Enabled,(f&1)!=0,(f&2)!=0,(f&4)!=0,mouse.Actions,mouse.HighContext);
    CheckParts(parts,mouse.Mapped,mouse.Hud);return "verified mouse/controller/HUD predecessor chain";
   }
   if(ControllerPollAllocation.Find(rom)!=null){Check(new[]{new Range("controller mapper",ControllerPollCode.Wram,ControllerPollCode.Size),new Range("possible predecessor HUD helpers",GameplayHudLayout.WramTick,256)});return "verified controller/HUD predecessor chain";}
   if(GameplayHudSettings.Find(rom)!=null){Check(new[]{new Range("HUD CPU helpers",GameplayHudLayout.WramTick,256)});return "verified HUD predecessor chain";}
   Bin.Require(Bin.Matches(rom,GameplayHudLayout.LoaderHook,GameplayHudLayout.LoaderNative),"Unknown CPU WRAM loader; demo workspace cannot be assumed free.");return "verified native CPU code copy";
  }
 }
}

