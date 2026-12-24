using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class CircleStrafeAllocation {
  public const int Kind=30,Prefix=32,PayloadSize=Prefix+CircleStrafeProgramCode.Size,Size=16+PayloadSize;
  static readonly byte[] tag=Encoding.ASCII.GetBytes("DSTCIR01");
  public int Address{get;private set;}public int Normal{get;private set;}public int Running{get;private set;}
  public bool Mirrored{get;private set;}public bool MouseYaw{get;private set;}public bool Enabled{get;private set;}public bool AlwaysRun{get;private set;}public bool RunEnabled{get;private set;}
  static void Range(byte[] rom,int address){Bin.Require(rom!=null&&rom.Length>=0x200000&&address>=0x1f0000&&address+Size<=0x200000,"Circle-strafe ownership exceeds bank5F.");}
  static void Copy(byte[] b,int p,byte[] data){Buffer.BlockCopy(data,0,b,p,data.Length);}
  internal static byte[] Data(int address,int normal,int running,bool enabled,bool alwaysRun,bool runEnabled,bool mouseYaw=false,bool mirrored=false){
   int p=address+16;var data=new byte[PayloadSize];Copy(data,0,tag);Bin.W16(data,8,mouseYaw?2:1);Bin.W16(data,10,normal);Bin.W16(data,12,running);Bin.W16(data,14,(enabled?1:0)|(alwaysRun?2:0)|(runEnabled?4:0)|(mouseYaw?8:0));Bin.W16(data,16,p);Bin.W16(data,18,PayloadSize);
   uint hash=2166136261;foreach(byte value in data.Skip(8).Take(8))hash=unchecked((hash^value)*16777619);Bin.W16(data,20,(int)(hash&65535));Bin.W16(data,22,(int)(hash>>16));
   Copy(data,Prefix,mouseYaw?MouseYawCode.Build(p+Prefix,normal,running,alwaysRun,runEnabled,enabled,mirrored):CircleStrafeProgramCode.Build(p+Prefix,normal,running,alwaysRun,runEnabled,enabled,mirrored));return EngineStorage.Wrap(data,Kind,31);
  }
  internal static void Hooks(byte[] rom,int address,bool enabled){Copy(rom,CircleStrafeProgramCode.Hook,CircleStrafeProgramCode.Bridge(address+16+Prefix));Copy(rom,CircleStrafeProgramCode.Restore,CircleStrafeProgramCode.RestoreCode());rom[0x226]=1;Bin.W16(rom,CircleStrafeTurnCode.ControllerMask,enabled?0xf3ff:0xf0ff);}
  public static CircleStrafeAllocation Read(byte[] rom,int address){
   Range(rom,address);int p=address+16,normal=Bin.U16(rom,p+10),running=Bin.U16(rom,p+12),flags=Bin.U16(rom,p+14);Bin.Require((flags&~15)==0,"Unknown circle-strafe flags.");bool enabled=(flags&1)!=0,always=(flags&2)!=0,run=(flags&4)!=0,mouse=(flags&8)!=0;
   Bin.Require(Bin.Matches(rom,address,Data(address,normal,running,enabled,always,run,mouse,MirrorMode.Active(rom))),"Circle-strafe ownership metadata/code differs.");
   Bin.Require(Bin.Matches(rom,CircleStrafeProgramCode.Hook,CircleStrafeProgramCode.Bridge(p+Prefix))&&Bin.Matches(rom,CircleStrafeProgramCode.Restore,CircleStrafeProgramCode.RestoreCode())&&Bin.Matches(rom,0x225,new byte[]{5,1,0x90})&&Bin.U16(rom,CircleStrafeTurnCode.ControllerMask)==(enabled?0xf3ff:0xf0ff),"Circle-strafe hook/controller data differs.");
   return new CircleStrafeAllocation{Address=address,Normal=normal,Running=running,Enabled=enabled,AlwaysRun=always,RunEnabled=run,MouseYaw=mouse,Mirrored=MirrorMode.Active(rom)};
  }
  public static CircleStrafeAllocation Find(byte[] rom){
   int h=CircleStrafeProgramCode.Hook;if(rom==null||rom.Length<0x200000||!Bin.Matches(rom,h,new byte[]{0x23,0xb8,0xf0}))return null;
   int address=0x1f0000+Bin.U16(rom,h+3)-Prefix-16;Bin.Require(address>=0x1f0000&&address+Size<=0x200000&&(Bin.Matches(rom,address+16,tag)||Bin.Matches(rom,address,Encoding.ASCII.GetBytes("DSTENG01"))),"Unrecognized circle-strafe ownership.");return Read(rom,address);
  }
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=31,Kind=Kind,Data=Data(Address,Normal,Running,Enabled,AlwaysRun,RunEnabled,MouseYaw,Mirrored),Pointers=new[]{CircleStrafeProgramCode.Hook+3}};}
  static void Free(byte[] rom,int address){Range(rom,address);Bin.Require(Enumerable.Range(address,Size).All(i=>rom[i]==255)&&!EngineStorage.Owned(rom).Any(b=>address<b.InitialAddress+b.Data.Length&&address+Size>b.InitialAddress),"Circle-strafe destination is occupied.");}
  public static CircleStrafeAllocation Install(byte[] rom,int address,int normal,int running,bool alwaysRun=false,bool runEnabled=true,bool mouseYaw=false,bool enabled=true){
   Bin.Require(Find(rom)==null,"Circle-strafe support already installed.");Free(rom,address);var staged=(byte[])rom.Clone();CircleStrafeProgramCode.InstallPrototype(staged,address+16+Prefix,normal,running,alwaysRun,runEnabled);Copy(staged,address,Data(address,normal,running,enabled,alwaysRun,runEnabled,mouseYaw,MirrorMode.Active(rom)));Hooks(staged,address,enabled);var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  public static CircleStrafeAllocation Update(byte[] rom,bool enabled,int normal,int running,bool alwaysRun=false,bool runEnabled=true){
   var current=Find(rom);Bin.Require(current!=null,"Missing owned circle-strafe support.");var staged=(byte[])rom.Clone();Copy(staged,current.Address,Data(current.Address,normal,running,enabled,alwaysRun,runEnabled,current.MouseYaw,current.Mirrored));Hooks(staged,current.Address,enabled);var result=Read(staged,current.Address);Copy(rom,0,staged);return result;
  }
  public static CircleStrafeAllocation SetMouseYaw(byte[] rom,bool enabled){var current=Find(rom);Bin.Require(current!=null,"Missing owned turn support.");var staged=(byte[])rom.Clone();Copy(staged,current.Address,Data(current.Address,current.Normal,current.Running,current.Enabled,current.AlwaysRun,current.RunEnabled,enabled,current.Mirrored));Hooks(staged,current.Address,current.Enabled);var result=Read(staged,current.Address);Copy(rom,0,staged);return result;}
  public static CircleStrafeAllocation Relocate(byte[] rom,int destination){
   var current=Find(rom);Bin.Require(current!=null,"Missing owned circle-strafe support.");if(destination==current.Address)return current;Bin.Require(destination+Size<=current.Address||destination>=current.Address+Size,"Circle-strafe relocation ranges overlap.");Free(rom,destination);var staged=(byte[])rom.Clone();Copy(staged,destination,Data(destination,current.Normal,current.Running,current.Enabled,current.AlwaysRun,current.RunEnabled,current.MouseYaw,current.Mirrored));Hooks(staged,destination,current.Enabled);for(int i=0;i<Size;i++)staged[current.Address+i]=255;var result=Read(staged,destination);Copy(rom,0,staged);return result;
  }
  internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
   int normal=Bin.U16(blob.Data,26),running=Bin.U16(blob.Data,28),flags=Bin.U16(blob.Data,30);var rebased=Data(address,normal,running,(flags&1)!=0,(flags&2)!=0,(flags&4)!=0,(flags&8)!=0,MirrorMode.Active(target));Buffer.BlockCopy(rebased,0,blob.Data,0,rebased.Length);Copy(target,address,blob.Data);byte[] bridge=CircleStrafeProgramCode.Bridge(address+16+Prefix);int changed=0;for(int i=0;i<bridge.Length;i++)if(source.Bytes[CircleStrafeProgramCode.Hook+i]!=bridge[i])changed++;Hooks(target,address,(flags&1)!=0);return changed;
  }
 }
}
