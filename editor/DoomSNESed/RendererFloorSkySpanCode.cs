using System.Collections.Generic;
namespace DoomSNESed {
 // Native sky sampling/episode wrap with one physical output pixel per loop.
 // R11=six-byte sky span; caller supplies physical RLMinPixX and framebuffer mode.
 // Sky textures remain native128 columns across256 physical pixels.
 public static class RendererFloorSkySpanCode {
  public static byte[] Build(int pc,EngineRamLayout symbols,int colourBank,int continuation,int horizonWord=-1,int scale=1){
   Bin.Require(symbols!=null&&pc>=0&&colourBank>=0&&colourBank<=127&&continuation>=0&&continuation<=65535,"Invalid sky span layout.");var b=new List<byte>(new byte[]{0x4b,0x1c,0x9e,0x09,0,1,0xdb,0xdb,0x4b,0x12,0xc0,0x9e,0x21,0xb0,0xdb,0xdb,0xdb,0xdb});
   Bin.Require(scale==1||scale==2,"Invalid floor sky pixel scale.");if(scale==2)b.AddRange(new byte[]{0x21,0x51,0x2c,0x5c});
   b.AddRange(new byte[]{0xa0,1,0x3f,0xdf});b.AddRange(symbols.WordInstruction(false,0,"ViewAngle"));b.AddRange(new byte[]{0x4f,0xd0,0x50,0x50,0xc0});b.AddRange(symbols.WordInstruction(false,4,"RLMinPixX"));if(scale==2)b.AddRange(new byte[]{0x24,0x54});b.AddRange(new byte[]{0x54,0x51,0x9e,0x16,0x3e,0x71,0x03,0x4d,0x03,0x62});
   if(horizonWord!=-1){Bin.Require(horizonWord>=0&&horizonWord<=510&&(horizonWord&1)==0,"Invalid sky horizon word.");b.AddRange(new byte[]{0x3d,0xa3,(byte)(horizonWord/2),0xa4,NativeLookProjectionCode.NativeHorizon,0x23,0x64,0x20,0x53});}
   b.AddRange(new byte[]{0xae,0x7f,0x2e,0x50});b.AddRange(symbols.WordInstruction(false,5,"EMNUM"));
   b.AddRange(new byte[]{0xf3,0x80,0,0xf4,0xff,0xbf,0xb5,0x03,0x03,0xa0,0,0x97,0x03,0x24,0x50,0xf5,0,0x80,0x25,0x50,0xbe,0x74,0x1e,0xc5});
   int loopAddress=b.Count;b.AddRange(new byte[]{0xfd,0,0});int loop=b.Count;b.AddRange(new byte[]{0xdf,0x4c,0x26,0x3f,0xc1});int skip=b.Count;b.AddRange(new byte[]{0x08,0,1,0xbe,0x53,0x74,0x1e,0xc5});int next=b.Count;b.AddRange(new byte[]{0x3c,1,0xa0,(byte)colourBank,0x3f,0xdf});int end=b.Count;b.AddRange(new byte[]{0xff,(byte)continuation,(byte)(continuation>>8),1});
   Bin.Require(pc+b.Count<=65536&&end-5<=127,"Sky span graph exceeds bounded placement.");b[4]=(byte)(end-5);b[loopAddress+1]=(byte)(pc+loop);b[loopAddress+2]=(byte)((pc+loop)>>8);b[skip+1]=(byte)(next-skip-2);return b.ToArray();
  }
 }
}
