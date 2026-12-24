using System;
using System.Linq;
using System.Text;
namespace DoomSNESed {
 // Private format until settings, ownership registry and packing integration
 // are complete. All executable bytes are regenerated before acceptance.
 public sealed class PlayerSurfaceFrictionAllocation {
  public const int Kind=31,Prefix=32,RulesOffset=Prefix,CodeOffset=Prefix+512;
  static readonly byte[] tag=Encoding.ASCII.GetBytes("DSTSUR01");
  public int Address{get;private set;}public int Moving{get;private set;}public int Coasting{get;private set;}
  public bool Separate{get;private set;}public int[] Coefficients{get;private set;}public int Size{get;private set;}
  public static byte[] Encode(int address,int moving,int coasting,bool separate,int[] coefficients){
   Bin.Require(address>=0x1f0000&&address+16+CodeOffset<0x200000,"Surface friction allocation must fit bank5F.");
   var code=PlayerSurfaceFrictionProgramCode.Build((address+16+CodeOffset)&65535,moving,coasting,separate,coefficients);
   int length=CodeOffset+code.Length;Bin.Require(address+16+length<=0x200000,"Surface friction allocation exceeds bank5F.");
   var data=new byte[length];Buffer.BlockCopy(tag,0,data,0,8);Bin.W16(data,8,1);Bin.W16(data,10,moving);Bin.W16(data,12,coasting);Bin.W16(data,14,separate?1:0);Bin.W16(data,16,address+16);Bin.W16(data,18,length);Bin.W16(data,20,code.Length);
   for(int i=0;i<256;i++)Bin.W16(data,RulesOffset+i*2,coefficients[i]<0?65535:coefficients[i]);
   uint hash=2166136261;foreach(byte v in data.Skip(8).Take(8).Concat(data.Skip(RulesOffset).Take(512)))hash=unchecked((hash^v)*16777619);
   Bin.W16(data,24,(int)(hash&65535));Bin.W16(data,26,(int)(hash>>16));Buffer.BlockCopy(code,0,data,CodeOffset,code.Length);
   return EngineStorage.Wrap(data,Kind,31);
  }
  public static PlayerSurfaceFrictionAllocation ReadPayload(byte[] rom,int address){
   Bin.Require(rom!=null&&address>=0x1f0000&&address+16+CodeOffset<=Math.Min(rom.Length,0x200000),"Surface friction metadata outside bank5F.");
   int p=address+16,moving=Bin.U16(rom,p+10),coasting=Bin.U16(rom,p+12),flags=Bin.U16(rom,p+14);Bin.Require(flags<=1,"Unknown surface friction flags.");
   var rules=new int[256];for(int i=0;i<256;i++){int value=Bin.U16(rom,p+RulesOffset+i*2);Bin.Require(value==65535||value<=32767,"Invalid surface friction rule.");rules[i]=value==65535?-1:value;}
   byte[] expected=Encode(address,moving,coasting,flags!=0,rules);Bin.Require(address+expected.Length<=rom.Length&&Bin.Matches(rom,address,expected),"Surface friction metadata or executable differs.");
   return new PlayerSurfaceFrictionAllocation{Address=address,Moving=moving,Coasting=coasting,Separate=flags!=0,Coefficients=rules,Size=expected.Length};
  }
  public static byte[] Bridge(int address){return PlayerCoastingCode.Bridge(address+16+CodeOffset);}
  public static PlayerSurfaceFrictionAllocation Read(byte[] rom,int address){
   var result=ReadPayload(rom,address);Bin.Require(Bin.Matches(rom,PlayerCoastingCode.Hook,Bridge(address))&&rom[0x415]==0xf6&&Bin.U16(rom,0x416)==result.Moving,"Surface friction hook or global retention differs.");return result;
  }
  public static PlayerSurfaceFrictionAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||!Bin.Matches(rom,PlayerCoastingCode.Hook,new byte[]{0x21,0xb8,0xf0}))return null;
   int address=0x1f0000+Bin.U16(rom,PlayerCoastingCode.Hook+3)-16-CodeOffset;
   if(address<0x1f0000||address+24>0x200000)return null;
   bool tagged=Bin.Matches(rom,address+16,tag),header=Bin.Matches(rom,address,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(rom,address+8)==Kind;
   if(!tagged&&!header)return null;
   return Read(rom,address);
  }
  public static PlayerSurfaceFrictionAllocation InstallPrototype(byte[] rom,int address,int moving,int coasting,bool separate,int[] coefficients){
   Bin.Require(Find(rom)==null,"Surface friction is already installed.");PlayerMomentum.Verify(rom);PlayerSurfaceLookupCode.VerifyRetail(rom);
   byte[] data=Encode(address,moving,coasting,separate,coefficients);
   Bin.Require(address+data.Length<=rom.Length&&Enumerable.Range(address,data.Length).All(i=>rom[i]==255),"Surface friction destination is occupied.");
   var old=PlayerCoasting.Blob(rom);var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,address,data.Length);var bridge=Bridge(address);Buffer.BlockCopy(bridge,0,staged,PlayerCoastingCode.Hook,bridge.Length);Bin.W16(staged,0x416,moving);
   if(old!=null)for(int i=0;i<old.Data.Length;i++)staged[old.InitialAddress+i]=255;
   var result=Read(staged,address);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public static PlayerSurfaceFrictionAllocation RelocatePrototype(byte[] rom,int destination){
   var current=Find(rom);Bin.Require(current!=null,"Missing owned surface friction support.");if(destination==current.Address)return current;
   byte[] data=Encode(destination,current.Moving,current.Coasting,current.Separate,current.Coefficients);
   Bin.Require(destination+data.Length<=current.Address||destination>=current.Address+current.Size,"Surface friction relocation ranges overlap.");
   Bin.Require(destination+data.Length<=rom.Length&&Enumerable.Range(destination,data.Length).All(i=>rom[i]==255),"Surface friction relocation destination is occupied.");
   var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,destination,data.Length);var bridge=Bridge(destination);Buffer.BlockCopy(bridge,0,staged,PlayerCoastingCode.Hook,bridge.Length);
   for(int i=0;i<current.Size;i++)staged[current.Address+i]=255;
   var result=Read(staged,destination);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=31,Kind=Kind,Data=Encode(Address,Moving,Coasting,Separate,Coefficients),Pointers=new[]{PlayerCoastingCode.Hook+3}};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   var rules=new int[256];for(int i=0;i<256;i++){int v=Bin.U16(blob.Data,16+RulesOffset+i*2);rules[i]=v==65535?-1:v;}
   byte[] data=Encode(address,Bin.U16(blob.Data,26),Bin.U16(blob.Data,28),Bin.U16(blob.Data,30)!=0,rules);
   Bin.Require(data.Length==blob.Data.Length,"Surface relocation changed allocation size.");Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);
   byte[] bridge=Bridge(address);int changed=0;for(int i=0;i<bridge.Length;i++){if(source.Bytes[PlayerCoastingCode.Hook+i]!=bridge[i])changed++;target[PlayerCoastingCode.Hook+i]=bridge[i];}return changed;
  }
  internal static void ApplyGlobalProfile(Rom source,byte[] target,int moving,int coasting,bool separate){
   var current=Find(source.Bytes);Bin.Require(current!=null,"Missing surface friction profile.");
   byte[] data=Encode(current.Address,moving,coasting,separate,current.Coefficients);Bin.Require(data.Length==current.Size,"Global friction update changed surface allocation size.");
   for(int i=0;i<data.Length;i++){if(target[current.Address+i]!=data[i])source.Budget.EnginePatched++;target[current.Address+i]=data[i];}
  }
 }
}
