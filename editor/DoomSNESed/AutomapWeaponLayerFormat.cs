using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Paired codec. Allocation/compiler registration is deliberately separate:
 // a draw pass is never enabled by merely hiding the native OAM weapon.
 public static class AutomapWeaponLayerFormat {
  public const int CodeKind=65,DataKind=66,CodePrefix=32,DataPrefix=16,CodeOffset=48,DataOffset=32,CodeSize=CodeOffset+AutomapWeaponDrawCode.Size;
  static readonly byte[] CodeTag=Encoding.ASCII.GetBytes("DSTAMW01"),DataTag=Encoding.ASCII.GetBytes("DSTAWD01"),OwnerTag=Encoding.ASCII.GetBytes("DSTENG01");
  static readonly byte[] Tail={0x3d,0x4c,0xa0,1,0x3d,0x4e,0xff,0x60,0xea,1};
  static int U24(byte[] b,int p){return b[p]|b[p+1]<<8|b[p+2]<<16;}
  static void W24(byte[] b,int p,int n){b[p]=(byte)n;b[p+1]=(byte)(n>>8);b[p+2]=(byte)(n>>16);}
  static void Mode(int mode,int colour){Bin.Require(mode>=1&&mode<=3&&colour>=0&&colour<=255,"Invalid weapon/map layer mode or background colour.");}
  public static byte[] BuildCode(int address,int dataAddress,int mode,int colour,bool mirrored=false){
   Mode(mode,colour);Bin.Require(address>=0x1f0000&&address<=0x200000-CodeSize&&dataAddress>=0&&dataAddress<0x200000-DataOffset,"Weapon/map layer allocation exceeds native ROM.");
   var payload=new byte[CodePrefix+AutomapWeaponDrawCode.Size];Buffer.BlockCopy(CodeTag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,mode);Bin.W16(payload,12,AutomapWeaponDrawCode.Size);W24(payload,16,dataAddress);payload[20]=(byte)colour;Buffer.BlockCopy(AutomapWeaponDrawCode.Build(address+CodeOffset,dataAddress+DataOffset,mirrored:mirrored),0,payload,CodePrefix,AutomapWeaponDrawCode.Size);return EngineStorage.Wrap(payload,CodeKind,31);
  }
  public static byte[] BuildData(byte[] source,int address,int codeAddress){
   Bin.Require(address>=0&&address<0x200000-DataOffset&&codeAddress>=0x1f0000&&codeAddress<=0x200000-CodeSize,"Weapon/map layer allocation exceeds native ROM.");var frames=AutomapWeaponFrameData.Build(source,address+DataOffset);Bin.Require((address&65535)+DataOffset+frames.Length<=65536,"Weapon/map frame owner crosses a native ROM bank.");var payload=new byte[DataPrefix+frames.Length];Buffer.BlockCopy(DataTag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,frames.Length);W24(payload,12,codeAddress);return DataBody(payload,frames,address>>16);
  }
  static byte[] DataBody(byte[] payload,byte[] frames,int bank){Buffer.BlockCopy(frames,0,payload,DataPrefix,frames.Length);return EngineStorage.Wrap(payload,DataKind,bank);}
  static int ClearTail(int mode,int colour){var plain=mode==3?AutomapBackground.BuildCycle(colour):AutomapOverlayCode.Clear(colour);var positions=Enumerable.Range(0,107-Tail.Length+1).Where(p=>Bin.Matches(plain,p,Tail)).ToArray();Bin.Require(positions.Length==1,"Native retained-background entry differs.");return positions[0];}
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0000&&address<=0x200000-CodeSize,"Weapon/map layer bridge escapes native code bank.");int entry=address+CodeOffset;return new byte[]{0xf0,(byte)entry,(byte)(entry>>8),0xa8,0x5f,0x3d,0x98,1};}
  public static byte[] Clear(int address,int mode,int colour){
   Mode(mode,colour);var clear=mode==3?AutomapBackground.BuildCycle(colour):AutomapOverlayCode.Clear(colour);int p=ClearTail(mode,colour);var bridge=Bridge(address);Buffer.BlockCopy(bridge,0,clear,p,bridge.Length);clear[p+8]=clear[p+9]=1;Buffer.BlockCopy(Encoding.ASCII.GetBytes(mode==3?"DSTAWC01":"DSTAWL01"),0,clear,107,8);clear[117]=(byte)mode;return clear;
  }
  public static byte[] Cpu(int mode){Mode(mode,0);var cpu=(byte[])AutomapCycleCode.CpuNative.Clone();if(mode==2){cpu[0]=0xa9;cpu[1]=1;cpu[2]=0xea;}return cpu;}
  public static int FindAddress(byte[] source){
   if(source==null||source.Length<0x200000||RomLayout.SourceBuilt(source))return -1;int p=AutomapBackground.Start;bool cycle=Bin.Matches(source,p+107,Encoding.ASCII.GetBytes("DSTAWC01")),overlay=Bin.Matches(source,p+107,Encoding.ASCII.GetBytes("DSTAWL01"));if(!cycle&&!overlay)return -1;int mode=source[p+117],colour=source[p+115];Mode(mode,colour);Bin.Require(cycle==(mode==3),"Weapon/map layer clear marker disagrees with its mode.");int tail=p+ClearTail(mode,colour),address=0x1f0000+Bin.U16(source,tail+1)-CodeOffset;Bin.Require(Bin.Matches(source,p,Clear(address,mode,colour)),"Weapon/map layer clear code differs.");return address;
  }
  public static int Validate(byte[] source,int address,bool hooks){
   Bin.Require(source!=null&&source.Length>=0x200000&&address>=0x1f0000&&address<=0x200000-CodeSize,"Weapon/map code owner exceeds native ROM.");Bin.Require(Bin.Matches(source,address,OwnerTag)&&Bin.U16(source,address+8)==CodeKind&&Bin.U16(source,address+10)==CodeSize-16&&Bin.U16(source,address+12)==31&&Bin.U16(source,address+14)==1&&Bin.Matches(source,address+16,CodeTag),"Invalid weapon/map code owner.");int mode=Bin.U16(source,address+26),colour=source[address+36],dataAddress=U24(source,address+32);Bin.Require(Bin.Matches(source,address,BuildCode(address,dataAddress,mode,colour,MirrorMode.Active(source))),"Weapon/map code differs from canonical native code.");
   var expected=BuildData(source,dataAddress,address);Bin.Require(dataAddress<=source.Length-expected.Length&&(dataAddress&65535)+expected.Length<=65536&&Bin.Matches(source,dataAddress,expected),"Weapon/map frame owner differs from native graphics or code linkage.");
   if(hooks)Bin.Require(FindAddress(source)==address&&Bin.Matches(source,AutomapOverlay.CpuHook,LineTextWeaponLayerFormat.FindAddress(source)>=0?Cpu(2):Cpu(mode)),"Weapon/map native clear or CPU display hook differs.");return dataAddress;
  }
 }
}
