using System;using System.Linq;
namespace DoomSNESed {
 // Private queued-attack prototype. Not installed or accepted by actor scripts
 // until owned table/export/compaction integration and native dispatch pass.
 // R12=source,R13=target. Native dispatcher already saved its queue cursor.
 // Selects an independent per-type sound, then joins the native sound call
 // with its original source coordinates. No actor definition/RAM edits.
 public static class ActorFollowupSoundCode {
  public const int Prefix=128,Size=640,NearOffset=194,NearAddress=0x8000+EnemyLedges.Start+NearOffset,Continuation=0x9988;
  public static byte[] Near(int payload){Bin.Require(payload>=0x1e0010&&payload<0x200000&&(payload&65535)>=16,"Follow-up sound exceeds bank5F.");return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xa8,(byte)(0x40+(payload>>16)),0x3d,0x98,1,1,1};}
  public static byte[] InstallPrivateNear(byte[] near,int payload){Bin.Require(near!=null&&near.Length==256&&near.Skip(NearOffset).Take(14).All(b=>b==1),"Follow-up sound bridge space is occupied.");var copy=(byte[])near.Clone();Buffer.BlockCopy(Near(payload),0,copy,NearOffset,10);return copy;}
  public static byte[] Build(int payload,int[] sounds){return Build(payload,sounds,107);}
  internal static byte[] Build(int payload,int[] sounds,int effectCount){Bin.Require(effectCount>=107&&effectCount<=120,"Invalid follow-up sound context.");
   Near(payload);Bin.Require((payload&65535)+Size<=65536&&sounds!=null&&sounds.Length==256&&sounds.All(s=>s>=0&&s<effectCount),"Expected256 native follow-up sounds fitting bank5F.");var c=new AutomapSectorPolygonCode.Code(payload&65535);
   c.Emit(0xa0,(byte)(0x40+(payload>>16)),0x3f,0xdf); // Table shares the helper code bank.
   c.Emit(0xa0,5,0x5c,0x3d,0x40); // Source byte type; never LDW(R12)/PLOT.
   c.Emit(0xb0,0x50);c.Word(1,payload+Prefix);c.Emit(0x20,0x51,0x20,0x1e);
   c.Emit(0xef,0x20,0x13,0xde,0x23,0x3d,0xef);
   c.Emit(0xa0,8,0x5c,0x40,0x20,0x14,0xa0,12,0x5c,0x40,0x20,0x16);
   if((payload>>16)!=31)c.Emit(0xa0,0x5f,0x3f,0xdf);c.Word(0,Continuation);c.Emit(0xa8,0,0x3d,0x98,1);c.Finish();Bin.Require(c.Bytes.Count<=Prefix,"Follow-up sound code overlaps table.");while(c.Bytes.Count<Size)c.Emit(1);var code=c.Bytes.ToArray();for(int i=0;i<256;i++)Bin.W16(code,Prefix+i*2,0xfe00+sounds[i]);return code;
  }
  public static byte[] BuildSparse(int payload,int fallback,int[] types,int[] effects,int prefix=Prefix){return BuildSparse(payload,fallback,types,effects,prefix,107);}
  internal static byte[] BuildSparse(int payload,int fallback,int[] types,int[] effects,int prefix,int effectCount){Bin.Require(effectCount>=107&&effectCount<=120,"Invalid follow-up sound context.");
   Near(payload);Bin.Require((prefix==80||prefix==96||prefix==Prefix)&&fallback>=0&&fallback<effectCount&&types!=null&&effects!=null&&types.Length==effects.Length&&types.Length<=256&&types.All(t=>t>=0&&t<256)&&types.SequenceEqual(types.Distinct().OrderBy(t=>t))&&effects.All(s=>s>=0&&s<effectCount&&s!=fallback)&&(payload&65535)+prefix+types.Length*2<=65536,"Invalid compact follow-up sound table.");var c=new AutomapSectorPolygonCode.Code(payload&65535);c.Emit(0xa0,(byte)(0x40+(payload>>16)),0x3f,0xdf,0xa0,5,0x5c,0x3d,0x40,0x20,0x11);c.Word(3,0xfe00+fallback);
   if(types.Length>0){c.Word(14,payload+prefix);c.Word(2,types.Length);c.Mark("scan");c.Emit(0xef,0xde,0x3f,0x61);c.If(9,"found");c.Emit(0xde,0xe2);c.If(8,"scan");c.Jump("origin");c.Mark("found");c.Emit(0xef);c.Word(3,0xfe00);c.Emit(0x20,0x53,0x20,0x13);}
   c.Mark("origin");c.Emit(0xa0,8,0x5c,0x40,0x20,0x14,0xa0,12,0x5c,0x40,0x20,0x16);if((payload>>16)!=31)c.Emit(0xa0,0x5f,0x3f,0xdf);c.Word(0,Continuation);c.Emit(0xa8,0,0x3d,0x98,1);c.Finish();Bin.Require(c.Bytes.Count<=prefix,"Compact follow-up code overlaps its table.");while(c.Bytes.Count<prefix)c.Emit(1);for(int i=0;i<types.Length;i++)c.Emit((byte)types[i],(byte)effects[i]);return c.Bytes.ToArray();
  }
 }
}




