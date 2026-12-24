namespace DoomSNESed {
 // Development same-bank hook at DE7F. R14 is dead after the native height
 // lookup until the next actor; all other live registers are preserved.
 // Uses bit tests so the original ceiling value can remain in R14 while R6
 // scans state. No temporary RAM or controller bits are borrowed.
 public static class PlayerCrouchCrusherCode {
  public const int Size=2048;
  static void Match(AutomapSectorPolygonCode.Code c,int value,string fail){for(int bit=0;bit<16;bit++){c.Emit(3);c.If((value&(1<<bit))!=0?12:13,fail);}}
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildFarHook(int address){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Crusher hook must fit bank5E.");return Build(address&65535,true);}
  static void Exit(AutomapSectorPolygonCode.Code c,int target){c.Word(14,target);c.Emit(0xa8,0,0xbe,0x3d,0x98,0x28);}
  static byte[] Build(int address,bool far){
   Bin.Require(address>=0&&address+Size<=65536,"Crusher helper crosses its code bank.");var c=new AutomapSectorPolygonCode.Code(address);
   if(far){c.Emit(0xf0,0x6a,1,0x3d,0x40,0xe0,0x0a,5,0xd6);c.Jump("block");c.If(8,"damage");c.Emit(0xb9,0x3e,0x54,0x40);}
   c.Emit(0x2e,0xb0,0x20,0xbc);Match(c,PickupMagnetPoolCode.MovableStart,"stand");
   c.Emit(0x3d,0xa0,0xc6);Match(c,PickupMagnetPoolCode.MovableStart,"stand");
   c.Word(6,PickupMagnetPoolCode.MovableStart+38);c.Mark("scan");
   int offset=0;int[] fields={0,2,4,14,16,18,20},values={0,0,0x40,0x5344,0x4d54,0x3030,0x2131};
   for(int i=0;i<fields.Length;i++){if(offset!=fields[i]){c.Word(0,fields[i]-offset);c.Emit(0x26,0x50);}offset=fields[i];c.Emit(0x46);Match(c,values[i],"next"+offset);}
   c.Word(0,65522);c.Emit(0x26,0x50,0x46);Match(c,1,"stand");c.Word(6,28);c.Jump("finish");
   foreach(int field in fields){c.Mark("next"+field);c.Word(0,38-field);c.Emit(0x26,0x50);c.Jump("bound");}
   c.Mark("bound");c.Word(0,PickupMagnetPoolCode.MovableStart+100*38);c.Emit(0xb6,0x3f,0x60);c.If(12,"scan");
   c.Mark("stand");c.Word(6,56);c.Mark("finish");c.Emit(0x20,0xbe,0x21,0x56);if(far){c.Emit(0x61);c.If(7,"skip");c.Jump("damage");c.Mark("block");Exit(c,0xde7a);c.Mark("skip");Exit(c,0xde7f);c.Mark("damage");Exit(c,0xde85);}else{c.Word(15,0xde83);c.Emit(1);}
   Bin.Require(c.Bytes.Count<=Size,"Crusher helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
