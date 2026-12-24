using System;using System.Linq;
namespace DoomSNESed {
 // The retail ROM indexes a40-word speed table using elapsed VBlanks without
 // checking its bounds. Slow native jobs can otherwise read opcodes as physics
 // multipliers. Keep every supported0..39 value exact; saturate only overflow.
 internal static class AutomapFrameTimingGuard {
  internal const int Hook=0x5578,Return=0xd586,Table=0x558e,Size=64;
  internal static readonly byte[] Native={0xb7,0x57,0xf1,0x8e,0xd5,0x1e,0x51,0xef,0xde,0x3d,0xef,0x3e,0xa0,4};
  internal static void VerifyNative(byte[] rom){
   Bin.Require(Bin.Matches(rom,Hook,Native),"Unrecognized native frame-timing lookup.");VerifyTable(rom);
  }
  internal static void VerifyTable(byte[] rom){
   Bin.Require(Bin.Matches(rom,Hook-4,new byte[]{0xa0,0,0x3f,0xdf}),"Unrecognized native frame-timing bank setup.");
   for(int n=0;n<40;n++)Bin.Require(Bin.U16(rom,Table+n*2)==n*256/3,"Unrecognized native frame-timing table.");
  }
  internal static void VerifyOwned(byte[] rom,int payload,int timing=AutomapLivePolygonHookCode.Timing){VerifyTable(rom);Bin.Require(FrameTimingProtection.Find(rom)!=null||Bin.Matches(rom,Hook,Bridge(payload+timing)),"Automap timing guard does not reference its owner.");}
  internal static int Point(byte[] rom,int payload,int timing=AutomapLivePolygonHookCode.Timing){if(FrameTimingProtection.Find(rom)!=null)return 0;var b=Bridge(payload+timing);int changed=0;for(int i=0;i<b.Length;i++){if(rom[Hook+i]!=b[i])changed++;rom[Hook+i]=b[i];}return changed;}
  internal static byte[] Bridge(int address){
   Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Frame-timing guard exceeds native bank5E.");var b=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] j={0xf0,(byte)address,(byte)(address>>8),0xa8,0x5e,0x3d,0x98,1};Buffer.BlockCopy(j,0,b,0,j.Length);return b;
  }
  internal static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Frame-timing guard crosses bank.");var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2,0xb7,0x57);c.Word(1,80);c.Emit(0xb0,0x3f,0x61);c.If(12,"bounded");c.Word(0,78);
   c.Mark("bounded");c.Word(1,0xd58e);c.Emit(0x1e,0x51,0xef,0xde,0x3d,0xef,0x3e,0xa0,4);c.Word(0,Return);c.Emit(0xa8,0,0x3d,0x98,1);Bin.Require(c.Bytes.Count<=Size,"Frame-timing guard exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
