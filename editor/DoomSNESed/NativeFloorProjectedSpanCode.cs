using System;
namespace DoomSNESed {
 // Combined 3D projection and texture sampling; native stream dispatch is separate.
 // Caller supplies a disjoint 32-byte RAM argument block, opaque8bpp POR and SCBR.
 // Words: height,slope,sin,cos,viewX,viewY,globalX-108,localX,Y,count,
 // shadeRow,textureOffset,textureBank,paletteBank,savedReturn,reserved.
 // Only savedReturn is written. R1/R2 and R3..R10 follow sampler output ABI;
 // R11 returns to caller, R12 is remaining count; all other registers scratch.
 public static class NativeFloorProjectedSpanCode {
  public const int EntrySize=512,Coordinates=EntrySize,Texture=Coordinates+NativeFloorCoordinatesCode.Size,Size=Texture+NativeFloorTextureSpanCode.Size,ArgumentBytes=32;
  public static byte[] Build(int address,int arguments,int scale){
   Bin.Require(address>=0x1e0000&&address+Size<=0x1f0000&&arguments>=0&&arguments+ArgumentBytes<=65536&&(arguments&1)==0,"Invalid projected floor span placement or arguments.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Word(1,arguments+28);c.Emit(0xbb,0x31); // preserve caller return across both calls
   c.Word(7,arguments);
   for(int r=0;r<=6;r++){c.Emit((byte)(0x10+r),0x47);if(r!=6)c.Emit(0xd7,0xd7);}
   c.Call("coordinates","projected");
   c.Emit(0x25,0xb2,0x26,0xb3,0x23,0xb0,0x24,0xb1);
   c.Word(0,arguments+14);
   foreach(int r in new[]{1,2,12,7,8,9,10}){c.Emit((byte)(0x10+r),0x40);if(r!=10)c.Emit(0xd0,0xd0);}
   c.Call("texture","drawn");
   c.Word(0,arguments+28);c.Emit(0x1b,0x40,0x9b,1);
   Bin.Require(c.Bytes.Count<=EntrySize,"Projected floor entry exceeds its fixed layout.");
   while(c.Bytes.Count<Coordinates)c.Emit(1);c.Mark("coordinates");c.Emit(NativeFloorCoordinatesCode.Build(address+Coordinates));
   c.Mark("texture");c.Emit(NativeFloorTextureSpanCode.Build(address+Texture,scale));c.Finish();
   return c.Bytes.ToArray();
  }
 }
}
