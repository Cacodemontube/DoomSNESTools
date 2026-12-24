using System;
namespace DoomSNESed {
 // Damage-call allocator for the same separately signed condition record.
 // Preserves R5..R13, including the native crusher's saved return/task values.
 // R14 returns the record (or0); R0..4/flags scratch, all banks unchanged.
 // A fixed continuation preserves incoming R11; -1 returns through R11
 // when the wrapper has already saved its native caller in the state record.
 // One unlinked inactive movable slot; never touches native processing lists.
 public static class PlayerConditionDamageStorageCode {
  public const int Size=512;
  static void Count(AutomapSectorPolygonCode.Code c){c.Emit(0x3d,0xa0,0xb9);}
  static void Address(AutomapSectorPolygonCode.Code c,int obj,int offset,int result){c.Emit(0xa0,(byte)offset,(byte)(0xb0+obj),(byte)(0x10+result),0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int value){Address(c,14,offset,0);c.Word(1,value);c.Emit(0xb1,0x30);}
  public static byte[] Build(int p,int capacity,int continuation){Bin.Require(p>=0&&p+Size<=65536&&capacity>=1&&capacity<=18000&&continuation>=-1&&continuation<65536,"Invalid damage state allocator layout.");var c=new AutomapSectorPolygonCode.Code(p,p);
   Count(c);c.Word(1,1);c.Emit(0x3f,0x61);c.If(12,"fail");c.Word(1,100);c.Emit(0x3f,0x61);c.If(13,"fail");
   c.Word(14,0);c.Word(4,0);c.Word(3,PickupMagnetPoolCode.MovableStart+38);c.Word(2,99);
   c.Mark("scan");c.Emit(0x43,0xd0);c.If(8,"occupied");c.Emit(0x20,0xb4);c.If(8,"next");c.Emit(0x24,0xb3);c.Jump("next");
   c.Mark("occupied");c.Emit(0xe0);c.If(8,"next");
   int[] offsets={2,4,14,16,18,20};int[] values={0,0x40,PlayerConditionStorageCode.Signature[0],PlayerConditionStorageCode.Signature[1],PlayerConditionStorageCode.Signature[2],PlayerConditionStorageCode.Signature[3]};
   for(int i=0;i<offsets.Length;i++){Address(c,3,offsets[i],0);c.Emit(0x40);c.Word(1,values[i]);c.Emit(0x3f,0x61);c.If(8,"next");}
   c.Emit(0x20,0xbe);c.If(8,"fail");c.Emit(0x2e,0xb3);
   c.Mark("next");c.Word(1,38);c.Emit(0x23,0x51,0xe2);c.If(8,"scan");c.Emit(0x20,0xbe);c.If(9,"create");Count(c);c.Word(1,2);c.Emit(0x3f,0x61);c.If(12,"fail");c.Jump("return");
   c.Mark("create");Count(c);c.Word(1,99);c.Emit(0x3f,0x61);c.If(13,"fail");c.Emit(0x20,0xb4);c.If(9,"fail");c.Emit(0x2e,0xb4,0x23,0xb4,0xa2,19,0xa0,0);
   c.Mark("clear");c.Emit(0x33,0xd3,0xd3,0xe2);c.If(8,"clear");Store(c,4,0x40);Store(c,6,capacity);for(int i=0;i<4;i++)Store(c,14+2*i,PlayerConditionStorageCode.Signature[i]);Count(c);c.Emit(0xd0,0x3e,0xa0,0xb9);c.Jump("return");
   c.Mark("fail");c.Word(14,0);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(used<=Size,"Damage state allocator exceeds allocation ("+used+").");Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;return b;
  }
 }
}
