namespace DoomSNESed {
 // Private table-free scanline origin, not installed in the game.
 // Input Q8 world pixel steps R7/R8 and row R9(0..143), native ViewX/Y and
 // strip minX RAM. Output signed32 Q8 X R1:R2 and Y R3:R4 for local pixel0.
 // R0/R5/R6/R9/R10/R14/flags/cache scratch. R7/R8/R11/R12/R13, all RAM/banks preserved.
 public static class AutomapInverseRowCode {
  public const int Size=256;
  public const int CompactSize=96;
  public static byte[] BuildCompact(){var b=Build();for(int i=CompactSize;i<b.Length;i++)Bin.Require(b[i]==1,"Compact inverse row would discard code.");var r=new byte[CompactSize];System.Array.Copy(b,r,r.Length);return r;}
  static void Base(AutomapSectorPolygonCode.Code c,int ram,int high,int low){
   c.Emit(0x3d,0xa0,(byte)(ram/2),(byte)(0x10+high),0xb0,0xc0,(byte)(0x20+high),0x95);
   c.Emit((byte)(0x10+low),0xb0,0x4d,(byte)(0x20+low),0x75);
  }
  static void Product(AutomapSectorPolygonCode.Code c,int coordinate,int step,int high,int low,bool subtract){
   c.Emit(0x26,(byte)(0xb0+step),0x15,(byte)(0xb0+coordinate),0x3d,0x9f);
   c.Emit((byte)(0x20+low),(byte)(subtract?0x64:0x54),(byte)(0x20+high),0x3d,(byte)(subtract?0x65:0x55));
  }
  public static int EntryBytes {get;private set;}
  public static byte[] Build(){
   var c=new AutomapSectorPolygonCode.Code(0);c.Emit(2);c.Word(5,0xff00);
   Base(c,0x22,1,2);Base(c,0x24,3,14);
   c.Emit(0x2a,0xb9);c.Word(5,72);c.Emit(0x2a,0x65);
   c.Emit(0x3d,0xa9,5,0x29,0x59);c.Word(5,108);c.Emit(0x29,0x65);
   Product(c,9,7,1,2,false);Product(c,10,8,1,2,false);
   Product(c,9,8,3,14,false);Product(c,10,7,3,14,true);
   c.Emit(0x24,0xbe,0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Size,"Inverse row exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}

