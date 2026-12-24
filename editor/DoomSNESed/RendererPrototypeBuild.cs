using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Private integration build only: no normal export registration or UI switch.
 // Owns a fresh Rom so compaction and accounting never mutate an open project.
 public sealed class RendererPrototypeImage {
  public readonly byte[] Bytes;public readonly int Address,AllocatedBytes;public readonly RendererSessionProgram Program;public readonly StorageSummary Budget;
  internal RendererPrototypeImage(byte[] bytes,int address,int size,RendererSessionProgram program,StorageSummary budget){Bytes=bytes;Address=address;AllocatedBytes=size;Program=program;Budget=budget;}
 }
 public static class RendererPrototypeBuild {
  public static RendererPrototypeImage Build(string path,string resources,Action<string> trace=null){return Build(path,resources,trace,false);}
  public static RendererPrototypeImage BuildOwned(string path,string resources,Action<string> trace=null){return Build(path,resources,trace,true);}
  static RendererPrototypeImage Build(string path,string resources,Action<string> trace,bool owned){
   var source=new Rom(path,resources);Bin.Require(source.Bytes.Length==0x200000&&!RomLayout.SourceBuilt(source.Bytes),"Renderer prototype requires a native retail-layout 2 MiB ROM.");RendererBspCode.VerifyRetail(source.Bytes);
   var reclaimed=RendererPaddingReservation.Read(source.Bytes);source.Project.RetailAssets=true;source.Project.CompactAssets=true;source.Budget=new StorageSummary();
   var seed=RendererSessionProgram.BuildPackedPair(0x5e,0,0x5f,0);int geometrySize=seed.Blocks.Where(b=>b.Bank==0x5e).Max(b=>b.PC+b.Length),drawingSize=seed.Blocks.Where(b=>b.Bank==0x5f).Max(b=>b.PC+b.Length),size=geometrySize+drawingSize;if(owned){geometrySize=RendererAllocation.RequiredGeometryBytes;drawingSize=RendererAllocation.RequiredDrawingBytes;size=geometrySize+drawingSize;}var target=Enumerable.Repeat((byte)255,0x400000).ToArray();Buffer.BlockCopy(source.Bytes,0,target,0,source.Bytes.Length);var free=ModifiedRom.Expansion(target);
   bool packed=EngineBankReservation.TryPack(source,target,free,new[]{drawingSize+2,geometrySize+2},new[]{-1,-1},trace,reclaimed);
   if(!packed){
    for(int sprite=0;sprite<2;sprite++)foreach(int id in sprite!=0?Enumerable.Range(0,232):Enumerable.Range(2,61).Select(i=>i*2)){var asset=GraphicsAssets.Describe(source.Bytes,sprite!=0,id);source.Project.Graphics.Add(new GraphicReplacement{Sprite=asset.Sprite,Id=id,Width=asset.Width,Height=asset.Height,Pixels=GraphicsAssets.Decode(source.Bytes,asset)});}
    GraphicsAssets.Apply(source,target,free);packed=EngineBankReservation.TryPack(source,target,free,new[]{drawingSize+2,geometrySize+2},new[]{-1,-1},trace,reclaimed);
   }
   Bin.Require(packed,"Not enough owned media space for the high-detail renderer reservation.");
   Func<int,int> reserve=length=>{var section=free.Where(s=>s.Start>=0&&s.Start<0x200000&&s.Size>=length+2&&(s.Start&65535)+length+2<=65536).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(section!=null,"Media packing did not produce supported renderer reservations.");int at=(section.Start+1)&~1;int consumed=at-section.Start+length;section.Start+=consumed;section.Size-=consumed;return at;};
   int address=reserve(drawingSize),geometryAddress=reserve(geometrySize),patched=0;RendererSessionProgram program;
   if(owned){var allocation=RendererAllocation.Install(target,address,geometryAddress);program=allocation.Program;patched=RendererPhaseHooks.Expected(program,(address+16)&65535).Sum(h=>h.Length);}
   else{program=RendererSessionProgram.BuildPackedPair(0x40+(geometryAddress>>16),geometryAddress&65535,0x40+(address>>16),address&65535);
    foreach(var block in program.Blocks){int raw=(block.Bank-0x40)*65536+block.PC;Bin.Require(raw>=address&&raw+block.Length<=address+drawingSize||raw>=geometryAddress&&raw+block.Length<=geometryAddress+geometrySize,"Renderer block exceeds owned reservations.");Buffer.BlockCopy(block.Code,0,target,raw,block.Length);}
    foreach(var hook in RendererPhaseHooks.Build(target,program)){int raw=hook.PC&32767;byte[] code=hook.Code;for(int i=0;i<code.Length;i++)if(target[raw+i]!=code[i])patched++;Buffer.BlockCopy(code,0,target,raw,code.Length);}
   }
   byte[] result=target.Take(0x200000).ToArray();result[0x7fd7]=11;WadConverter.Checksum(result);source.Budget.EngineAllocated+=size;source.Budget.EnginePatched+=patched;source.Budget.OutputBytes=result.Length;return new RendererPrototypeImage(result,address,size,program,source.Budget);
  }
 }
}
