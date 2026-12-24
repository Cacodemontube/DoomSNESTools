using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Owned hybrid-renderer projectile motion. It borrows only the six unused
 // saved-render-context tail bytes during the retail gameplay phase. Renderer
 // input dispatch assigns that continuation tail afresh before any return.
 internal sealed class ProjectileMotionAllocation {
  internal const int Kind=47,Prefix=32,Size=16+Prefix+ProjectileMotionStepCode.CompactSize,LegacySize=16+Prefix+ProjectileMotionStepCode.Size;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTMOT01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  internal readonly int Address;internal readonly bool Legacy;internal int SizeBytes{get{return Legacy?LegacySize:Size;}}int After{get{return Legacy?ProjectileMotionStepCode.After:ProjectileMotionStepCode.CompactAfter;}}internal int CodeAddress{get{return Address+16+Prefix;}}
  ProjectileMotionAllocation(int address,bool legacy=false){Address=address;Legacy=legacy;}
  static void Copy(byte[] image,int address,byte[] data){Buffer.BlockCopy(data,0,image,address,data.Length);}
  internal static int Scratch{get{return RendererWorkspaceLayout.HighDetailSessionPrototype.RenderContext+EngineRamLayout.Retail.Bytes;}}
  internal static byte[] Data(int address){return Data(address,false);}internal static byte[] Data(int address,bool legacy){int size=legacy?LegacySize:Size,codeSize=legacy?ProjectileMotionStepCode.Size:ProjectileMotionStepCode.CompactSize,after=legacy?ProjectileMotionStepCode.After:ProjectileMotionStepCode.CompactAfter;
   Bin.Require(address>=0x10000&&address<=0x200000-size&&(address&65535)+size<=65536,"Projectile motion ownership exceeds a native bank.");
   var ws=RendererWorkspaceLayout.HighDetailSessionPrototype;Bin.Require(EngineRamLayout.Retail.Bytes==506&&Scratch+6==ws.Floors&&RendererPhaseBridgeCode.PhaseReturnOffset==508,"Projectile motion scratch lifetime/layout differs.");
   var payload=new byte[Prefix+codeSize];Copy(payload,0,Tag);
   int[] fields={legacy?1:2,Prefix,codeSize,Scratch,ws.RenderContext,RendererWorkspaceLayout.ContextBytes,EngineRamLayout.Retail.Bytes,ProjectileMotionStepCode.Hook,ProjectileMotionStepCode.ReturnHook,after,EngineRamLayout.Retail.Address("FPSRatio"),EngineRamLayout.Retail.Address("MVIPercent")};
   for(int i=0;i<fields.Length;i++)Bin.W16(payload,8+i*2,fields[i]);Copy(payload,Prefix,legacy?ProjectileMotionStepCode.Build(address+16+Prefix,Scratch):ProjectileMotionStepCode.BuildCompact(address+16+Prefix,Scratch));return EngineStorage.Wrap(payload,Kind,address>>16);
  }
  internal static ProjectileMotionAllocation ReadData(byte[] data,int address){bool legacy=data!=null&&data.Length==LegacySize;Bin.Require(data!=null&&data.SequenceEqual(Data(address,legacy)),"Projectile motion metadata/code differs from its canonical format.");return new ProjectileMotionAllocation(address,legacy);}
  static int Hint(byte[] image,int hook,int offset){
   if(image[hook]!=0xf0||image[hook+3]!=0xa8||image[hook+4]<0x40||image[hook+4]>0x5f||image[hook+5]!=0x3d||image[hook+6]!=0x98||image[hook+7]!=1)return -1;
   int address=((image[hook+4]-0x40)<<16)+Bin.U16(image,hook+1)-offset;if(address<0x10000||address>0x200000-Size)return -1;
   return Bin.Matches(image,address+16,Tag)||Bin.Matches(image,address,Header)&&Bin.U16(image,address+8)==Kind?address:-1;
  }
  internal static ProjectileMotionAllocation Find(byte[] image){
   if(image==null||image.Length<0x200000)return null;int a=Hint(image,ProjectileMotionStepCode.Hook,16+Prefix),b=Hint(image,ProjectileMotionStepCode.ReturnHook,16+Prefix+ProjectileMotionStepCode.CompactAfter);if(b<0)b=Hint(image,ProjectileMotionStepCode.ReturnHook,16+Prefix+ProjectileMotionStepCode.After);
   if(a<0&&b<0)return null;Bin.Require(a<0||b<0||a==b,"Projectile motion hooks identify different owners.");return Read(image,a>=0?a:b);
  }
  internal static ProjectileMotionAllocation Read(byte[] image,int address){
   Bin.Require(image!=null&&image.Length>=0x200000&&address>=0x10000&&address<=Math.Min(image.Length,0x200000)-Size,"Projectile motion owner is outside the ROM.");bool legacy=Bin.U16(image,address+24)==1;int length=legacy?LegacySize:Size;Bin.Require(address<=Math.Min(image.Length,0x200000)-length,"Truncated projectile motion owner.");var result=ReadData(Bin.Slice(image,address,length),address);
   Bin.Require(Bin.Matches(image,ProjectileMotionStepCode.Hook,ProjectileMotionStepCode.Bridge(result.CodeAddress))&&Bin.Matches(image,ProjectileMotionStepCode.ReturnHook,ProjectileMotionStepCode.Bridge(result.CodeAddress+result.After))&&Bin.Matches(image,ProjectileMotionStepCode.ReturnHook+8,ProjectileMotionStepCode.Fast.Skip(8).ToArray()),"Projectile motion hook/fast continuation differs.");
   Bin.Require(Bin.Matches(image,0x1323,ProjectileMotionStepCode.MovePrefix),"Unmapped native projectile velocity arithmetic.");
   Bin.Require(RendererAllocation.Find(image)!=null,"Projectile motion requires the owned renderer workspace.");return result;
  }
  internal EngineBlob Blob(){return new EngineBlob{Kind=Kind,RequiredBank=Address>>16,InitialAddress=Address,MotionDataAddress=Address,Data=Data(Address,Legacy),Pointers=new[]{ProjectileMotionStepCode.Hook+1,ProjectileMotionStepCode.ReturnHook+1}};}
  internal static void WriteReserved(byte[] image,int address){WriteReserved(image,address,false);}internal static void WriteReserved(byte[] image,int address,bool legacy){var data=Data(address,legacy);Copy(image,address,data);Copy(image,ProjectileMotionStepCode.Hook,ProjectileMotionStepCode.Bridge(address+16+Prefix));Copy(image,ProjectileMotionStepCode.ReturnHook,ProjectileMotionStepCode.Bridge(address+16+Prefix+(legacy?ProjectileMotionStepCode.After:ProjectileMotionStepCode.CompactAfter)));}
  internal static ProjectileMotionAllocation Install(byte[] image,int address){
   Bin.Require(Find(image)==null&&RendererAllocation.Find(image)!=null,"Projectile motion already installed or renderer workspace missing.");
   Bin.Require(Bin.Matches(image,ProjectileMotionStepCode.Hook,ProjectileMotionStepCode.Native)&&Bin.Matches(image,ProjectileMotionStepCode.ReturnHook,ProjectileMotionStepCode.Fast),"Unmapped native projectile movement/fast phase.");
   Bin.Require(Bin.Matches(image,0x1323,ProjectileMotionStepCode.MovePrefix),"Unmapped native projectile velocity arithmetic.");
   byte[] data=Data(address);Bin.Require(image.Skip(address).Take(data.Length).All(v=>v==255),"Projectile motion destination must be reserved free ROM space.");foreach(var owned in EngineStorage.Owned(image))Bin.Require(address+Size<=owned.InitialAddress||address>=owned.InitialAddress+owned.Data.Length,"Projectile motion overlaps owned engine data.");
   var staged=(byte[])image.Clone();WriteReserved(staged,address);var result=Read(staged,address);Copy(image,0,staged);return result;
  }
  internal static int Rebase(EngineBlob blob,byte[] image,int address){
   Bin.Require(blob.Kind==Kind,"Invalid projectile motion relocation record.");var prior=ReadData(blob.Data,blob.MotionDataAddress==0?blob.InitialAddress:blob.MotionDataAddress);byte[] data=Data(address,prior.Legacy);int changes=0;var before=Bin.Slice(image,ProjectileMotionStepCode.Hook,16);Copy(blob.Data,0,data);blob.MotionDataAddress=address;Copy(image,address,data);Copy(image,ProjectileMotionStepCode.Hook,ProjectileMotionStepCode.Bridge(address+16+Prefix));Copy(image,ProjectileMotionStepCode.ReturnHook,ProjectileMotionStepCode.Bridge(address+16+Prefix+prior.After));for(int i=0;i<16;i++)if(before[i]!=image[ProjectileMotionStepCode.Hook+i])changes++;return changes;
  }
  internal static ProjectileMotionAllocation Relocate(byte[] image,int address){
   var current=Find(image);Bin.Require(current!=null,"No owned projectile motion to relocate.");if(address==current.Address)return current;Data(address,current.Legacy);int length=current.SizeBytes;Bin.Require(address+length<=current.Address||address>=current.Address+length,"Projectile motion relocation ranges overlap.");
   Bin.Require(image.Skip(address).Take(length).All(v=>v==255),"Projectile motion relocation destination is occupied.");foreach(var other in EngineStorage.Owned(image))if(other.InitialAddress!=current.Address)Bin.Require(address+length<=other.InitialAddress||address>=other.InitialAddress+other.Data.Length,"Projectile motion relocation overlaps engine data.");
   var staged=(byte[])image.Clone();for(int i=0;i<length;i++)staged[current.Address+i]=255;WriteReserved(staged,address,current.Legacy);var result=Read(staged,address);Copy(image,0,staged);return result;
  }
 }
}
