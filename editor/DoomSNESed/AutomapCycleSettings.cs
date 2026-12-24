using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static partial class AutomapOverlay {
  static readonly byte[] OwnerTag=System.Text.Encoding.ASCII.GetBytes("DSTENG01");
  static EngineBlob ReferencedBlob(byte[] bytes){
   if(bytes==null||bytes.Length<0x200000||RomLayout.SourceBuilt(bytes)||bytes[AutomapOverlayCode.Hook]!=0xf0||bytes[AutomapOverlayCode.Hook+3]!=0xa8||bytes[AutomapOverlayCode.Hook+4]!=0x5f)return null;
   int payload=0x1f0000+Bin.U16(bytes,AutomapOverlayCode.Hook+1),address=payload-16;
   if(address<0x1f0000||payload>0x200000-AutomapOverlayCode.Size||!Bin.Matches(bytes,address,OwnerTag)||Bin.U16(bytes,address+8)!=EngineStorage.AutomapOverlayKind)return null;
   int length=Bin.U16(bytes,address+10);Bin.Require(Bin.U16(bytes,address+12)==31&&Bin.U16(bytes,address+14)==1&&payload<=0x200000-length&&Bin.Matches(bytes,AutomapOverlayCode.Hook,AutomapOverlayCode.Bridge(payload)),"Invalid automap helper ownership or entry bridge.");
   int mode=AutomapOverlayCode.ReadMode(bytes,payload);Bin.Require(length==AutomapOverlayCode.Build(mode).Length,"Automap helper ownership length differs.");
   if(mode==3)Bin.Require(Bin.Matches(bytes,AutomapCycleCode.Hook,AutomapCycleCode.Bridge(payload+AutomapOverlayCode.Size)),"Automap cycle input linkage differs.");
   return new EngineBlob{Kind=EngineStorage.AutomapOverlayKind,RequiredBank=31,InitialAddress=address,Data=Bin.Slice(bytes,address,length+16),Pointers=mode==3?new[]{AutomapOverlayCode.Hook+1,AutomapCycleCode.Hook+3}:new[]{AutomapOverlayCode.Hook+1}};
  }
  public static void SetCycle(EngineSettings settings,byte[] source,bool enabled){int mode=Get(settings,source);SetMode(settings,source,enabled?3:mode==3?1:mode);}
  internal static void Prepare(Rom rom,byte[] target,List<Section> free){
   var old=Blob(target);if(old==null)return;int mode=Get(rom.Project.Engine,rom.Bytes);if(old.Data.Length==16+AutomapOverlayCode.Build(mode).Length)return;
   int colour=AutomapBackground.Read(target);WriteCyclePaths(rom,target,0,colour);Buffer.BlockCopy(AutomapOverlayCode.Native,0,target,AutomapOverlayCode.Hook,AutomapOverlayCode.Native.Length);Array.Clear(target,old.InitialAddress,old.Data.Length);free.Add(new Section{Start=old.InitialAddress,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.AutomapOverlayKind);
  }
  static byte NativeGate(int address){return (byte)(address==0x4825||address==0x6501?0xe0:address==0x661||address==0x6b4?0x95:0x0b);}
  static void ValidateNativeGates(byte[] bytes){foreach(int p in AutomapCycleCode.Gates().Keys)Bin.Require(bytes[p]==NativeGate(p),"Automap cycle gate differs from the selected legacy mode.");}
  static void ValidateCyclePaths(byte[] bytes){
   foreach(int p in Loads.Where(p=>p!=0x2ce))Bin.Require(Bin.Matches(bytes,p,NativeLoad),"Automap cycle mode loads differ.");foreach(var gate in AutomapCycleCode.Gates())Bin.Require(Bin.Matches(bytes,gate.Key,gate.Value),"Automap cycle render/weapon gate differs.");
   var layer=AutomapWeaponLayerAllocation.Find(bytes);Bin.Require(layer==null||layer.Mode==3,"Automap layer mode differs from the cycle.");int payload=0x1f0000+Bin.U16(bytes,AutomapOverlayCode.Hook+1);Bin.Require(Bin.Matches(bytes,AutomapCycleCode.Hook,AutomapCycleCode.Bridge(payload+AutomapOverlayCode.Size))&&Bin.Matches(bytes,CpuHook,layer==null?AutomapCycleCode.Cpu():AutomapWeaponLayerFormat.Cpu(3)),"Automap cycle input/weapon-display linkage differs.");
   Bin.Require(Bin.Matches(bytes,AutomapBackground.Start,layer==null?AutomapBackground.BuildCycle(bytes[AutomapBackground.Start+115]):AutomapWeaponLayerFormat.Clear(layer.Address,3,layer.Colour)),"Automap cycle background clear differs.");
  }
  static void WriteCyclePaths(Rom rom,byte[] target,int mode,int colour){
   Action<int,byte[]> write=(p,data)=>{for(int i=0;i<data.Length;i++){if(target[p+i]!=data[i])rom.Budget.EnginePatched++;target[p+i]=data[i];}};
   write(AutomapCycleCode.Hook,AutomapCycleCode.Native);write(CpuHook,AutomapCycleCode.CpuNative);foreach(int p in AutomapCycleCode.Gates().Keys)write(p,new[]{NativeGate(p)});
   foreach(int p in Loads)write(p,mode==1||mode==2?ZeroLoad:NativeLoad);
   if(mode==3){foreach(var gate in AutomapCycleCode.Gates())write(gate.Key,gate.Value);write(CpuHook,AutomapCycleCode.Cpu());}
   else if(mode!=0)write(CpuHook,new byte[]{0xa9,0,0xea});
   write(AutomapBackground.Start,mode==3?AutomapBackground.BuildCycle(colour):mode==0?AutomapBackground.Build(colour):AutomapOverlayCode.Clear(colour));
  }
  static void ApplyCycleTransition(Rom rom,byte[] target,List<Section> free,int mode){
   int colour; if(!rom.Project.Engine.Values.TryGetValue(AutomapBackground.Key,out colour))colour=AutomapBackground.Read(rom.Bytes);Bin.Require(colour>=0&&colour<=255,"Invalid automap background colour.");
   var old=Blob(target);byte[] data=EngineStorage.Wrap(AutomapOverlayCode.Build(mode),EngineStorage.AutomapOverlayKind,31);int address=old!=null&&old.Data.Length==data.Length?old.InitialAddress:-1;
   if(address<0){
    // Keep a fully native, valid graph while the packer finds a new bank-local
    // allocation. Retire the resized owner before exposing its old bytes.
    WriteCyclePaths(rom,target,0,colour);Buffer.BlockCopy(AutomapOverlayCode.Native,0,target,AutomapOverlayCode.Hook,AutomapOverlayCode.Native.Length);
    if(old!=null){Array.Clear(target,old.InitialAddress,old.Data.Length);free.Add(new Section{Start=old.InitialAddress,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.AutomapOverlayKind);}
    Func<Section,bool> fits=s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=data.Length;
    if(!free.Any(fits))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{data.Length},new[]{31}),"Automap cycle needs "+data.Length+" bytes in native bank5F. "+rom.Budget.EnginePackingError);
    var span=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Automap cycle cannot fit its native code bank.");address=span.Start;span.Start+=data.Length;span.Size-=data.Length;
   }
   Buffer.BlockCopy(data,0,target,address,data.Length);WriteCyclePaths(rom,target,mode,colour);
   var blob=new EngineBlob{Kind=EngineStorage.AutomapOverlayKind,RequiredBank=31,InitialAddress=address,Data=data,Pointers=mode==3?new[]{AutomapOverlayCode.Hook+1,AutomapCycleCode.Hook+3}:new[]{AutomapOverlayCode.Hook+1}};
   rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.AutomapOverlayKind);rom.EngineBlocks.Add(blob);blob.Relocate(rom,target,address);ValidatePaths(target,mode);EngineStorage.AccountRetained(rom,target);
  }
 }
}
