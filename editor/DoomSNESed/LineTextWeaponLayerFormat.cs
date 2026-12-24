using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Separate paired owner extends the text package without changing its
 // editable-text format. The predecessor view restores only the three
 // overlapped miscellaneous prefixes for validating the underlying package.
 public static class LineTextWeaponLayerFormat {
  public const int CodeKind=69,DataKind=70,CodeSize=1408,Draw=96,Return=960,Misc=1024,FrameOffset=32;
  public static readonly int[] Hooks={0x650d,0x6528,0x6549};
  static readonly byte[] Owner=Encoding.ASCII.GetBytes("DSTENG01"),CodeTag=Encoding.ASCII.GetBytes("DSTLTWC1"),DataTag=Encoding.ASCII.GetBytes("DSTLTWD1");
  public static byte[] Before(int strip){Bin.Require(strip>=0&&strip<3,"Unknown text/weapon strip.");return strip==0?new byte[]{0x3d,0xa0,0x10,0xe0,0x0b,0x0d,1,0xf0}:strip==1?new byte[]{0x3d,0xa0,0x10,0xe0,0x0b,0x0e,1,0xf0}:new byte[]{0x3d,0xa0,0x10,0xe0,0x0b,0x19,0xd0,0x3d};}
  static int U24(byte[] b,int at){return b[at]|b[at+1]<<8|b[at+2]<<16;}static void W24(byte[] b,int at,int n){b[at]=(byte)n;b[at+1]=(byte)(n>>8);b[at+2]=(byte)(n>>16);}
  public static byte[] Cpu(){return AutomapWeaponLayerFormat.Cpu(2);}
  public static byte[] Bridge(int address,int strip){int pc=address+Misc+strip*LineTextMiscCode.Size;return new byte[]{0xf0,(byte)pc,(byte)(pc>>8),0xa8,0x5f,0x3d,0x98,1};}
  public static byte[] BuildCode(int address,int data,int text,int mode,byte[] cpu,bool mirrored=false){
   Bin.Require(address>=0x1f0010&&address<=0x200000-CodeSize&&data>=0&&data<0x200000-FrameOffset&&text>=0x1f0010&&text<=0x200000-LineTextPackageFormat.CodeSize&&mode>=0&&mode<=3&&cpu!=null&&cpu.Length==26,"Invalid late text/weapon owner context.");
   Bin.Require(cpu.SequenceEqual(AutomapCycleCode.CpuNative)||cpu.SequenceEqual(AutomapCycleCode.Cpu())||cpu.SequenceEqual(Cpu()),"Unknown native weapon visibility predecessor.");
   var payload=new byte[CodeSize-16];Buffer.BlockCopy(CodeTag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,mode);W24(payload,12,data);W24(payload,16,text);payload[20]=26;Buffer.BlockCopy(cpu,0,payload,24,26);
   Action<int,byte[]> code=(at,bytes)=>Buffer.BlockCopy(bytes,0,payload,at-16,bytes.Length);
   code(Draw,AutomapWeaponDrawCode.Build(address+Draw,data+FrameOffset,(address+Return)&65535,0x5f,mirrored));
   int[] entries=Enumerable.Range(0,3).Select(i=>address+Misc+i*LineTextMiscCode.Size).ToArray();code(Return,LineTextMiscCode.ReturnCode(address+Return,entries));
   for(int strip=0;strip<3;strip++)code(Misc+strip*LineTextMiscCode.Size,LineTextMiscCode.Build(entries[strip],strip,address+Draw,text+LineTextPackageFormat.Selectors+strip*LineTextMessageCode.Size,mode));
   return EngineStorage.Wrap(payload,CodeKind,31);
  }
  public static byte[] BuildData(byte[] source,int address,int code){
   byte[] frames=AutomapWeaponFrameData.Build(source,address+FrameOffset);Bin.Require(address>=0&&address+FrameOffset+frames.Length<=0x200000&&(address&65535)+FrameOffset+frames.Length<=65536&&code>=0x1f0010&&code<=0x200000-CodeSize,"Late text/weapon draw lists exceed native ROM.");
   var payload=new byte[16+frames.Length];Buffer.BlockCopy(DataTag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,frames.Length);W24(payload,12,code);Buffer.BlockCopy(frames,0,payload,16,frames.Length);return EngineStorage.Wrap(payload,DataKind,address>>16);
  }
  public static int FindAddress(byte[] source){
   if(source==null||source.Length<0x200000||!Bin.Matches(source,Hooks[0]+3,new byte[]{0xa8,0x5f,0x3d,0x98,1})||source[Hooks[0]]!=0xf0)return -1;
   int address=0x1f0000+Bin.U16(source,Hooks[0]+1)-Misc;Bin.Require(address>=0x1f0010&&address<=0x200000-CodeSize&&Bin.Matches(source,address,Owner)&&Bin.U16(source,address+8)==CodeKind&&Bin.U16(source,address+10)==CodeSize-16&&Bin.U16(source,address+12)==31&&Bin.U16(source,address+14)==1&&Bin.Matches(source,address+16,CodeTag),"Invalid late text/weapon owner.");return address;
  }
  public static int Validate(byte[] source,int address){
   Bin.Require(FindAddress(source)==address&&Bin.U16(source,address+24)==1&&source[address+36]==26,"Late text/weapon ownership differs.");int data=U24(source,address+28),text=U24(source,address+32),mode=Bin.U16(source,address+26);byte[] cpu=Bin.Slice(source,address+40,26);
   Bin.Require(Bin.Matches(source,address,BuildCode(address,data,text,mode,cpu,MirrorMode.Active(source))),"Late text/weapon code differs.");var expected=BuildData(source,data,address);Bin.Require(Bin.Matches(source,data,expected),"Late text/weapon draw lists differ from current native artwork.");
   int textData=U24(source,text+28),back;byte[] body;LineTextPackageFormat.ReadData(source,textData,out back,out body);Bin.Require(back==text,"Late weapon owner references another text package.");
   for(int strip=0;strip<3;strip++)Bin.Require(Bin.Matches(source,Hooks[strip],Bridge(address,strip)),"Late text/weapon native entry differs.");Bin.Require(Bin.Matches(source,AutomapOverlay.CpuHook,Cpu()),"Late weapon OAM visibility differs.");return data;
  }
  public static byte[] PredecessorView(byte[] source){int address=FindAddress(source);if(address<0)return source;Validate(source,address);byte[] copy=(byte[])source.Clone();Buffer.BlockCopy(source,address+40,copy,AutomapOverlay.CpuHook,26);for(int strip=0;strip<3;strip++)Buffer.BlockCopy(Before(strip),0,copy,Hooks[strip],8);return copy;}
 }
}

