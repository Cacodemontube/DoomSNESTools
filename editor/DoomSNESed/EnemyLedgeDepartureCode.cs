using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private departure prototype. R0/R6/R11 are native scratch at StepHook;
 // R1,R2,R3,R5,R7..R14 preserved except R11; R4 may become current Z only
 // when an allowed actor is below a high edge and moving away from its plane.
 public static class EnemyLedgeDepartureCode {
  public const int Size=512,StepHook=0x2792,Entry=224,Return=232;
  static void Check(int p,int mask){Bin.Require(p>=0x1f0010&&p<=0x1ffe00&&mask>=0&&mask<=511,"Invalid ledge departure layout.");}
  public static byte[] Build(int p,int mask){
   return BuildCore(p,mask,false);
  }
  public static byte[] BuildCompact(int p,int mask){return BuildCore(p,mask,true);}
  static byte[] BuildCore(int p,int mask,bool compact){
   int size=compact?192:Size,settings=compact?176:496;Bin.Require(((p>>16)==31||compact&&(p>>16)==30)&&(p&65535)>=16&&(p&65535)+size<=65536&&mask>=0&&mask<=511,"Invalid ledge departure layout.");var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Emit(0xb4,0x61,0xa6,25,0x3f,0x66);c.If(7,"native");
   c.Emit(0x3d,0xa0,0x8e,0x3e,0x55,0x16,0x3d,0x40);
   for(int i=0;i<9;i++)if((mask&(1<<i))!=0){c.Emit(0xa0,(byte)(6+i),0xb6,0x3f,0x60);c.If(9,"direction");}c.Jump("native");
   c.Mark("direction");c.Emit(0x24,0xb1); // Save original ObjectZ in R4; high floor remains in RAM at R2.
   c.Emit(0xba,0x11,0x68,0x26,0xb5,0x21,0x9f); // (attemptY-currentY)*oriented plane normalY.
   c.Emit(0xb9,0x67,0x26,0xb3,0x9f,0x51); // X component plus Y component.
   c.If(10,"restore");
   c.Emit(0x21,0xb4);c.Jump("return"); // Native oriented normals face the plane: negative dot moves away.
   c.Mark("restore");c.Emit(0x21,0xb4,0x14,0x42);
   c.Mark("native");
   c.Mark("return");c.Word(0,0x9b8f+Return);c.Emit(0xab,0,0x3d,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=settings,"Ledge departure overlaps metadata.");var b=Enumerable.Repeat((byte)1,size).ToArray();Buffer.BlockCopy(c.Bytes.ToArray(),0,b,0,c.Bytes.Count);Buffer.BlockCopy(Encoding.ASCII.GetBytes(compact?"DSTDEP02":"DSTDEP01"),0,b,settings,8);Bin.W16(b,settings+8,mask);return b;
  }
  public static byte[] InstallPrivate(byte[] source,int p,int mask){
   Check(p,mask);Bin.Require(Bin.Matches(source,EnemyLedges.Header,Encoding.ASCII.GetBytes("DSTAI003")),"Departure prototype requires combined behavior format.");int far=0x1f0000+Bin.U16(source,EnemyLedges.Start+254);EnemyBehaviorProgramCode.VerifyPayload(Bin.Slice(source,EnemyLedges.Start,256),Bin.Slice(source,far,1024),far);
   Bin.Require(Bin.U16(source,EnemyLedges.Start+248)==mask&&source.Skip(EnemyLedges.Start+Entry).Take(16).All(v=>v==1)&&Bin.Matches(source,StepHook,new byte[]{0xb4,0x61,0xa6,25})&&source.Skip(p).Take(Size).Count()==Size&&source.Skip(p).Take(Size).All(v=>v==255),"Departure prototype destination/hook differs.");
   var b=(byte[])source.Clone();var bridge=new byte[]{0xf0,(byte)p,(byte)(p>>8),0xab,0x5f,0x3d,0x9b,1};Buffer.BlockCopy(bridge,0,b,EnemyLedges.Start+Entry,8);Buffer.BlockCopy(new byte[]{0xb4,0x61,0xa6,25,0xff,0x96,0xa7,1},0,b,EnemyLedges.Start+Return,8);int entry=0x9b8f+Entry;Buffer.BlockCopy(new byte[]{0xff,(byte)entry,(byte)(entry>>8),1},0,b,StepHook,4);Buffer.BlockCopy(Build(p,mask),0,b,p,Size);WadConverter.Checksum(b);return b;
  }
 }
}
