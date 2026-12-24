using System;using System.Linq;
namespace DoomSNESed {
 // Private general cliff-permission prototype. No ROM-table reads or ROMBR
 // changes: collision code may be reading a map from any native ROM bank.
 // Native R11 survives via scratch R1; R14 remains the saved line-flags cursor.
 public static class ActorLedgeCliffCode {
  public const int Allowed=16,Blocked=32;
  public static byte[] Near(int payload){Bin.Require(payload>=0x1e0010&&payload<0x200000&&(payload&65535)>=16,"Invalid actor ledge code address.");var b=Enumerable.Repeat((byte)1,96).ToArray();byte[] entry={0x2b,0x11,0xf0,(byte)payload,(byte)(payload>>8),0xab,(byte)(0x40+(payload>>16)),0x3d,0x9b,1};Buffer.BlockCopy(entry,0,b,0,entry.Length);byte[] allow={0x21,0x1b,0xff,0xb1,0xa7,1},block={0x21,0x1b,0xd2,0xd2,0x42,0xff,0xac,0xa7,0xb4};Buffer.BlockCopy(allow,0,b,Allowed,allow.Length);Buffer.BlockCopy(block,0,b,Blocked,block.Length);return b;}
  public static byte[] Build(int payload,int[] types){Near(payload);Bin.Require(types!=null&&types.SequenceEqual(types.Distinct().OrderBy(t=>t))&&types.All(t=>t>=6&&t<15||t>=70&&t<=255),"Choose ordered unique enemy types for ledge permission.");var c=new AutomapSectorPolygonCode.Code(payload&65535);c.Emit(0x3d,0xa0,0x8e,0x3e,0x55,0x3d,0x40);foreach(int type in types){c.Word(11,type);c.Emit(0xb0,0x3f,0x6b);c.If(9,"allow");}c.Word(0,0x8000+EnemyLedges.Start+Blocked);c.Jump("return");c.Mark("allow");c.Word(0,0x8000+EnemyLedges.Start+Allowed);c.Mark("return");c.Word(11,0);c.Emit(0x3d,0x9b,1);c.Finish();Bin.Require((payload&65535)+c.Bytes.Count<=65536,"Actor ledge code crosses native bank.");return c.Bytes.ToArray();}
 }
}
