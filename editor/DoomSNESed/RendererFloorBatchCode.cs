namespace DoomSNESed {
 // Experimental high-detail draw-phase batching. Wall heads are dead scratch
 // after the last wall column; VSegs, backward clipping data and objects stay intact.
 // Native span/color/pixel routines are used unchanged for each bounded band.
 internal sealed class RendererFloorBatchProgram {
  internal byte[] Code;internal int Begin,Advance,Colour,Draw,Fault;
 }
 internal static class RendererFloorBatchCode {
  // Control words at consumed wall-head table: realEnd,currentFloor,objEnd,
  // arena,capacity,rowStep,x,originalMinMax,range,nextRange,y,maxY,rangePtr,
  // bandEnd,maxX,reserved,savedBuildDone,status.
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  static void Move(AutomapSectorPolygonCode.Code c,int d,int s){c.Emit((byte)(0x20+d),(byte)(0xb0+s));}
  static void Far(AutomapSectorPolygonCode.Code c,int pc,int bank){c.Word(0,pc);c.Emit(0xa9,(byte)bank,0x3d,0x99,1);}
  internal static RendererFloorBatchProgram Build(int pc,RendererWorkspaceLayout w,EngineRamLayout m,int nativeBank,int floorEntry,int colourEntry,int floorStream,int objects,bool topOnly=false,int control=-1,bool preserveClip=true){
   Bin.Require(w!=null&&w.HighDetail&&m!=null&&pc>=0&&nativeBank>=0x40&&nativeBank<0x60,"Floor batching requires a native high-detail draw layout.");
   var c=new AutomapSectorPolygonCode.Code(pc,control<0?w.WallPlots:control);var result=new RendererFloorBatchProgram{Begin=pc};c.Emit(2);
   c.Emit(m.WordInstruction(false,2,"TRFloorsEnd"));S(c,2,0);c.Word(2,w.Floors);S(c,2,2);c.Emit(m.WordInstruction(false,3,"TRObjPlotPtr"));S(c,3,4);c.Emit(m.WordInstruction(false,2,"PTRLBuildDone"));S(c,2,32);c.Word(2,0);S(c,2,34);
   c.Emit(m.WordInstruction(false,1,"TRWallPlotPtr"));if(preserveClip){c.Emit(m.WordInstruction(false,4,"TRClipZonePtr0"));c.Emit(0xb4,0xc4);c.If(9,"wallLimitReady");c.Emit(0xb1,0x3f,0x64);c.If(12,"wallLimitReady");Move(c,1,4);c.Mark("wallLimitReady");}c.Word(2,w.Walls);c.Emit(0xb1,0x3f,0x62);c.If(12,"fault");c.Emit(0xb3,0x3f,0x61);c.If(12,"fault");c.Emit(0xb3,0xc3);c.If(9,"fault");c.Word(0,2);c.Emit(0x23,0x50);c.Emit(0x21,0x62);if(preserveClip){c.Emit(m.WordInstruction(false,4,"TRClipZonePtr0"));c.Emit(0xb4,0xc4);c.If(9,"topSubtract");c.Emit(0xb4,0x3f,0x63);c.If(12,"topEmpty");c.Mark("topSubtract");c.Emit(0x24,0x63);c.Jump("capacityReady");c.Mark("topEmpty");c.Word(4,0);c.Mark("capacityReady");}else {c.Word(4,0);c.Emit(0x24,0x63);}c.Emit(0xb1,0x3f,0x64);if(topOnly)c.Jump("top");else c.If(12,"top");Move(c,3,1);c.Jump("arenaChosen");c.Mark("top");Move(c,2,3);Move(c,3,4);c.Mark("arenaChosen");S(c,2,6);S(c,3,8);c.Word(0,7);c.Emit(0xb3,0x3f,0x60);c.If(12,"fault");c.Emit(0xe3);c.Word(4,0);c.Word(0,6);
   c.Mark("rows");c.Emit(0xb3,0x3f,0x60);c.If(12,"rowsDone");c.Emit(0x23,0x60,0xd4);c.Word(2,144);c.Emit(0xb4,0x3f,0x62);c.If(12,"rows");c.Mark("rowsDone");S(c,4,10);c.Word(2,1);S(c,2,30);c.Word(0,144);c.Emit(0xb4,0x3f,0x60);c.If(8,"widthReady");L(c,3,8);c.Emit(0xe3);c.Word(4,0);c.Word(0,864);c.Mark("widthLoop");c.Emit(0xb3,0x3f,0x60);c.If(12,"widthDone");c.Emit(0x23,0x60,0xd4,0xd4);c.Word(2,72);c.Emit(0xb4,0x3f,0x62);c.If(12,"widthLoop");c.Mark("widthDone");S(c,4,30);c.Mark("widthReady");
   c.Mark("floor");L(c,2,2);L(c,3,0);c.Emit(0xb2,0x3f,0x63);c.If(9,"finish");c.If(13,"fault");c.Word(0,w.Floors);c.Emit(0xb2,0x3f,0x60);c.If(12,"fault");c.Word(0,w.Walls);c.Emit(0xb3,0x3f,0x60);c.If(13,"checkFullEnd");c.Jump("floorValid");c.Mark("checkFullEnd");c.If(8,"fault");c.Mark("floorValid");c.Word(0,4);c.Emit(0x11,0xb2,0x50,0x10,0x41);S(c,0,14);c.Emit(0x12,0x9e,0x13,0xc0);S(c,2,12);S(c,3,28);c.Word(0,72);c.Emit(0xb3,0x3f,0x60);c.If(13,"fault");c.Emit(0xb2,0x3f,0x63);c.If(13,"checkEqualX");c.Jump("column");c.Mark("checkEqualX");c.If(8,"fault");
   c.Mark("column");L(c,2,12);L(c,3,28);c.Emit(0xb2,0x3f,0x63);c.If(12,"columnValid");c.If(9,"columnValid");L(c,2,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x22,0x50);S(c,2,2);c.Jump("floor");
   c.Mark("columnValid");L(c,1,2);L(c,2,12);c.Emit(0x20,0xb2,0x20,0x50);c.Word(3,12);c.Emit(0x20,0x53,0x21,0x50);S(c,1,24);c.Emit(0x12,0x41,0xd1,0xd1,0x13,0x41);S(c,2,16);S(c,3,18);c.Word(0,65535);c.Emit(0xb2,0x3f,0x60);c.If(9,"nextColumn");c.Emit(0x13,0xb2,0x9e,0x14,0xb2,0xc0);c.Word(0,144);c.Emit(0xb4,0x3f,0x60);c.If(13,"fault");c.Emit(0xb3,0x3f,0x64);c.If(12,"rangeValid");c.If(9,"rangeValid");c.Jump("fault");c.Mark("rangeValid");S(c,3,20);S(c,4,22);L(c,2,12);L(c,3,30);c.Emit(0x23,0x52,0xe3);L(c,4,28);c.Emit(0xb3,0x3f,0x64);c.If(12,"endXReady");Move(c,3,4);c.Mark("endXReady");S(c,3,38);c.Emit(0xd3,0x23,0x53);L(c,1,2);c.Word(0,12);c.Emit(0x21,0x50,0x21,0x53);S(c,1,36);c.Emit(0x12,0x41);S(c,2,18);L(c,2,30);c.Emit(0xe2);c.If(9,"band");c.Word(2,143);S(c,2,26);c.Jump("submit");
   c.Mark("band");L(c,2,20);L(c,3,10);c.Emit(0x23,0x52,0xe3);L(c,4,22);c.Emit(0xb3,0x3f,0x64);c.If(12,"endY");Move(c,3,4);c.Mark("endY");S(c,3,26);c.Emit(0x23,0x4d,0x23,0x52);L(c,1,24);c.Emit(0xb3,0x31);c.Mark("submit");L(c,2,12);L(c,3,38);c.Emit(0x23,0x4d,0x23,0x52);L(c,1,2);c.Word(0,4);c.Emit(0x21,0x50,0xb3,0x31);L(c,2,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x22,0x50);c.Emit(m.WordInstruction(true,2,"TRFloorsEnd"));L(c,2,6);c.Emit(m.WordInstruction(true,2,"TRObjPlotPtr"));c.Word(2,0);int drawFix=c.Bytes.Count;c.Word(2,0);c.Emit(m.WordInstruction(true,2,"PTRLBuildDone"));L(c,8,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x28,0x60);Far(c,floorEntry+3,nativeBank);
   result.Advance=pc+c.Bytes.Count;c.Mark("advance");L(c,1,24);L(c,2,16);c.Emit(0xb2,0x31);L(c,1,36);L(c,2,18);c.Emit(0xb2,0x31);L(c,1,2);c.Word(0,4);c.Emit(0x21,0x50);L(c,2,14);c.Emit(0xb2,0x31);L(c,2,30);c.Emit(0xe2);c.If(8,"nextBand");L(c,2,26);c.Emit(0xd2);L(c,3,22);c.Emit(0xb2,0x3f,0x63);c.If(12,"moreY");c.If(9,"moreY");c.Mark("nextColumn");L(c,2,12);c.Emit(0xd2);S(c,2,12);c.Jump("column");c.Mark("nextBand");L(c,2,38);c.Emit(0xd2);S(c,2,12);c.Jump("column");c.Mark("moreY");S(c,2,20);c.Jump("band");
   result.Fault=pc+c.Bytes.Count;c.Mark("fault");c.Word(2,1);S(c,2,34);c.Mark("finish");L(c,2,0);c.Emit(m.WordInstruction(true,2,"TRFloorsEnd"));L(c,2,4);c.Emit(m.WordInstruction(true,2,"TRObjPlotPtr"));L(c,2,32);c.Emit(m.WordInstruction(true,2,"PTRLBuildDone"));Move(c,11,2);L(c,11,4);c.Emit(0xa4,0x5c,0xa0,0,0x3d,0x4e);Far(c,objects,nativeBank);
   result.Colour=pc+c.Bytes.Count;L(c,11,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x2b,0x60);Far(c,colourEntry+3,nativeBank);
   result.Draw=pc+c.Bytes.Count;L(c,11,6);c.Emit(0xa0,0x5c,0x3f,0xdf);Far(c,floorStream,nativeBank);
   c.Finish();var bytes=c.Bytes.ToArray();Bin.W16(bytes,drawFix+1,result.Draw);Bin.Require(pc+bytes.Length<=65536,"Floor batch code crosses ROM bank.");result.Code=bytes;return result;
  }
 }
}







