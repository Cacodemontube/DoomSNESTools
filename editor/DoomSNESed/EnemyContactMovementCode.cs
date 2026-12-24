using System;
namespace DoomSNESed {
 // Movement-end contact router. Entry0 preserves native enemy movement's
 // percentage gate; Entry16 preserves the player's direct trigger entry.
 // Candidate bodies come from the engine's own MoveLines object rows.
 // Live solid actors, actual body/height overlap and unobstructed native
 // movement geometry are all required before native instant-contact death.
 internal static class EnemyContactMovementCode {
  internal const int Size=1536,Alternate=16,Common=32,Mode=0x14e,Cursor=0x126;
  static void Store(AutomapSectorPolygonCode.Code c,int at,int reg){int addr=reg==0?1:0;c.Word(addr,at);c.Emit((byte)(0xb0+reg),(byte)(0x30+addr));}
  static void Read(AutomapSectorPolygonCode.Code c,int at,int reg){c.Word(0,at);c.Emit((byte)(0x10+reg),0x40);}
  static void Load(AutomapSectorPolygonCode.Code c,int obj,int offset,int result,bool single=false){c.Word(0,offset);c.Emit((byte)(0xb0+obj),0x50,(byte)(0x10+result));if(single)c.Emit(0x3d);c.Emit(0x40);}
  static void Native(AutomapSectorPolygonCode.Code c,int address){c.Word(0,0x8000+address);c.Emit(0xa8,0,0x3d,0x98,1);}
  static void Stance(AutomapSectorPolygonCode.Code c){
   // Match the active native crouch-clearance bridge, then use the same
   // inactive movement-record identity and crouching flag as that routine.
   // A disabled crouch helper must not reactivate an old record's flag.
   c.Word(14,PlayerCrouchClearanceCode.Hook);int[] gate={0x26,0xb8,0xf0,-1,-1,0xa8,0x5e,0x3d,0x98,1};for(int i=0;i<gate.Length;i++){if(gate[i]>=0){c.Emit(0xef);c.Word(1,gate[i]);c.Emit(0x3f,0x61);c.If(8,"stanceDone");}c.Emit(0xde);}
   c.Word(3,PickupMagnetPoolCode.MovableStart+38);c.Mark("stanceScan");int[] fields={0,2,4,14,16,18,20},values={0,0,0x40,0x5344,0x4d54,0x3030,0x2131};for(int i=0;i<fields.Length;i++){Load(c,3,fields[i],4);c.Word(1,values[i]);c.Emit(0xb4,0x3f,0x61);c.If(8,"stanceNext");}Load(c,3,PlayerMovementStorageCode.Crouching,0);c.Word(1,1);c.Emit(0x3f,0x61);c.If(8,"stanceDone");c.Word(10,PlayerCrouchStateCode.CrouchingHeight);c.Jump("stanceDone");
   c.Mark("stanceNext");c.Word(1,38);c.Emit(0x23,0x51);c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xb3,0x3f,0x61);c.If(12,"stanceScan");c.Mark("stanceDone");
  }
  static void Dimensions(AutomapSectorPolygonCode.Code c){
   // Read the CPU definition-table operand each time. Actor-table relocation
   // cannot leave an old base pointer baked into the contact helper.
   c.Word(0,0x5f);c.Emit(0x3f,0xdf);c.Word(14,0x3a8c);c.Emit(0xef,0xde,0x12,0x3d,0xef,0xde,0xef,0x23,0xb0);
   Load(c,12,5,0,true);c.Emit(0x3f,0x85,0x21,0xb0);c.Emit(0xb3,0x3f,0xdf);c.Word(0,2);c.Emit(0xb2,0x50,0x1e,0x51,0x17,0xef,0xde,0x18,0xef);
   c.Emit(0xb2,0x1e,0x3e,0x52,0x19,0xef,0xde,0x1a,0xef);c.Word(0,0x40);c.Emit(0x3f,0xdf);Stance(c);
  }
  internal static byte[] Build(int p,int bitmap,int body,int barrier,int kill,out int finish,bool active=true,bool collision=false){return BuildCore(p,bitmap,body,barrier,kill,out finish,active,false,collision);}
  internal static byte[] BuildCompact(int p,int bitmap,int body,int barrier,int kill,out int finish,bool active,bool collision=false){return BuildCore(p,bitmap,body,barrier,kill,out finish,active,true,collision);}
  static byte[] BuildCore(int p,int bitmap,int body,int barrier,int kill,out int finish,bool active,bool compact,bool collision){
   Bin.Require(p>=0x1e0010&&p+(compact?1:Size)<=0x1f0000&&new[]{bitmap,body,barrier,kill}.AllInContactBank(),"Contact movement graph exceeds native bank5e.");var c=new AutomapSectorPolygonCode.Code(p&65535,p&65535);
   c.Word(0,0);Store(c,Mode,0);c.Jump("common");while(c.Bytes.Count<Alternate)c.Emit(1);Bin.Require(c.Bytes.Count==Alternate,"Contact entry overlap.");c.Word(0,1);Store(c,Mode,0);c.Jump("common");while(c.Bytes.Count<Common)c.Emit(1);Bin.Require(c.Bytes.Count==Common,"Contact entry overlap.");c.Mark("common");if(!active)c.Jump("finish");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MPPlayerObject"));c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0x3f,0x61);c.If(8,"finish");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerDead"));c.Word(1,0);c.Emit(0x3f,0x61);c.If(8,"finish");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"InvulnerableCount"));c.Emit(0xe0);c.If(10,"finish");c.Word(14,EnemyContactBarrierCode.Lines);
   c.Mark("row");Store(c,Cursor,14);c.Emit(0x20,0xbe,0x40);c.Word(1,65535);c.Emit(0x3f,0x61);c.If(9,"finish");c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MVRObj"));c.Word(2,PickupMagnetPoolCode.MovableStart);c.Emit(0xb1,0x3f,0x62);c.If(9,"playerMoved");c.Emit(0x3f,0x62);c.If(8,"next");c.Emit(0x2c,0xb1);c.Jump("candidate");c.Mark("playerMoved");c.Emit(0x2c,0xb0);
   c.Mark("candidate");c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x12,0x61);c.If(12,"next");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"next");c.Word(1,38);c.Mark("aligned");c.Emit(0xb2,0xc2);c.If(9,"live");c.Emit(0x22,0x61);c.If(12,"next");c.Jump("aligned");
   c.Mark("live");c.Emit(0x20,0xbc,0x40,0xd0);c.If(9,"next");Load(c,12,4,0,true);c.Word(1,0x48);c.Emit(0x71,0x3f,0x61);c.If(8,"next");Load(c,12,32,0);c.Emit(0xe0);c.If(11,"next");Load(c,12,5,0,true);c.Emit(0x21,0xb0);c.Word(3,7);c.Emit(0x13,0x73,0x21,0x03,0x21,0x03,0x21,0x03);
   c.Word(0,0x5e);c.Emit(0x3f,0xdf);c.Word(14,bitmap);c.Emit(0x2e,0x51,0x12,0xef);c.Word(1,1);c.Mark("shift");c.Emit(0xb3,0xc3);c.If(9,"mask");c.Emit(0x21,0x51,0xe3);c.Jump("shift");c.Mark("mask");c.Emit(0xb2,0x71);c.Word(0,0x40);c.Emit(0x3f,0xdf);c.If(9,"next");
   c.Word(13,PickupMagnetPoolCode.MovableStart);Dimensions(c);if(collision){c.Word(5,0);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MVIMLPtr"));c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MVRObj"));c.Word(2,PickupMagnetPoolCode.MovableStart);c.Emit(0xb1,0x3f,0x62);c.If(9,"proofPlayer");c.Emit(0x3f,0x62);c.If(8,"proofReady");c.Word(5,1);c.Jump("proofReady");c.Mark("proofPlayer");c.Emit(0x3f,0x6c);c.If(8,"proofReady");c.Word(5,1);c.Mark("proofReady");}c.WordLabel(11,"body");c.Word(15,body);c.Emit(1);c.Mark("body");c.Word(1,0);c.Emit(0x3f,0x61);c.If(9,"next");Store(c,EnemyContactBarrierCode.Bottom,1);Load(c,12,14,2);c.Emit(0x22,0x58);c.If(15,"next");Load(c,13,14,3);c.Emit(0x23,0x5a);c.If(15,"next");c.Emit(0xb2,0x3f,0x63);c.If(6,"topPlayer");Store(c,EnemyContactBarrierCode.Top,2);c.Jump("points");c.Mark("topPlayer");Store(c,EnemyContactBarrierCode.Top,3);
   c.Mark("points");for(int i=0;i<4;i++){Load(c,i<2?13:12,(i&1)==0?8:12,0);Store(c,EnemyContactBarrierCode.Points+i*2,0);}c.WordLabel(11,"barrier");c.Word(15,barrier);c.Emit(1);c.Mark("barrier");c.Word(1,0);c.Emit(0x3f,0x61);c.If(9,"next");c.Word(15,kill);c.Emit(1);
   c.Mark("next");Read(c,Cursor,14);c.Word(1,22);c.Emit(0x2e,0x51);c.If(13,"finish");c.Jump("row");
   c.Mark("finish");int rawFinish=c.Bytes.Count;Read(c,Mode,0);c.Word(1,0);c.Emit(0x3f,0x61);c.If(8,"triggers");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MVIPercent"));c.Emit(0xe0);c.If(11,"nativeDone");c.Mark("triggers");c.Word(0,0x123);c.Emit(0x3d,0x40,0xe0);c.If(11,"nativeDone");Native(c,0x2b02);c.Mark("nativeDone");Native(c,0x2aeb);
   Func<int,int> map;var b=c.FinishCompacted(out map,Common);finish=p+map(rawFinish);int used=b.Length;Bin.Require(p+used<=0x1f0000&&used<=Size,"Contact movement router exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
  static bool AllInContactBank(this int[] values){foreach(int n in values)if(n<0x1e0010||n>=0x1f0000)return false;return true;}
 }
}
