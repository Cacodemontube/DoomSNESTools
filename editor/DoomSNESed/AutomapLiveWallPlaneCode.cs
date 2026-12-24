namespace DoomSNESed {
 // Private live native-segment -> wall halfplane decoder. Map ROMB:R14 is
 // an11-byte segment; EMVERTEXES at native RAM84 biases its vertex pointers.
 // R13=context, output plane yA,dx,xA,dy at24..31; R10=1 valid,0 if an endpoint
 // difference exceeds signed16. R14 advances to next segment(+11).
 // Writes only context24..31/54..69. R7/R8/R11/R12/R13 and banks preserved.
 // No containment/raster/production hook here; callers must handle invalid status.
 public static class AutomapLiveWallPlaneCode {
  public const int Size=272,FixedSize=136;public static int EntryBytes {get;private set;}
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset,1);}
  static void Read(AutomapSectorPolygonCode.Code c){c.Emit(0x19,0xef,0xde,0x29,0x3d,0xef,0xde);}
  public static byte[] Build(int address,int fixedContext=-1){
   int size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Live wall decoder crosses program bank.");
   if(fixedContext>=0)return BuildFixed(address,fixedContext);
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,54);Store(c,14,56);
   Read(c);Store(c,9,58);Read(c);Store(c,9,60);
   Load(c,9,58);c.Emit(0x3d,0xa0,0x42,0x1e,0x59);Read(c);Store(c,9,62);Read(c);Store(c,9,64);
   Load(c,9,60);c.Emit(0x3d,0xa0,0x42,0x1e,0x59);Read(c);Store(c,9,66);Read(c);Store(c,9,68);
   Load(c,2,66);Load(c,3,62);c.Emit(0x19,0xb2,0x63);c.If(15,"invalid");Store(c,9,26);
   Load(c,2,68);Load(c,3,64);c.Emit(0x19,0xb2,0x63);c.If(15,"invalid");Store(c,9,30);
   Load(c,9,62);Store(c,9,28);Load(c,9,64);Store(c,9,24);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(10,0);
   c.Mark("return");Load(c,14,56);c.Word(0,11);c.Emit(0x2e,0x50);Load(c,11,54);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=size,"Live wall decoder exceeds allocation.");while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
  static byte[] BuildFixed(int address,int context){
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,54);Store(c,14,56);
   // Keep the vertex refs and endpoints in registers. Repeated point queries
   // previously spilled/reloaded all six words for every wall they tested.
   Read(c);c.Emit(0x22,0xb9);Read(c);c.Emit(0x23,0xb9,0x3d,0xa6,0x42);
   c.Emit(0x1e,0xb6,0x52);Read(c);c.Emit(0x24,0xb9);Read(c);c.Emit(0x25,0xb9);
   c.Emit(0x1e,0xb6,0x53);Read(c);c.Emit(0x12,0xb9,0x64);c.If(15,"invalid");Store(c,2,26);
   Read(c);c.Emit(0x12,0xb9,0x65);c.If(15,"invalid");Store(c,2,30);Store(c,4,28);Store(c,5,24);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(10,0);
   c.Mark("return");Load(c,14,56);c.Word(0,11);c.Emit(0x2e,0x50);Load(c,11,54);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=FixedSize,"Fixed live wall decoder exceeds allocation.");while(c.Bytes.Count<FixedSize)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}




