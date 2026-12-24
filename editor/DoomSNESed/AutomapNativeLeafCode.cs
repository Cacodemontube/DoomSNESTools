namespace DoomSNESed {
 // Private development: existing native BSP -> area pointer, no extra ROM mesh.
 // R7/R8 world point; native retail EMBSP/EMBSPR/EMAREAS RAM symbols.
 // R0/R12 area pointer (FFFF on depth failure). Preserves RAM,R7/R8,R11,
 // PBR/RAMB; other registers/cache/ROMB scratch. No production hook installed.
 public static class AutomapNativeLeafCode {
  public const int Size=256;
  public static byte[] Build(int address){Bin.Require(address>=0&&address+Size<=65536,"Native automap leaf program crosses bank.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(2,0xa0,0x7e,0x3d,0x40,0x3f,0xdf,0x3d,0xac,0x40);c.Word(9,128);
   c.Mark("node");c.Emit(0x3d,0xa0,0x3e,0x1e,0x5c);c.Emit(Bin.Slice(AutomapNativePlaneCode.Build(),0,AutomapNativePlaneCode.Body));
   c.If(10,"left");c.Emit(0xa0,19);c.Jump("child");c.Mark("left");c.Emit(0xa0,9);
   c.Mark("child");c.Emit(0x1e,0x5e,0xef,0xde,0x3d,0xef,0x2c,0xb0);c.If(11,"leaf");c.Emit(0xe9);c.If(8,"node");c.Word(0,65535);c.Emit(0x2c,0xb0);c.Jump("return");
   c.Mark("leaf");c.Emit(0x3d,0xa1,0x41,0x20,0x51,0x2c,0xb0);
   c.Mark("return");c.Emit(0x9b,1);Bin.Require(c.Bytes.Count<=Size,"Native leaf wrapper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
