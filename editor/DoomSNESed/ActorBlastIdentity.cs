namespace DoomSNESed {
 // Keep native Movable/Active flag bits clear in the inactive fixed record.
 // Type bits6/7 occupy marker high-byte bits0/1; remaining bits stay in flags.
 public static class ActorBlastIdentity {
  public const int Mask=0xfcc0,Marker=0xfc00;
  public static int Encode(int type){Bin.Require(type>=0&&type<256,"Actor identity must fit one byte.");return Marker|((type&192)<<2)|(type&63);}
  internal static void Decode(AutomapSectorPolygonCode.Code c,int record,int offset,int scratch){
   System.Action load=()=>{if(offset==0)c.Emit((byte)(0x40+record));else c.Emit(0xa0,(byte)offset,(byte)(0xb0+record),0x50,0x40);};
   load();c.Word(scratch,63);c.Emit(0x20,(byte)(0x70+scratch),0x20,(byte)(0x10+scratch));load();c.Emit(0x4d,0x9e,0x3e,0x73,0x4d,3,3,(byte)(0xc0+scratch));
  }
  internal static void Encode(AutomapSectorPolygonCode.Code c){c.Emit(0x20,0x1e);c.Word(1,63);c.Emit(0x20,0x71,0x20,0x14);c.Word(1,192);c.Emit(0xbe,0x71,0x20,0x50,0x20,0x50);c.Word(1,Marker);c.Emit(0x20,0xc1,0x20,0xc4,0x20,0x1e);}
 }
}
