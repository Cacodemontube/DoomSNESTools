namespace DoomSNESed {
 // Native ceiling lookup primitive, not installed by the converter yet.
 // R12=actor, R11=return. Restores the original lookup's R6 type offset and
 // R14 ROM pointer; R0 returns native height or28 for the crouched player.
 // No RAM writes or borrowed state. All other registers and banks preserved.
 public static class PlayerCrouchCeilingHeightCode {
  public const int Size=1024;
  static void Native(AutomapSectorPolygonCode.Code c,bool hook,int objects){
   c.Emit(0xbc,0x3e,0x54,0x40,0xc0,0x16,0x3f,0x85);c.Word(0,objects+3);c.Emit(0x1e,0x56);if(hook)c.Emit(0xbc,0x3e,0x5e,0x11,0x40);c.Emit(0xef);
  }
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildHook(int address){return Build(address,true);}
  public static byte[] BuildFarHook(int address){return BuildFarHook(address,ActorObjectTables.NativeObjects);}
  public static byte[] BuildFarHook(int address,int objects){Bin.Require(address>=0x1e0010&&address+Size<=0x1f0000,"Ceiling hook must fit bank5E.");return Build(address&65535,true,true,objects);}
  static void Return(AutomapSectorPolygonCode.Code c,bool hook,bool far){if(far){c.Word(14,0xde4e);c.Emit(0xa8,0,0xbe,0x3d,0x98,0x28);}else if(hook){c.Word(15,0xde4f);c.Emit(1);}else c.Emit(0x9b,1);}
  static byte[] Build(int address,bool hook,bool far=false,int objects=ActorObjectTables.NativeObjects){
   ActorCrouchLink.ValidateObjectBase(objects);
   Bin.Require(address>=0&&address+Size<=65536,"Ceiling height helper crosses its code bank.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Word(6,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x3f,0x66);c.If(8,"normal");
   c.Emit(0x3d,0xa0,0xc6,0x3f,0x66);c.If(8,"normal");
   c.Word(6,PickupMagnetPoolCode.MovableStart+38);c.Mark("scan");
   int offset=0;int[] fields={0,2,4,14,16,18,20},values={0,0,0x40,0x5344,0x4d54,0x3030,0x2131};
   for(int i=0;i<fields.Length;i++){
    if(fields[i]!=offset){c.Word(0,fields[i]-offset);c.Emit(0x26,0x50);}offset=fields[i];
    c.Emit(0x46);c.Word(14,values[i]);c.Emit(0x3f,0x6e);c.If(8,"next"+offset);
   }
   c.Word(0,65522);c.Emit(0x26,0x50,0x46);c.Word(14,1);c.Emit(0x3f,0x6e);c.If(8,"normal");
   Native(c,hook,objects);c.Emit(0xa0,28);Return(c,hook,far);
   foreach(int field in fields){c.Mark("next"+field);c.Word(0,38-field);c.Emit(0x26,0x50);c.Jump("bound");}
   c.Mark("bound");c.Word(14,PickupMagnetPoolCode.MovableStart+100*38);c.Emit(0xb6,0x3f,0x6e);c.If(12,"scan");
   c.Mark("normal");Native(c,hook,objects);Return(c,hook,far);
   Bin.Require(c.Bytes.Count<=Size,"Ceiling height helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
