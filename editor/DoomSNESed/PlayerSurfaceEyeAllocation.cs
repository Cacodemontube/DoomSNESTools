using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Versioned live-eye ownership, including stance-aware crouch composition.
 public sealed class PlayerSurfaceEyeAllocation {
  public const int Kind=32,Prefix=32,DepthOffset=Prefix,CodeOffset=Prefix+256;
  static readonly byte[] tag=Encoding.ASCII.GetBytes("DSTWTR01"),header=Encoding.ASCII.GetBytes("DSTENG01");
  public int Address{get;private set;}public int Size{get;private set;}public bool CrouchTarget{get;private set;}public int ViewHeight{get;private set;}public bool CeilingClamp{get;private set;}public int[] Depths{get;private set;}
  public static byte[] Encode(int address,int[] depths,bool crouchTarget,int viewHeight=42){
   return EncodeOwned(address,depths,crouchTarget,viewHeight,viewHeight>42);
  }
  static byte[] EncodeOwned(int address,int[] depths,bool crouchTarget,int viewHeight,bool clamp){
   Bin.Require(address>=0x1f0000&&address+16+CodeOffset<0x200000,"Surface eye allocation must use bank5F.");
   int pc=(address+16+CodeOffset)&65535;byte[] normal=PlayerSurfaceEyeProgramCode.Build(pc,depths,false,true,viewHeight,clamp),code=crouchTarget?PlayerSurfaceEyeProgramCode.Build(pc,depths,true,true,viewHeight,clamp):normal;
   int length=CodeOffset+normal.Length;Bin.Require(code.Length<=normal.Length&&address+16+length<=0x200000,"Surface eye allocation exceeds bank5F.");
   var data=new byte[length];Buffer.BlockCopy(tag,0,data,0,8);Bin.W16(data,8,clamp?3:viewHeight==42?1:2);if(viewHeight!=42)Bin.W16(data,24,viewHeight);Bin.W16(data,10,crouchTarget?1:0);Bin.W16(data,12,address+16);Bin.W16(data,14,length);Bin.W16(data,16,code.Length);Bin.W16(data,18,256);
   for(int i=0;i<256;i++)data[DepthOffset+i]=(byte)depths[i];uint hash=2166136261;foreach(byte v in data.Skip(8).Take(4).Concat(viewHeight==42?Enumerable.Empty<byte>():data.Skip(24).Take(2)).Concat(data.Skip(DepthOffset).Take(256)))hash=unchecked((hash^v)*16777619);Bin.W16(data,20,(int)(hash&65535));Bin.W16(data,22,(int)(hash>>16));
   for(int i=CodeOffset;i<data.Length;i++)data[i]=1;Buffer.BlockCopy(code,0,data,CodeOffset,code.Length);return EngineStorage.Wrap(data,Kind,31);
  }
  public static PlayerSurfaceEyeAllocation ReadPayload(byte[] rom,int address){
   Bin.Require(rom!=null&&address>=0x1f0000&&address+16+CodeOffset<=Math.Min(rom.Length,0x200000),"Surface eye metadata outside bank5F.");int p=address+16,flags=Bin.U16(rom,p+10);Bin.Require(flags<=1,"Unknown surface eye flags.");var depths=new int[256];for(int i=0;i<256;i++)depths[i]=rom[p+DepthOffset+i];int version=Bin.U16(rom,p+8);Bin.Require(version==1||version==2||version==3,"Unknown player eye format version.");int height=version==1?42:Bin.U16(rom,p+24);byte[] expected=EncodeOwned(address,depths,flags!=0,height,version==3);Bin.Require(address+expected.Length<=rom.Length&&Bin.Matches(rom,address,expected),"Surface eye metadata or executable differs.");return new PlayerSurfaceEyeAllocation{Address=address,Size=expected.Length,CrouchTarget=flags!=0,ViewHeight=height,CeilingClamp=version==3,Depths=depths};
  }
  public static byte[] Bridge(int address){return PlayerSurfaceEyeProgramCode.Bridge(address+16+CodeOffset);}
  public static PlayerSurfaceEyeAllocation Read(byte[] rom,int address){var result=ReadPayload(rom,address);Bin.Require(Bin.Matches(rom,PlayerSurfaceEyeProgramCode.Hook,Bridge(address))&&Bin.Matches(rom,0x392,new byte[]{0xb1,0x90,0x3d,0xa0,0x16}),"Surface eye hook/death continuation differs.");return result;}
  public static PlayerSurfaceEyeAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||rom[PlayerSurfaceEyeProgramCode.Hook]!=0xf0)return null;int address=0x1f0000+Bin.U16(rom,PlayerSurfaceEyeProgramCode.Hook+1)-16-CodeOffset;if(address<0x1f0000||address+24>0x200000)return null;
   if(!Bin.Matches(rom,address+16,tag)&&!(Bin.Matches(rom,address,header)&&Bin.U16(rom,address+8)==Kind))return null;return Read(rom,address);
  }
  public static PlayerSurfaceEyeAllocation InstallPrototype(byte[] rom,int address,int[] depths,bool crouchTarget){
   Bin.Require(Find(rom)==null,"Surface eye support already installed.");byte[] data=Encode(address,depths,crouchTarget);Bin.Require(address+data.Length<=rom.Length&&Enumerable.Range(address,data.Length).All(i=>rom[i]==255),"Surface eye destination occupied.");var staged=(byte[])rom.Clone();PlayerSurfaceEyeProgramCode.InstallPrototype(staged,address+16+CodeOffset,depths,crouchTarget);Buffer.BlockCopy(data,0,staged,address,data.Length);var result=Read(staged,address);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public static PlayerSurfaceEyeAllocation RelocatePrototype(byte[] rom,int destination){
   var current=Find(rom);Bin.Require(current!=null,"Missing owned surface eye support.");if(destination==current.Address)return current;byte[] data=EncodeOwned(destination,current.Depths,current.CrouchTarget,current.ViewHeight,current.CeilingClamp);Bin.Require(destination+data.Length<=current.Address||destination>=current.Address+current.Size,"Surface eye relocation overlaps its source.");Bin.Require(destination+data.Length<=rom.Length&&Enumerable.Range(destination,data.Length).All(i=>rom[i]==255),"Surface eye relocation destination occupied.");var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,destination,data.Length);byte[] bridge=Bridge(destination);Buffer.BlockCopy(bridge,0,staged,PlayerSurfaceEyeProgramCode.Hook,bridge.Length);for(int i=0;i<current.Size;i++)staged[current.Address+i]=255;var result=Read(staged,destination);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public static bool MatchesEyeTarget(byte[] rom,bool crouch){var current=Find(rom);return current==null?Bin.Matches(rom,PlayerCrouchEyeCode.Eye,crouch?new byte[]{0x21,0xb7}:new byte[]{0xa1,42}):current.CrouchTarget==crouch;}
  public static PlayerSurfaceEyeAllocation RewriteStance(byte[] rom,int address,bool crouch){
   // Read the exact payload independently of its temporarily displaced hook.
   // This is used only while a verified crouch transition writes that hook.
   var current=ReadPayload(rom,address);byte[] data=EncodeOwned(address,current.Depths,crouch,current.ViewHeight,current.CeilingClamp);Bin.Require(data.Length==current.Size,"Surface stance changed allocation size.");var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,address,data.Length);byte[] bridge=Bridge(address);Buffer.BlockCopy(bridge,0,staged,PlayerSurfaceEyeProgramCode.Hook,bridge.Length);var result=Read(staged,address);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=31,Kind=Kind,Data=EncodeOwned(Address,Depths,CrouchTarget,ViewHeight,CeilingClamp),Pointers=new[]{PlayerSurfaceEyeProgramCode.Hook+1}};}
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   var depths=new int[256];for(int i=0;i<256;i++)depths[i]=blob.Data[16+DepthOffset+i];byte[] data=EncodeOwned(address,depths,Bin.U16(blob.Data,26)!=0,Bin.U16(blob.Data,24)==1?42:Bin.U16(blob.Data,40),Bin.U16(blob.Data,24)==3);Bin.Require(data.Length==blob.Data.Length,"Surface eye relocation changed size.");Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);byte[] bridge=Bridge(address);int changed=0;for(int i=0;i<bridge.Length;i++){if(source.Bytes[PlayerSurfaceEyeProgramCode.Hook+i]!=bridge[i])changed++;target[PlayerSurfaceEyeProgramCode.Hook+i]=bridge[i];}return changed;
  }
 }
}
