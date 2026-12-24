namespace DoomSNESed {
 // Experimental packed binary snapshots. Three18-byte rows retain ORIGINAL
 // floor/background classes. Compute8 candidate bits together, then perform
 // the canonical exact world query only for candidate pixels. No propagation.
 internal static class AutomapLivePackedBoundaryPassCode {
  internal const int Size=640;
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  static void Advance(AutomapSectorPolygonCode.Code c,int coordinate,int step){L(c,6,step);L(c,9,238);c.Emit(0x15,0xb9,0x3d,0x9f);L(c,2,coordinate);L(c,1,coordinate+2);c.Emit(0x22,0x54,0x21,0x3d,0x55);S(c,2,coordinate);S(c,1,coordinate+2);}
  static void RowWord(AutomapSectorPolygonCode.Code c,int row,int reg,int delta=0){L(c,3,row);c.Emit(0x20,0xb1,0x20,0x03,0x20,0x03,0x23,0x50);if(delta!=0){c.Word(0,delta);c.Emit(0x23,0x50);}c.Emit((byte)(0x10+reg),0x43);}
  static void Clear(AutomapSectorPolygonCode.Code c,string label){c.Word(2,0);c.Word(4,9);c.Mark(label);c.Emit(0xb2,0x33,0xd3,0xd3,0xe4);c.If(8,label);}
  internal static byte[] Build(int address,int context,int origin,int point,int snapshot){
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);S(c,11,254);S(c,12,252);L(c,2,224);c.Emit(0xb2,0xc2);c.If(9,"done");
   c.Word(3,context+256);S(c,3,236);Clear(c,"clearFirst");c.Word(3,context+274);S(c,3,240);c.Word(12,0);c.Word(1,0);c.Emit(0x22,0xbc);c.Call("snapshot","firstRow");
   c.Word(3,context+292);S(c,3,250);c.Word(12,1);c.Word(1,0);c.Emit(0x22,0xbc);c.Call("snapshot","secondRow");c.Word(12,0);
   c.Mark("row");c.Emit(0x20,0xbc,0x20,0x50);c.Word(3,context+3040);c.Emit(0x23,0x50,0x12,0x43);S(c,2,222);c.Word(1,0);
   c.Mark("block");L(c,2,222);c.Word(3,1);c.Emit(0xb2,0x73);c.If(9,"skipBlock");RowWord(c,240,7);c.Emit(0x22,0xb7,0x22,0x03,0x13,0xb7,0x57,0x22,0xc3);RowWord(c,236,4);c.Emit(0x22,0xc4);RowWord(c,250,4);c.Emit(0x22,0xc4);
   c.Emit(0xb1,0xc1);c.If(9,"noLeft");RowWord(c,240,4,-2);c.Word(3,1);c.Emit(0xb4,0x73);c.If(9,"noLeft");c.Word(3,128);c.Emit(0x22,0xc3);c.Mark("noLeft");
   c.Word(3,64);c.Emit(0xb1,0x3f,0x63);c.If(9,"noRight");RowWord(c,240,4,2);c.Word(3,128);c.Emit(0xb4,0x73);c.If(9,"noRight");c.Word(3,1);c.Emit(0x22,0xc3);c.Mark("noRight");
   c.Emit(0x27,0x4f,0x22,0x77);c.Word(3,255);c.Emit(0x22,0x73);S(c,2,220);
   c.Mark("pixel");L(c,2,220);c.Word(3,128);c.Emit(0xb2,0x73);c.If(9,"nextPixel");S(c,1,238);L(c,7,8);L(c,8,10);c.Emit(0x29,0xbc);c.Call("origin","originDone");S(c,2,0);S(c,1,2);S(c,4,4);S(c,3,6);Advance(c,0,8);Advance(c,4,10);
   c.Call("point","pointDone");c.Emit(0xba,0xca);c.If(9,"restore");c.Word(0,65535);c.Emit(0xb9,0x3f,0x60);c.If(9,"restore");c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0xb0,0x4e);L(c,1,238);c.Emit(0x22,0xbc,0x4c);
   c.Mark("restore");L(c,1,238);c.Mark("nextPixel");c.Emit(0xd1);L(c,2,220);c.Emit(0x22,0x52);S(c,2,220);c.Word(3,7);c.Emit(0xb1,0x73);c.If(8,"pixel");c.Jump("nextBlock");
   c.Mark("skipBlock");c.Word(0,8);c.Emit(0x21,0x50);c.Mark("nextBlock");L(c,2,222);c.Emit(0x22,0x03);S(c,2,222);c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(12,"block");
   L(c,2,236);L(c,3,240);L(c,4,250);S(c,3,236);S(c,4,240);S(c,2,250);c.Emit(0xdc);c.Word(0,144);c.Emit(0xbc,0x3f,0x60);c.If(13,"done");L(c,3,250);c.Word(0,143);c.Emit(0xbc,0x3f,0x60);c.If(9,"clearLast");c.Emit(0xdc);c.Word(1,0);c.Emit(0x22,0xbc);c.Call("snapshot","nextRow");c.Emit(0xec);c.Jump("row");c.Mark("clearLast");Clear(c,"clearEnd");c.Jump("row");
   c.Mark("done");c.Word(1,0);c.Word(2,0);c.Emit(0x3d,0x4c);L(c,12,252);L(c,11,254);c.Word(10,0);c.Emit(0x9b,1);
   c.Mark("snapshot");c.Word(15,snapshot);c.Emit(1);c.Mark("origin");c.Word(15,origin);c.Emit(1);c.Mark("point");c.Word(15,point);c.Emit(1);
   Bin.Require(c.Bytes.Count<=Size,"Packed cleanup exceeds allocation: "+c.Bytes.Count);while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
