using System;using System.Linq;
namespace DoomSNESed {
 // rlsectors.a _RLDSDamageMaxExit2. The retail R1 value11 is both the
 // health comparison and the ExitLevel command. Keep those independent.
 // Caller R2..R10/R12/R13/R14 and ROMBR/RAMBR remain unchanged.
 public static class NativeSectorExitCode {
  public const int Hook=0x56a9,Window=18,Size=96;
  public static readonly byte[] Native="a0 20 3d a1 c6 51 40 a1 0b 61 06 04 01 3e a1 f4 9d 01".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Exit-sector helper must fit native bank5e.");var b=Enumerable.Repeat((byte)1,Window).ToArray();byte[] jump={0xf0,(byte)address,(byte)(address>>8),0xab,0x5e,0x3d,0x9b,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);byte[] relay={0xfb,0xa9,0xd6,0x9d,1};Buffer.BlockCopy(relay,0,b,12,relay.Length);return b;}
  public static byte[] Build(int address,int threshold){Bridge(address);Bin.Require(threshold>=1&&threshold<=127,"Exit-sector health threshold must be1..127.");var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);
   c.Emit(0xa0,32);c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MPPlayerObject"));c.Emit(0x51,0x40);c.Word(1,threshold);c.Emit(0x61);c.If(6,"keepPlaying");
   // The branch has its own one-byte NOP delay. Reload the command only
   // after testing subtraction flags; an IBT in the delay slot is unsafe.
   c.Emit(0xa1,11);c.Emit(EngineRamLayout.Retail.WordInstruction(true,1,"ExitLevel"));c.Jump("return");
   c.Mark("keepPlaying");c.Emit(0xa1,11);
   c.Mark("return");c.Word(0,0x8000+Hook+12);c.Emit(0xab,0,0xb0,0x3d,0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(used<=Size,"Exit-sector helper exceeds its reservation.");Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;return b;
  }
 }
}
