namespace DoomSNESed {
 // Discovery predicate used by v4 leaf filling and boundary queries.
 // R9=sector, R10=visible. Retail sector base3080 + RLCount10 stores the last
 // visible render stamp (zero at map initialization); ComputerMap is byte46.
 // No RAM writes. R9/R11..R14, program/ROM/RAM banks and POR are preserved.
 internal static class AutomapLiveSectorDiscoveryCode {
  internal const int Size=96;
  internal static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Sector discovery query crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(0,205);c.Emit(0xb9,0x3f,0x60);c.If(13,"hidden");
   c.Word(0,0x46);c.Emit(0x11,0x3d,0x40,0xb1,0xc1);c.If(8,"visible");
   c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x308a);c.Emit(0x21,0x50,0x12,0x41,0xb2,0xc2);c.If(8,"visible");
   c.Mark("hidden");c.Word(10,0);c.Emit(0x9b,1);c.Mark("visible");c.Word(10,1);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Size,"Sector discovery query exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
