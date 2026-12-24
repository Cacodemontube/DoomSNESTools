using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class AutomapWeaponLayerAllocation {
  internal int Address,DataAddress,Mode,Colour;internal byte[] Code,Frames;
  internal static AutomapWeaponLayerAllocation Find(byte[] image){int address=AutomapWeaponLayerFormat.FindAddress(image);if(address<0)return null;int data=AutomapWeaponLayerFormat.Validate(image,address,true);return new AutomapWeaponLayerAllocation{Address=address,DataAddress=data,Mode=Bin.U16(image,address+26),Colour=image[address+36],Code=Bin.Slice(image,address,AutomapWeaponLayerFormat.CodeSize),Frames=Bin.Slice(image,data,16+Bin.U16(image,data+10))};}
  internal EngineBlob[] Blobs(){return new[]{new EngineBlob{Kind=AutomapWeaponLayerFormat.CodeKind,RequiredBank=31,InitialAddress=Address,Data=(byte[])Code.Clone(),Pointers=new[]{ClearPointer()}},new EngineBlob{Kind=AutomapWeaponLayerFormat.DataKind,RequiredBank=-1,InitialAddress=DataAddress,Data=(byte[])Frames.Clone(),Pointers=new[]{Address+32}}};}
  int ClearPointer(){var clear=AutomapWeaponLayerFormat.Clear(Address,Mode,Colour);var bridge=AutomapWeaponLayerFormat.Bridge(Address);int at=Enumerable.Range(0,107-bridge.Length+1).Single(p=>Bin.Matches(clear,p,bridge));return AutomapBackground.Start+at+1;}
  static byte[] LegacyCpu(int mode){if(mode==3)return AutomapCycleCode.Cpu();var b=(byte[])AutomapCycleCode.CpuNative.Clone();b[0]=0xa9;b[1]=0;b[2]=0xea;return b;}
  static void Write(Rom rom,byte[] image,int address,byte[] bytes){for(int i=0;i<bytes.Length;i++){if(image[address+i]!=bytes[i]&&rom!=null&&rom.Budget!=null)rom.Budget.EnginePatched++;image[address+i]=bytes[i];}}
  internal static void Hooks(Rom rom,byte[] image,int address,int mode,int colour){Write(rom,image,AutomapBackground.Start,AutomapWeaponLayerFormat.Clear(address,mode,colour));Write(rom,image,AutomapOverlay.CpuHook,LineTextWeaponLayerFormat.FindAddress(image)>=0?LineTextWeaponLayerFormat.Cpu():AutomapWeaponLayerFormat.Cpu(mode));}
  internal static void Prepare(Rom rom,byte[] target,List<Section> free){
   var old=Find(target);if(old==null)return;Write(rom,target,AutomapBackground.Start,old.Mode==3?AutomapBackground.BuildCycle(old.Colour):AutomapOverlayCode.Clear(old.Colour));Write(rom,target,AutomapOverlay.CpuHook,LegacyCpu(old.Mode));
   foreach(var blob in old.Blobs()){Array.Clear(target,blob.InitialAddress,blob.Data.Length);free.Add(new Section{Start=blob.InitialAddress,Size=blob.Data.Length});}rom.EngineBlocks.RemoveAll(b=>b.Kind==AutomapWeaponLayerFormat.CodeKind||b.Kind==AutomapWeaponLayerFormat.DataKind);
  }
  static Section CodeSpan(List<Section> free){return free.Where(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=AutomapWeaponLayerFormat.CodeSize).OrderBy(s=>s.Size).FirstOrDefault();}
  static Section FrameSpan(List<Section> free,int size){return free.Where(s=>s.Start>=0&&s.Start+s.Size<=0x200000&&(s.Start>>16)==((s.Start+s.Size-1)>>16)&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();}
  static bool Fits(List<Section> free,int size){var copy=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();var code=CodeSpan(copy);if(code==null)return false;code.Start+=AutomapWeaponLayerFormat.CodeSize;code.Size-=AutomapWeaponLayerFormat.CodeSize;return FrameSpan(copy,size)!=null;}
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   int mode=AutomapOverlay.Get(rom.Project.Engine,rom.Bytes);if(mode==0)return;Bin.Require(Find(target)==null,"Retire the old weapon/map layer before changing native graphics.");int colour=AutomapBackground.Read(target);int size=AutomapWeaponLayerFormat.BuildData(target,0x10000,0x1f0010).Length;
   if(!Fits(free,size))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{AutomapWeaponLayerFormat.CodeSize,size},new[]{31,-1}),"Map-over-weapon drawing needs "+AutomapWeaponLayerFormat.CodeSize+" B in GSU bank5F and "+size+" B of native drawing metadata. "+rom.Budget.EnginePackingError);
   size=AutomapWeaponLayerFormat.BuildData(target,0x10000,0x1f0010).Length;Bin.Require(Fits(free,size),"Map-over-weapon drawing cannot fit its native code and frame metadata.");var codeSpan=CodeSpan(free);int codeAddress=codeSpan.Start;codeSpan.Start+=AutomapWeaponLayerFormat.CodeSize;codeSpan.Size-=AutomapWeaponLayerFormat.CodeSize;var frameSpan=FrameSpan(free,size);int dataAddress=frameSpan.Start;frameSpan.Start+=size;frameSpan.Size-=size;
   var code=AutomapWeaponLayerFormat.BuildCode(codeAddress,dataAddress,mode,colour,MirrorMode.Active(target));var data=AutomapWeaponLayerFormat.BuildData(target,dataAddress,codeAddress);Buffer.BlockCopy(code,0,target,codeAddress,code.Length);Buffer.BlockCopy(data,0,target,dataAddress,data.Length);Hooks(rom,target,codeAddress,mode,colour);var result=Find(target);rom.EngineBlocks.AddRange(result.Blobs());EngineStorage.AccountRetained(rom,target);
  }
 }
}

