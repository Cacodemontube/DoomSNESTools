namespace DoomSNESed {
 // Experimental retail8bpp/160-line tile-row snapshot. R12=row,R3=72-word
 // destination. Classify pixels directly from bitplanes: floor iff color is
 // neither0 nor129. The cleanup pass consumes only this binary predicate.
 // RPIX first flushes native pending plots. Preserves R11..R14/POR/banks.
 internal static class AutomapLivePackedRowCode {
  internal const int Size=130;
  internal static byte[] Build(int address,bool packed=false){
   Bin.Require(address>=0&&address+Size<=65536,"Packed row snapshot exceeds program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2,0x3d,0x4c,0x20,0xbc);c.Word(1,7);c.Emit(0x12,0xb0,0x71,0x22,0x52);c.Word(1,0xfff8);c.Emit(0x20,0x71,0x20,0x50,0x20,0x50,0x20,0x50,0x20,0x52);c.Word(6,0x400);c.Emit(0x26,0x50);c.Word(5,9);
   c.Mark("tile");c.Emit(0x18,0x3d,0x46,0xd6,0x12,0x3d,0x46);
   for(int pair=0;pair<3;pair++){
    c.Word(0,15);c.Emit(0x26,0x50,0x14,0x3d,0x46,0x22,0xc4,0xd6,0x14,0x3d,0x46);
    if(pair<2)c.Emit(0x22,0xc4);
   }
   c.Emit(0x24,0x3d,0xc8,0x22,0xc4);if(packed)c.Emit(0xb2,0x33,0xd3,0xd3);else {c.Word(4,128);c.Word(9,8);
   c.Mark("pixel");c.Emit(0x10,0xb2,0x74,0x33,0xd3,0xd3,0x24,0x03,0xe9);c.If(8,"pixel");
   }
   c.Word(0,1231);c.Emit(0x26,0x50,0xe5);c.If(8,"tile");c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Size,"Packed row snapshot exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
