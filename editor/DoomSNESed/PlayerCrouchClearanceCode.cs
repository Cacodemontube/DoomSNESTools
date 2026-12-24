using System;using System.Linq;
namespace DoomSNESed {
 // Player-only line passage predicate. R11 is dead at this native site and
 // R6 is overwritten immediately after it; all other registers are preserved.
 public static class PlayerCrouchClearanceCode {
  public const int Hook=0x2521,Size=1024;
  public static readonly byte[] Native={0xa6,56,0x21,0x56,0x3f,0x61,7,8,0x64,0x66,0xb4,7,3,0x54,0xd0,0x21,0x60,0x3e,0xa0,0xa6};
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Crouch clearance code must fit bank5E.");var b=Enumerable.Repeat((byte)1,20).ToArray();byte[] jump={0x26,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);Buffer.BlockCopy(new byte[]{0x28,0xb6,0x20,0xbb},0,b,16,4);return b;}
  public static byte[] Build(int p){Bridge(p);var c=new AutomapSectorPolygonCode.Code(p&65535);c.Word(8,PickupMagnetPoolCode.MovableStart+38);c.Mark("scan");int offset=0;int[] fields={0,2,4,14,16,18,20},values={0,0,0x40,0x5344,0x4d54,0x3030,0x2131};
   for(int i=0;i<fields.Length;i++){if(fields[i]!=offset){c.Word(0,fields[i]-offset);c.Emit(0x28,0x50);}offset=fields[i];c.Emit(0x48);c.Word(11,values[i]);c.Emit(0x3f,0x6b);c.If(8,"next"+offset);}
   c.Word(0,65522);c.Emit(0x28,0x50,0x48);c.Word(11,1);c.Emit(0x3f,0x6b);c.If(8,"stand");c.Word(8,28);c.Jump("finish");
   foreach(int field in fields){c.Mark("next"+field);c.Word(0,38-field);c.Emit(0x28,0x50);c.Jump("bound");}
   c.Mark("bound");c.Word(11,PickupMagnetPoolCode.MovableStart+100*38);c.Emit(0xb8,0x3f,0x6b);c.If(12,"scan");c.Mark("stand");c.Word(8,56);
   c.Mark("finish");c.Emit(0x20,0xb6,0x26,0xb8,0x28,0xb0,0x42);c.Emit(Native.Skip(2).ToArray());c.Emit(0x2b,0xb0,0x26,0xb8);c.Word(0,0xa531);c.Emit(0xa8,0,0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=Size,"Crouch clearance helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] b,int p){Bin.Require(!RomLayout.SourceBuilt(b)&&Bin.Matches(b,Hook,Native),"Unsupported player passage predicate.");byte[] code=Build(p);Buffer.BlockCopy(code,0,b,p,code.Length);Buffer.BlockCopy(Bridge(p),0,b,Hook,20);}
 }
}
