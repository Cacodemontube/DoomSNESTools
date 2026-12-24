namespace DoomSNESed {
 // R0 signed8.8 velocity (-32768..32767), R2 moving ticks, R3 elapsed.
 // Returns symmetric fixed-point scaled velocity. R1/R4..R6/R14 scratch;
 // R2/R3/R7..R13 and all RAM preserved. Caller sets ROMBR to this code's bank.
 public static class SteppedMovementScaleCode {
  public const int Table=192,Size=272;
  public static byte[] Build(int address,int continuation=-1){return Generate(address,continuation,Table,Size);}
  public static byte[] BuildCompact(int address,int continuation=-1){return Generate(address,continuation,112,192);}
  static byte[] Generate(int address,int continuation,int table,int size){Bin.Require(continuation>=-1&&continuation<=65535,"Stepped movement continuation exceeds code bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(0x23,0xb3);c.If(9,"zero");c.Word(6,40);c.Emit(0xb3,0x3f,0x66);c.If(13,"zero");c.Emit(0xb2,0x3f,0x63);c.If(9,"return");c.If(13,"zero");c.Emit(0x22,0xb2);c.If(9,"zero");c.Emit(0x21,0xb0);
   c.Word(14,address+table);c.Emit(0xb3,0x53,0x2e,0x50,0x16,0xef,0xde,0x26,0x3d,0xef,0xb2,0x3d,0x9f,0x26,0xb4,0x20,0xb1);c.Emit(0x3d,0x9f,0x24,0x54,0x20,0x04,0x21,0xb1);c.If(10,"return");c.Emit(0x24,0xb4);c.If(9,"return");c.Emit(0xd0);c.Jump("return");c.Mark("zero");c.Word(0,0);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(c.Bytes.Count<=table&&address>=0&&address+size<=65536,"Stepped velocity scaler exceeds bank.");while(c.Bytes.Count<table)c.Emit(1);for(int i=0;i<40;i++){int ratio=i==0?0:32768/i;c.Emit((byte)ratio,(byte)(ratio>>8));}return c.Bytes.ToArray();
  }
 }
}
