namespace DoomSNESed {
 // Development-only read-only surface selector. R0=live floor palette byte,
 // or256 when the native player/sector/ground requirement is not satisfied.
 // Scratch R0..R3; preserves R4..R14 and banks. No global scratch allocation.
 public static class PlayerSurfaceLookupCode {
  public const int Size=256,None=256,SectorData=0x3080,SectorStride=14,MaxSectors=205;
  public static void VerifyRetail(byte[] rom){PickupMagnetFloorCode.ValidateLayout(rom);}
  public static byte[] Build(int address,bool groundedOnly=true,int continuation=-1){
   Bin.Require(address>=0&&address+Size<=65536,"Player surface lookup exceeds its bank.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MPPlayerObject"));c.Word(2,0x5a8e);c.Emit(0xb1,0x3f,0x62);c.If(8,"none");
   c.Word(1,0x5aa4);c.Emit(0x3d,0x41,0x22,0xb0); // sector byte at player+22
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"EMNUMSECTORS"));c.Emit(0x20,0xb1);c.If(9,"none");c.Word(3,MaxSectors+1);c.Emit(0xb1,0x3f,0x63);c.If(13,"none");
   c.Emit(0xb2,0x3f,0x61);c.If(13,"none");c.Emit(0xb2,0x3f,0x8e,0x22,0xb0); // sector*14
   if(groundedOnly){
    c.Word(1,SectorData+2);c.Emit(0xb2,0x11,0x51,0x41,0x23,0xb0);c.Word(1,0x5a9c);c.Emit(0x41,0xb3,0x3f,0x60);c.If(7,"none");
   }
   c.Word(1,SectorData+8);c.Emit(0xb2,0x11,0x51,0x3d,0x41);c.Jump("return");
   c.Mark("none");c.Word(0,None);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{Bin.Require(continuation<=65535,"Invalid surface lookup continuation.");c.Word(15,continuation);c.Emit(1);}c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Player surface lookup exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
