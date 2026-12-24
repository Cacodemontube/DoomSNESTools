namespace DoomSNESed {
 // Private native-plane reader for table-free filling. R13 points at36 RAM
 // bytes: Q8 X/Y signed32(0/4), Q8 stepX/stepY signed16(8/10), output signed48
 // side/delta(12/18), plane y/dx/x/dy scratch(24..31), return scratch(32).
 // Coordinates must allow subtraction of signed16*256 without signed32 overflow.
 // ROMB:R14 supplies the native y,dx,x,dy plane and advances8 bytes.
 // R0..R11/flags/cache scratch (R11 restored), R12/R13 and banks preserved.
 // Only context12..33 written. No production hook installed.
 public static class AutomapWidePlaneCode {
  public static int SideEntryBytes {get;private set;}
  public const int Multiply=352,Size=Multiply+AutomapWideMultiplyCode.Size;
  public const int SideMultiply=208,SideSize=SideMultiply+AutomapWideMultiplyCode.Size,FixedSideMultiply=144,FixedSideSize=FixedSideMultiply+AutomapWideMultiplyCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Difference(AutomapSectorPolygonCode.Code c,int coordinate,int plane,int coefficient){
   Pointer(c,1,coordinate);c.Emit(0x12,0x41,0xd1,0xd1,0x11,0x41);Load(c,4,plane);
   c.Emit(0x13,0xb4,0xc0,0x23,0x95,0x24,0x4d);c.Word(5,0xff00);c.Emit(0x24,0x75,0x22,0x64,0x21,0x3d,0x63);Load(c,6,coefficient);
  }
  static void Step(AutomapSectorPolygonCode.Code c,int step,int coefficient,string label){
   Load(c,2,step);c.Word(1,0);c.Emit(0xb2,0xc2);c.If(10,label);c.Word(1,65535);c.Mark(label);Load(c,6,coefficient);
  }
  static void Store(AutomapSectorPolygonCode.Code c,int offset){Pointer(c,1,offset);c.Emit(0xb9,0x31,0xd1,0xd1,0xb8,0x31,0xd1,0xd1,0xb7,0x31);}
  static void SubtractStored(AutomapSectorPolygonCode.Code c,int offset){
   Pointer(c,1,offset);c.Emit(0x10,0x41,0x19,0xb0,0x69,0xb9,0x31,0xd1,0xd1,
    0x10,0x41,0x18,0xb0,0x3d,0x68,0xb8,0x31,0xd1,0xd1,
    0x10,0x41,0x17,0xb0,0x3d,0x67,0xb7,0x31);
  }
  public static byte[] Build(int address){return Build(address,true,true,Multiply);}
  public static byte[] BuildFromContext(int address){return Build(address,false,true,Multiply);}
  // Polygon clipping needs only the vertex side; do not calculate row deltas.
  public static byte[] BuildSideFromContext(int address,int fixedContext=-1){return Build(address,false,false,fixedContext>=0?FixedSideMultiply:SideMultiply,fixedContext);}
  static byte[] Build(int address,bool readPlane,bool delta,int multiply,int fixedContext=-1){
   Bin.Require(address>=0&&address+multiply+AutomapWideMultiplyCode.Size<=65536,"Wide map plane crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Pointer(c,1,32);c.Emit(0xbb,0x31);
   if(readPlane){Pointer(c,1,24);for(int i=0;i<4;i++)c.Emit(0x10,0xef,0xde,0x20,0x3d,0xef,0xde,0xb0,0x31,0xd1,0xd1);}
   Difference(c,4,24,26);c.Call("multiply","yProduct");Store(c,12);
   Difference(c,0,28,30);c.Call("multiply","xProduct");SubtractStored(c,12);
   if(delta){Step(c,10,26,"stepYExtended");c.Call("multiply","dyProduct");Store(c,18);
    Step(c,8,30,"stepXExtended");c.Call("multiply","dxProduct");SubtractStored(c,18);}
   Load(c,11,32);c.Emit(0x9b,1);
   if(!readPlane&&!delta)SideEntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=multiply,"Wide map plane exceeds multiply offset.");
   while(c.Bytes.Count<multiply)c.Emit(1);c.Mark("multiply");c.Emit(AutomapWideMultiplyCode.Build(address+multiply));c.Finish();return c.Bytes.ToArray();
  }
 }
}




