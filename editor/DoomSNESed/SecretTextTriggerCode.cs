using System;using System.Linq;
namespace DoomSNESed {
 // Retail _RLDSSecret, after its already-found test. Source score state
 // proves R8 dead here: the caller immediately loads the Misc2 code bank.
 // Preserve sector discovery and NumSecrets; notify only the first entry.
 public static class SecretTextTriggerCode {
  public const int Hook=0x56f2,Entry=0x56ea,Size=96;
  public static readonly byte[] Native={0x3e,0xc2,0x3d,0x39,0x3d,0xa0,0x27,0xd0,0x9b,0x90};
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Secret notification must fit native bank5F.");return new byte[]{0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1,1,1};}
  public static byte[] Build(int address,int message,int duration){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&message>=1&&message<=255&&duration>=1&&duration<=32767,"Invalid secret notification context.");
   Bin.Require(EngineRamLayout.Retail.Address("NumSecrets")==0x4e,"Unmapped native secret counter.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Emit(0x3d,0x49,0x3e,0xc2,0x3d,0x39,0x3d,0xa0,0x27,0xd0,0x3e,0xa0,0x27);
   c.Word(0,message);c.Emit(0x3e,0xa0,0x0d);c.Word(0,0xffff);c.Emit(0x3e,0xa0,0x0e,0x3e,0xa0,0x0f);c.Word(0,duration);c.Emit(0x3e,0xa0,0x10);
   c.Emit(0x3d,0xa0,0x27,0xa8,0,0xbb,0x3d,0x98,1);
   c.Finish();byte[] main=c.Bytes.ToArray();Bin.Require(main.Length<=Size,"Secret notification exceeds native reservation.");var result=Enumerable.Repeat((byte)1,Size).ToArray();Buffer.BlockCopy(main,0,result,0,main.Length);return result;
  }
 }
}
