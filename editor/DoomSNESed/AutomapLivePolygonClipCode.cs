namespace DoomSNESed {
 // Private convex Q8 polygon clipper. R8=count0..32,R9=input pointer,R10=output
 // pointer,R12=0 retain side>=0 or1 retain side<=0,R13=context128B. Buffers
 // contain8-byte signed32 X/Y vertices, must be disjoint/aligned/nonwrapping,
 // and each has32-vertex capacity. Plane y/dx/x/dy is atcontext24..31.
 // Returns R8=output count,R9=valid status,R10=original output pointer.
 // Capacity/polarity failure returns count0/status0; partial output must not paint.
 // Deduplicates adjacent/closing vertices; exact zero endpoints are retained.
 // Only context0..7/12..17/32..33/40..125 and output buffer written.
 // R11/R12/R13 and banks preserved; other regs/cache/flags scratch.
 public static class AutomapLivePolygonClipCode {
  public const int Side=1196,Intersection=Side+AutomapClipSideCode.Size,Size=Intersection+AutomapClipIntersectionCode.Size;
  public const int FixedSide=960,FixedSize=FixedSide+AutomapClipSideCode.FixedSize+AutomapClipIntersectionCode.FixedSize;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Copy(AutomapSectorPolygonCode.Code c,int from,int to,int bytes){Pointer(c,1,from);Pointer(c,3,to);for(int i=0;i<bytes;i+=2)c.Emit(0x12,0x41,0xb2,0x33,0xd1,0xd1,0xd3,0xd3);}
  static void OutputPointer(AutomapSectorPolygonCode.Code c,int r,bool last){Load(c,2,92);if(last)c.Emit(0xe2);for(int i=0;i<3;i++)c.Emit(0x22,0x52);Load(c,3,86);c.Emit((byte)(0x10+r),0xb2,0x53);}
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address,int fixedContext=-1){
   int side=fixedContext>=0?FixedSide:Side,intersection=side+(fixedContext>=0?AutomapClipSideCode.FixedSize:AutomapClipSideCode.Size),size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Live polygon clip crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,80);Store(c,12,82);Store(c,9,84);Store(c,10,86);Store(c,8,88);Store(c,8,90);Store(c,9,94);c.Word(2,0);Store(c,2,92);
   c.Word(0,2);c.Emit(0xbc,0x3f,0x60);c.If(13,"invalid");c.Word(0,33);c.Emit(0xb8,0x3f,0x60);c.If(13,"invalid");c.Emit(0xb8,0xc8);c.If(9,"valid");
   Load(c,2,88);c.Emit(0xe2);for(int i=0;i<3;i++)c.Emit(0x22,0x52);Load(c,3,84);c.Emit(0x16,0xb2,0x53);c.Call("evaluate","lastEvaluated");Store(c,2,110);Copy(c,0,96,8);Copy(c,12,104,6);
   c.Mark("vertex");Load(c,6,94);c.Call("evaluate","currentEvaluated");Store(c,2,112);Load(c,3,110);c.Emit(0xb2,0x3f,0x63);c.If(9,"noIntersection");
   Copy(c,96,40,8);Copy(c,0,48,8);Copy(c,104,56,6);Copy(c,12,62,6);c.Word(0,40);c.Emit(0x2d,0x50);c.Call("intersection","intersected");c.Word(0,40);c.Emit(0x2d,0x60);
   Pointer(c,6,68);c.Call("emit","intersectionEmitted");c.Emit(0xba,0xca);c.If(9,"invalid");
   c.Mark("noIntersection");Load(c,2,112);c.Emit(0xb2,0xc2);c.If(9,"advance");Pointer(c,6,0);c.Call("emit","currentEmitted");c.Emit(0xba,0xca);c.If(9,"invalid");
   c.Mark("advance");Copy(c,0,96,8);Copy(c,12,104,6);Load(c,2,112);Store(c,2,110);Load(c,2,94);c.Word(0,8);c.Emit(0x22,0x50);Store(c,2,94);Load(c,2,90);c.Emit(0xe2);Store(c,2,90);c.Emit(0xb2,0xc2);c.If(8,"vertex");
   Load(c,2,92);c.Word(0,2);c.Emit(0xb2,0x3f,0x60);c.If(12,"valid");OutputPointer(c,4,true);Load(c,6,86);
   for(int i=0;i<4;i++){c.Emit(0x12,0x46,0x13,0x44,0xb2,0x3f,0x63);c.If(8,"valid");c.Emit(0xd6,0xd6,0xd4,0xd4);}
   Load(c,2,92);c.Emit(0xe2);Store(c,2,92);
   c.Mark("valid");Load(c,8,92);c.Word(9,1);c.Jump("return");c.Mark("invalid");c.Word(8,0);c.Word(9,0);
   c.Mark("return");Load(c,10,86);Load(c,12,82);Load(c,11,80);c.Emit(0x9b,1);
   c.Mark("evaluate");Store(c,11,124);c.Emit(0x21,0xb6);for(int i=0;i<8;i+=2){c.Emit(0x12,0x41);Store(c,2,i);c.Emit(0xd1,0xd1);}c.Call("side","sideEvaluated");
   c.Word(2,1);c.Emit(0xb7,0xc8,0x20,0xc9);c.If(9,"evaluateReturn");c.Emit(0xb7,0xc7);c.If(11,"evaluateNegative");c.Word(0,1);c.Emit(0x12,0xb0,0x6c);c.Jump("evaluateReturn");c.Mark("evaluateNegative");c.Emit(0x22,0xbc);
   c.Mark("evaluateReturn");Load(c,11,124);c.Emit(0x9b,1);
   c.Mark("emit");Store(c,11,122);Load(c,2,92);c.Emit(0xb2,0xc2);c.If(9,"emitWrite");OutputPointer(c,4,true);c.Emit(0x21,0xb6);
   for(int i=0;i<4;i++){c.Emit(0x12,0x41,0x13,0x44,0xb2,0x3f,0x63);c.If(8,"emitWrite");c.Emit(0xd1,0xd1,0xd4,0xd4);}
   c.Word(10,1);c.Jump("emitReturn");
   c.Mark("emitWrite");Load(c,2,92);c.Word(0,32);c.Emit(0xb2,0x3f,0x60);c.If(13,"emitOverflow");OutputPointer(c,4,false);c.Emit(0x21,0xb6);
   for(int i=0;i<4;i++)c.Emit(0x12,0x41,0xb2,0x34,0xd1,0xd1,0xd4,0xd4);
   Load(c,2,92);c.Emit(0xd2);Store(c,2,92);c.Word(10,1);c.Jump("emitReturn");c.Mark("emitOverflow");c.Word(10,0);
   c.Mark("emitReturn");Load(c,11,122);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=side,"Live polygon clip entry exceeds side offset.");while(c.Bytes.Count<side)c.Emit(1);
   c.Mark("side");c.Emit(AutomapClipSideCode.Build(address+side,fixedContext));c.Mark("intersection");c.Emit(AutomapClipIntersectionCode.Build(address+intersection,fixedContext<0?-1:fixedContext+40));c.Finish();return c.Bytes.ToArray();
  }
 }
}







