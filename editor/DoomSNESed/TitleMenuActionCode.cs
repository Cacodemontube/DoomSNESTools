namespace DoomSNESed {
 // Development action dispatcher. Entry A=TitleMenuInputCode action, A/X16,
 // DPR0 and WRAM DBR mirror. Returns only0(stay) or1(proceed). Preserves X/Y.
 // Toggles use native FFFF-on/0000-off globals and refresh their checksum.
 // Audio/checksum calls require the existing initialized title sound driver.
 public static class TitleMenuActionCode {
  public const int Size=256,Music=0x734,Sounds=0x732,Song=0x6bf;
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Title action dispatcher exceeds bank.");var c=new TitleMenuInputCode.Code(address);c.Emit(0xda,0x5a);c.Word(0xc9,1);c.If(0xf0,"proceed");c.Word(0xc9,2);c.If(0xf0,"music");c.Word(0xc9,3);c.If(0xf0,"sounds");c.Jump("stay");
   c.Mark("music");c.Word(0xad,Music);c.Word(0x49,65535);c.Word(0x8d,Music);c.If(0xf0,"stop");c.Word(0xac,Song);c.Word(0xa9,6);c.Emit(0x22,0x6e,0x31,0x5c);c.Jump("checksum");
   c.Mark("stop");c.Word(0xa0,0);c.Word(0xa9,26);c.Emit(0x22,0x6e,0x31,0x5c);c.Jump("checksum");
   c.Mark("sounds");c.Word(0xad,Sounds);c.Word(0x49,65535);c.Word(0x8d,Sounds);
   c.Mark("checksum");c.Emit(0xc2,0x30,0x22,0xdd,0xff,0x50,0xc2,0x30);c.Jump("stay");
   c.Mark("proceed");c.Emit(0x7a,0xfa);c.Word(0xa9,1);c.Emit(0x60);c.Mark("stay");c.Emit(0x7a,0xfa);c.Word(0xa9,0);c.Emit(0x60);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Title action dispatcher exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(0xea);return c.Bytes.ToArray();
  }
 }
}
