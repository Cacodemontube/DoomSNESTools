using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Both graphs share the CPU-published horizon. Reserve destinations before
 // calling; stage every change so a failed fallback install leaves no patch.
 public static class NativeLookCombinedPackage {
  static bool Overlap(int a,int n,int b,int m){return (long)a+n>b&&(long)b+m>a;}
  static void Available(byte[] rom,int address,int size,List<Section> free,RendererAllocation old){
   Bin.Require(address>=0&&size>0&&(long)address+size<=0x200000,"Combined look graph exceeds native ROM.");int end=address;foreach(var s in free.OrderBy(s=>s.Start)){if(s.Start>end)break;if(s.Start+s.Size>end)end=s.Start+s.Size;if(end>=address+size)break;}Bin.Require(end>=address+size,"Combined look graph destination is not owned or explicitly free.");
   Bin.Require(!EngineStorage.Owned(rom).Any(b=>b.Kind!=RendererAllocation.DrawingKind&&b.Kind!=RendererAllocation.GeometryKind&&Overlap(address,size,b.InitialAddress,b.Data.Length)),"Combined look graph overlaps another allocation.");
  }
  public static void Validate(byte[] rom){var high=RendererAllocation.Find(rom);Bin.Require(high!=null&&high.LookHorizon,"Missing paired high-detail look graph.");NativeLookLowPackage.Validate(rom);}
  public static void Install(byte[] rom,int drawing,int geometry,int cpu,int metadata,int movement,IEnumerable<Section> free,bool runLook,bool mouseLook,bool invert){
   var high=RendererAllocation.Find(rom);Bin.Require(high!=null&&!high.LookHorizon,"Combined look needs an existing verified ordinary high-detail graph.");var spans=(free??Enumerable.Empty<Section>()).Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();foreach(var s in spans)Bin.Require(s.Start>=0&&s.Size>0&&(long)s.Start+s.Size<=0x200000,"Invalid combined look free span.");spans.Add(new Section{Start=high.DrawingAddress,Size=high.DrawingSize});spans.Add(new Section{Start=high.GeometryAddress,Size=high.GeometrySize});Available(rom,drawing,RendererAllocation.RequiredLookDrawingBytes+(high==null?0:high.ProtectionBytes),spans,high);Available(rom,geometry,RendererAllocation.RequiredLookGeometryBytes,spans,high);
   var staged=(byte[])rom.Clone();var paired=RendererAllocation.RepackWithLook(staged,drawing,geometry,true);
   // Reclaim only bytes of the previous graph that the new pair does not own.
   foreach(var b in high.Blobs())for(int p=b.InitialAddress;p<b.InitialAddress+b.Data.Length;p++)if(!Overlap(p,1,paired.DrawingAddress,paired.DrawingSize)&&!Overlap(p,1,paired.GeometryAddress,paired.GeometrySize))staged[p]=255;
   NativeLookLowPackage.InstallInline(staged,cpu,metadata,movement,spans,runLook,mouseLook,invert);Validate(staged);Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
  public static Section[] Remove(byte[] rom){Validate(rom);var staged=(byte[])rom.Clone();var high=RendererAllocation.Find(staged);var reclaimed=new List<Section>(high.SharedTableAddress>=0?NativeLookLowPackage.RemoveSharedPaired(staged):NativeLookLowPackage.RemovePaired(staged));var ordinary=high.SharedTableAddress>=0?RendererAllocation.DropSharedLook(staged,high):RendererAllocation.RepackWithLook(staged,high.DrawingAddress,high.GeometryAddress,false);int tail=high.DrawingSize-ordinary.DrawingSize;Bin.Require(tail>=0,"Removing high-detail look unexpectedly grows its graph.");if(tail>0){int start=ordinary.DrawingAddress+ordinary.DrawingSize;for(int p=start;p<start+tail;p++)staged[p]=255;reclaimed.Add(new Section{Start=start,Size=tail});}Bin.Require(!RendererAllocation.Find(staged).LookHorizon&&NativeLookInlineAllocation.Find(staged)==null&&MouseLoaderFormat.Find(staged).LookFlags==0,"Combined look removal left inconsistent ownership.");Buffer.BlockCopy(staged,0,rom,0,rom.Length);return reclaimed.ToArray();}
 }
}
