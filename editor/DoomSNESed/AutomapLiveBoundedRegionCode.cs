namespace DoomSNESed {
 // Private complete point/span classification: initialized live rectangle,
 // then native BSP and all leaf walls. Context116B, coordinate/steps0..11,
 // bounds90..105; R8=width1..72. Returns R8 safe width/R9 sector(or FFFF),
 // R10 valid status. Outside rectangle skips BSP/wall work and returns valid.
 // Writes context12..89/110..115 only. R11/R12/R13/RAMB/PBR preserved;
 // ROMB unchanged outside the rectangle, otherwise becomes native map bank.
 public static class AutomapLiveBoundedRegionCode {
  public const int Bounds=128,Region=Bounds+AutomapLiveBoundsIntervalCode.Size,Size=Region+AutomapLiveRegionIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c){c.Word(0,114);c.Emit(0xbd,0x50);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Bounded live region crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Pointer(c);c.Emit(0xbb,0x30);c.Call("bounds","boundsReturn");
   c.Emit(0xba,0xca);c.If(9,"outside");c.Call("region","regionReturn");c.Jump("return");
   c.Mark("outside");c.Word(9,65535);c.Word(10,1);
   c.Mark("return");Pointer(c);c.Emit(0x1b,0x40,0x9b,1);
   Bin.Require(c.Bytes.Count<=Bounds,"Bounded region wrapper exceeds bounds offset.");while(c.Bytes.Count<Bounds)c.Emit(1);
   c.Mark("bounds");c.Emit(AutomapLiveBoundsIntervalCode.Build(address+Bounds));c.Mark("region");c.Emit(AutomapLiveRegionIntervalCode.Build(address+Region));c.Finish();return c.Bytes.ToArray();
  }
 }
}
