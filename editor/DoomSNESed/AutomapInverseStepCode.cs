namespace DoomSNESed {
 // Private table-free fill prerequisite. Native RAM sine/cosine/scale -> Q8
 // world-space horizontal pixel step R7/R8, truncated toward zero.
 // R9=1 when native scale is valid (0300..7FFF), otherwise zero/zero with R9=0.
 // R0..R6/R9/R14/flags/cache scratch; R10/R11/R12/R13, all RAM/banks preserved.
 // Does not install a ROM hook or yet calculate the row's starting coordinate.
 public static class AutomapInverseStepCode {
  public const int Divide=256,Size=Divide+AutomapSectorDivideCode.Size;
  public const int CompactDivide=176,CompactSize=CompactDivide+AutomapSectorDivideCode.CompactSize;
  static void Component(AutomapSectorPolygonCode.Code c,int ram,string label){
   c.Emit(0x3d,0xa4,(byte)(ram/2));c.Word(3,0);c.Emit(0xb4,0xc4);c.If(10,label+"Abs");
   c.Word(3,1);c.Word(0,0);c.Emit(0x14,0xb0,0x64);
   c.Mark(label+"Abs");c.Emit(0x17,0xb4,0xc0,0x24,0x4d);c.Word(1,0xff00);c.Emit(0x24,0x71);
   c.Call("division",label+"Divided");c.Emit(0xb3,0xc3);c.If(9,label+"Signed");
   c.Word(0,0);c.Emit(0x16,0xb0,0x66);c.Mark(label+"Signed");
  }
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address){return BuildCore(address,false);}
  public static byte[] BuildCompact(int address){return BuildCore(address,true);}
  static byte[] BuildCore(int address,bool compact){
   int divide=compact?CompactDivide:Divide,size=compact?CompactSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Inverse map step crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(0x2e,0xbb);c.Word(9,0);
   c.Emit(0x3d,0xa5,0x34);c.Word(4,0x300);c.Emit(0xb5,0x3f,0x64);c.If(12,"invalid");
   c.Word(4,0x8000);c.Emit(0xb5,0x3f,0x64);c.If(13,"invalid");
   Component(c,0x10,"cos");c.Emit(0x22,0xb6);
   Component(c,0x0e,"sin");c.Emit(0x27,0xb2,0x28,0xb6);c.Word(9,1);c.Jump("return");
   c.Mark("invalid");c.Word(7,0);c.Word(8,0);
   c.Mark("return");c.Emit(0x2b,0xbe,0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=divide,"Inverse map step exceeds divider offset.");
   while(c.Bytes.Count<divide)c.Emit(1);c.Mark("division");c.Emit(compact?AutomapSectorDivideCode.BuildCompact():AutomapSectorDivideCode.Build());c.Finish();return c.Bytes.ToArray();
  }
 }
}

