using System;using System.Linq;
namespace DoomSNESed {
 // Separate per-map clock: advance once in DoSectors, never write Timer1.
 // State is an inactive, unlinked native movable record. Native map reset
 // invalidates it. No task/sector-list entries or short-page globals added.
 public static class NativeSectorDamageTimerCode {
  public const int FrameHook=0x561f,FrameWindow=13,FrameSize=1024,DamageHook=0x56c7,DamageWindow=35,DamageSize=512;
  public static readonly int[] Signature={0x5344,0x4644,0x3030,0x2131};
  public static readonly byte[] FrameNative="3d a7 f7 3d a5 04 f0 98 00 3d 40 3f df".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static readonly byte[] DamageNative="3d a0 19 d0 3d a1 1e c1 3d a1 16 c1 08 13 01 3d 48 3e 74 08 0c 01 3d a0 02 e0 0a 05 01 ff 01 85 01 9b 01".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  static byte[] Jump(int address){return new byte[]{0xf0,(byte)address,(byte)(address>>8),0xab,0x5e,0x3d,0x9b,1};}
  public static byte[] FrameBridge(int address){Check(address,FrameSize);var b=Enumerable.Repeat((byte)1,FrameWindow).ToArray();Buffer.BlockCopy(Jump(address),0,b,0,8);return b;}
  public static byte[] DamageBridge(int address){Check(address,DamageSize);var b=Enumerable.Repeat((byte)1,DamageWindow).ToArray();b[0]=0x21;b[1]=0xbb;Buffer.BlockCopy(Jump(address),0,b,2,8);byte[] due={0x2b,0xb1,0xff,1,0x85,1},skip={0x2b,0xb1,0x9b,1};Buffer.BlockCopy(due,0,b,12,6);Buffer.BlockCopy(skip,0,b,20,4);return b;}
  static void Check(int address,int size){Bin.Require(address>=0x1e0010&&address+size<=0x1f0000,"Floor-damage timer must fit native bank5e.");}
  static void Shift(AutomapSectorPolygonCode.Code c,int n,bool subtract){while(n>0){int part=Math.Min(15,n);c.Emit(0x2b,0x3e,(byte)((subtract?0x60:0x50)+part));n-=part;}}
  static void Read(AutomapSectorPolygonCode.Code c,int offset,int register=0){Shift(c,offset,false);c.Emit((byte)(0x10+register),0x4b);Shift(c,offset,true);}
  static void Write(AutomapSectorPolygonCode.Code c,int offset){Shift(c,offset,false);c.Emit(0xb0,0x3b);Shift(c,offset,true);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int value){c.Word(0,value);Write(c,offset);}
  static void Compare(AutomapSectorPolygonCode.Code c,int value){c.Word(14,value);c.Emit(0xb0,0x3f,0x6e);}
  static void Advance(AutomapSectorPolygonCode.Code c,string loop){c.Word(14,38);c.Emit(0x2b,0x5e);c.Word(14,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbb,0x3f,0x6e);c.If(12,loop);}
  static void Find(AutomapSectorPolygonCode.Code c,string found,string absent){
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));Compare(c,1);c.If(12,absent);Compare(c,101);c.If(13,absent);c.Word(11,PickupMagnetPoolCode.MovableStart+38);
   c.Mark("find");Read(c,0);c.Emit(0x20,0xb0);c.If(8,"next");Read(c,4);Compare(c,0x40);c.If(8,"next");for(int i=0;i<4;i++){Read(c,14+2*i);Compare(c,Signature[i]);c.If(8,"next");}c.Jump(found);c.Mark("next");Advance(c,"find");c.Jump(absent);
  }
  static byte[] Finish(AutomapSectorPolygonCode.Code c,int size){Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(used<=size,"Floor-damage timer exceeds its code reservation ("+used+").");Array.Resize(ref b,size);for(int i=used;i<size;i++)b[i]=1;return b;}
  public static byte[] Frame(int address,int interval,bool enabled=true){Check(address,FrameSize);Bin.Require(interval>=1&&interval<=18000,"Floor-damage interval must be1..18000 ticks.");var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);if(!enabled)c.Jump("native");Find(c,"found","absent");
   c.Mark("absent");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));Compare(c,1);c.If(12,"native");Compare(c,100);c.If(13,"native");c.If(9,"native");c.Word(11,PickupMagnetPoolCode.MovableStart+38);
   c.Mark("free");Read(c,0);c.Emit(0xd0);c.If(9,"create");Advance(c,"free");c.Jump("native");
   c.Mark("create");c.Word(0,0);for(int i=0;i<19;i++)c.Emit(0xb0,0x3b,0xdb,0xdb);Shift(c,38,true);Store(c,4,0x40);for(int i=0;i<4;i++)Store(c,14+2*i,Signature[i]);Store(c,6,interval);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"RLNumMObjs"));c.Emit(0xd0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"RLNumMObjs"));
   c.Mark("found");Store(c,8,0);Read(c,6);c.Emit(EngineRamLayout.Retail.WordInstruction(false,14,"FPSCount"));c.Emit(0x20,0x6e);c.If(11,"expired");c.If(9,"expired");Write(c,6);c.Jump("native");
   c.Mark("expired");c.Word(14,interval);c.Mark("carry");c.Emit(0x20,0x5e);c.If(11,"carry");c.If(9,"carry");Write(c,6);Store(c,8,1);
   c.Mark("native");c.Emit(FrameNative);c.Word(0,0x8000+FrameHook+FrameWindow);c.Emit(0xab,0,0xb0,0x3d,0x9b,1);return Finish(c,FrameSize);
  }
  public static byte[] Damage(int address,bool enabled=true){Check(address,DamageSize);var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);
   // Preserve the retail operands from DamageNative. Some archive symbols
   // refer to another variable layout; do not infer these from that layout.
   c.Emit(0x3d,0xa0,0x19,0xd0,0x3d,0xae,0x1e,0x20,0xce,0x3d,0xae,0x16,0x20,0xce);c.If(8,"skip");c.Emit(0x3d,0x48,0x3e,0x74);c.If(8,"skip");
   if(enabled){Find(c,"found","fallback");c.Mark("found");Read(c,8);c.Emit(0x20,0xb0);c.If(8,"due");c.Jump("skip");}
   c.Mark("fallback");c.Emit(0x3d,0xa0,0x02,0xe0);c.If(10,"skip");
   c.Mark("due");c.Word(0,0x8000+DamageHook+12);c.Jump("return");c.Mark("skip");c.Word(0,0x8000+DamageHook+20);
   c.Mark("return");c.Emit(0xab,0,0xb0,0x3d,0x9b,1);return Finish(c,DamageSize);
  }
 }
}
