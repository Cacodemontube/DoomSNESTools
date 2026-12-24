using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 public sealed class SculpturedIntroAllocation {
  public const int CodeKind=55,ArtKind=56,Hook=0xeffe3,Prefix=32,ArtPrefix=16,CodeSize=16+Prefix+SculpturedIntroProgram.CodeBytes,ArtSize=16+ArtPrefix+SculpturedIntroProgram.ArtBytes;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTSCL01"),SoundTag=Encoding.ASCII.GetBytes("DSTSCL02"),ArtTag=Encoding.ASCII.GetBytes("DSTSCR01");
  public static readonly byte[] Native={0x22,0x12,0xff,0x4e};
  public int CodeAddress{get;private set;}public int ArtAddress{get;private set;}public bool Enabled{get;private set;}public bool Sound{get;private set;}
  static int Read32(byte[] b,int at){return Bin.U16(b,at)|(Bin.U16(b,at+2)<<16);}static void Write32(byte[] b,int at,int value){Bin.W16(b,at,value);Bin.W16(b,at+2,value>>16);}
  static void Range(int code,int art){Bin.Require(code>=0x1f0000&&code+CodeSize<=0x200000&&art>=0&&art+ArtSize<=0x200000&&(art&65535)+ArtSize<=65536&&(code+CodeSize<=art||art+ArtSize<=code),"Sculptured intro allocations overlap or exceed native banks.");Bin.Require(code+CodeSize<=GameplayHudLayout.LoaderHook||code>=GameplayHudLayout.LoaderHook+15,"Sculptured intro overlaps the native engine loader.");}
  // V1 is kept byte-exact. V2 stores the art pointer and enabled flag in
  // 15 bytes. The two restored driver calls use the 17 bytes this frees.
  static int Header(bool sound){return sound?Prefix-SculpturedIntroProgram.SoundBytes:Prefix;}
  public static byte[] CodeData(int code,int art,bool enabled,bool sound=false){
   Range(code,art);
   int header=Header(sound);
   var payload=new byte[Prefix+SculpturedIntroProgram.CodeBytes];
   if(sound){
    SoundTag.CopyTo(payload,0);Write32(payload,8,art);Bin.W16(payload,12,enabled?1:0);
   }else{
    Tag.CopyTo(payload,0);Bin.W16(payload,8,1);Bin.W16(payload,10,enabled?1:0);Write32(payload,12,art);
    Write32(payload,16,code);Write32(payload,20,SculpturedIntroProgram.CodeBytes);Write32(payload,24,SculpturedIntroProgram.ArtBytes);
   }
   SculpturedIntroProgram.Build(code+16+header,art+16+ArtPrefix,enabled,sound).CopyTo(payload,header);
   return EngineStorage.Wrap(payload,CodeKind,31);
  }
  public static byte[] ArtData(int code,int art){Range(code,art);var payload=new byte[ArtPrefix+SculpturedIntroProgram.ArtBytes];Buffer.BlockCopy(ArtTag,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,SculpturedIntroProgram.ArtBytes);Write32(payload,12,code);Buffer.BlockCopy(SculpturedIntroProgram.Artwork(),0,payload,ArtPrefix,SculpturedIntroProgram.ArtBytes);return EngineStorage.Wrap(payload,ArtKind,art>>16);}
  public static byte[] Bridge(int address,bool sound=false){
   Bin.Require(address>=0x1f0000&&address+CodeSize<=0x200000,"Sculptured intro bridge exceeds native CPU bank 5F.");
   int entry=address+16+Header(sound);
   return new byte[]{0x22,(byte)entry,(byte)(entry>>8),0x5f};
  }
  public static SculpturedIntroAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||Bin.Matches(rom,Hook,Native)||rom[Hook]!=0x22||rom[Hook+3]!=0x5f)return null;
   int entry=0x1f0000+Bin.U16(rom,Hook+1);
   bool sound=Bin.Matches(rom,entry-Header(true),SoundTag);
   int code=entry-16-Header(sound);
   if(code<0x1f0000||code+CodeSize>0x200000||!Bin.Matches(rom,code+16,sound?SoundTag:Tag))return null;
   int art=Read32(rom,code+16+(sound?8:12)),enabled=Bin.U16(rom,code+16+(sound?12:10));
   Range(code,art);
   Bin.Require(enabled<=1&&Bin.Matches(rom,code,CodeData(code,art,enabled!=0,sound))&&Bin.Matches(rom,art,ArtData(code,art))&&Bin.Matches(rom,Hook,Bridge(code,sound)),"Sculptured intro ownership, artwork or executable differs.");
   return new SculpturedIntroAllocation{CodeAddress=code,ArtAddress=art,Enabled=enabled!=0,Sound=sound};
  }
  public EngineBlob[] Blobs(){return new[]{
   new EngineBlob{InitialAddress=CodeAddress,RequiredBank=31,Kind=CodeKind,Data=CodeData(CodeAddress,ArtAddress,Enabled,Sound),Pointers=new[]{Hook+1}},
   new EngineBlob{InitialAddress=ArtAddress,RequiredBank=-1,Kind=ArtKind,Data=ArtData(CodeAddress,ArtAddress),Pointers=new[]{CodeAddress+16+(Sound?8:12)}}};}
  public static int Hooks(byte[] target,int address,bool sound=false){
   byte[] bridge=Bridge(address,sound);int changed=0;
   for(int i=0;i<bridge.Length;i++){if(target[Hook+i]!=bridge[i])changed++;target[Hook+i]=bridge[i];}
   return changed;
  }
 }
}
