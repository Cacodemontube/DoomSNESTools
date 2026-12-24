namespace DoomSNESed {
 // Private compact replacement for the span builder. Equal adjacent column
 // ranges form rectangles; the retail color/sky/dither routines draw each one.
 // No source range, min/max or sentinel is edited. Backward clip data is live.
 internal static class RendererFloorRectangleCode {
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  static void W(AutomapSectorPolygonCode.Code c,int r,int value){if(value>=0&&value<=127||value>=65408&&value<=65535)c.Emit((byte)(0xa0+r),(byte)value);else c.Word(r,value);}
  static void M(AutomapSectorPolygonCode.Code c,int d,int s){c.Emit((byte)(0x20+d),(byte)(0xb0+s));}
  static void Go(AutomapSectorPolygonCode.Code c,int target,int bank,int codeBank){if(bank==codeBank){c.Word(15,target);c.Emit(1);}else {c.Word(0,target);c.Emit(0xa9,(byte)bank,0x3d,0x99,1);}}
  internal static RendererFloorBatchProgram Build(int pc,RendererWorkspaceLayout w,EngineRamLayout m,int bank,int colour,int stream,int objects,int codeBank=-1,bool fixedColourContinuation=false){
   Bin.Require(w!=null&&w.HighDetail&&m!=null&&pc>=0&&bank>=0x40&&bank<=0x5f,"Invalid rectangle floor layout.");if(codeBank<0)codeBank=bank;
   var c=new AutomapSectorPolygonCode.Code(pc,w.FloorStart);var p=new RendererFloorBatchProgram{Begin=pc};c.Emit(2);
   c.Emit(m.WordInstruction(false,2,"TRFloorsEnd"));S(c,2,0);c.Word(2,w.Floors);S(c,2,2);
   c.Emit(m.WordInstruction(false,3,"TRObjPlotPtr"));if(!fixedColourContinuation)S(c,3,4);if(!fixedColourContinuation){c.Emit(m.WordInstruction(false,2,"PTRLBuildDone"));S(c,2,28);}W(c,2,0);S(c,2,30);
   c.Emit(m.WordInstruction(false,1,"TRWallPlotPtr"));c.Emit(0xb3,0x3f,0x61);c.If(12,"fault");
   c.Emit(m.WordInstruction(false,4,"TRClipZonePtr0"));c.Emit(0xb4,0xc4);c.If(9,"wallEnd");c.Emit(0xb1,0x3f,0x64);c.If(12,"wallEnd");M(c,1,4);c.Mark("wallEnd");
   c.Word(2,w.Walls);c.Emit(0xb1,0x3f,0x62);c.If(12,"fault");c.Emit(0x21,0x62);W(c,0,2);c.Emit(0x23,0x50);c.If(13,"topEmpty");
   c.Emit(0xb4,0xc4);c.If(9,"topSubtract");c.Emit(0xb4,0x3f,0x63);c.If(12,"topEmpty");c.Mark("topSubtract");c.Emit(0x24,0x63);c.Jump("choose");c.Mark("topEmpty");W(c,4,0);
   c.Mark("choose");c.Emit(0xb1,0x3f,0x64);c.If(12,"top");M(c,3,1);c.Jump("arena");c.Mark("top");M(c,2,3);M(c,3,4);
   c.Mark("arena");S(c,2,6);W(c,0,7);c.Emit(0xb3,0x3f,0x60);c.If(12,"fault");c.Emit(0xe3);W(c,4,0);W(c,0,6);
   c.Mark("rows");c.Emit(0xb3,0x3f,0x60);c.If(12,"rowsDone");c.Emit(0x23,0x60,0xd4);W(c,2,144);c.Emit(0xb4,0x3f,0x62);c.If(12,"rows");c.Mark("rowsDone");S(c,4,8);
   c.Mark("floor");L(c,2,2);L(c,3,0);c.Emit(0xb2,0x3f,0x63);c.If(9,"finish");c.If(13,"fault");W(c,0,4);c.Emit(0x11,0xb2,0x50,0x41,0x12,0x9e,0x13,0xc0);S(c,2,10);S(c,3,12);W(c,0,72);c.Emit(0xb3,0x3f,0x60);c.If(13,"fault");
   L(c,1,2);c.Emit(0x12,0x41);M(c,3,2);W(c,4,1);c.Emit(0x23,0x74,0xb2,0x03,0x20,0x53);W(c,3,8);c.Emit(0x20,0x53);S(c,0,22);
   c.Mark("column");L(c,2,10);L(c,3,12);c.Emit(0xb3,0x3f,0x62);c.If(12,"nextFloor");L(c,1,2);c.Emit(0x20,0xb2,0x20,0x50);W(c,4,12);c.Emit(0x20,0x54,0x21,0x50,0x12,0x41);W(c,0,65535);c.Emit(0xb2,0x3f,0x60);c.If(9,"nextColumn");L(c,3,10);L(c,4,12);
   c.Mark("run");c.Emit(0xb3,0x3f,0x64);c.If(9,"runReady");c.Emit(0xd1,0xd1,0x15,0x41,0xb5,0x3f,0x62);c.If(8,"runReady");c.Emit(0xd3);c.Jump("run");
   c.Mark("runReady");S(c,3,14);c.Emit(0x13,0xb2,0x9e,0x14,0xb2,0xc0);S(c,3,18);S(c,4,20);W(c,0,144);c.Emit(0xb4,0x3f,0x60);c.If(13,"fault");c.Emit(0xb4,0x3f,0x63);c.If(12,"fault");
   c.Mark("band");L(c,2,18);L(c,3,8);c.Emit(0x23,0x52,0xe3);L(c,4,20);c.Emit(0xb3,0x3f,0x64);c.If(12,"endY");M(c,3,4);c.Mark("endY");S(c,3,24);M(c,12,3);c.Emit(0x2c,0x62,0xdc);M(c,3,2);c.Emit(0x23,0x4d);L(c,5,10);c.Emit(0x23,0x55);L(c,2,14);c.Emit(0x22,0x65,0xd2);L(c,6,22);W(c,4,256);L(c,1,6);
   L(c,7,2);W(c,0,8);c.Emit(0x27,0x50,0xb1,0x37);c.WordLabel(13,"span");c.Mark("span");c.Emit(0xb2,0x31,0xd1,0xd1,0xb3,0x31,0xd1,0xd1,0xb6,0x31,0xd1,0xd1,0x23,0x54,0x3c,1);
   c.Emit(0xd7,0xd7,0xb1,0x37);W(c,0,0);c.Emit(0x3d,0x31);if(!fixedColourContinuation){c.Emit(m.WordInstruction(true,1,"TRFloorPlotPtr"));L(c,3,6);c.Emit(m.WordInstruction(true,3,"TRObjPlotPtr"));L(c,2,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x22,0x50);c.Emit(m.WordInstruction(true,2,"TRFloorsEnd"));}int drawFix=-1;if(!fixedColourContinuation){drawFix=c.Bytes.Count;c.Word(0,0);c.Emit(m.WordInstruction(true,0,"PTRLBuildDone"));}
   p.Colour=pc+c.Bytes.Count;L(c,11,2);if(!fixedColourContinuation){c.Word(0,w.FloorRecordBytes);c.Emit(0x2b,0x60);}Go(c,colour+(fixedColourContinuation?0:3),bank,codeBank);
   p.Advance=pc+c.Bytes.Count;L(c,2,24);c.Emit(0xd2);L(c,3,20);c.Emit(0xb3,0x3f,0x62);c.If(13,"moreY");L(c,2,14);c.Emit(0xd2);S(c,2,10);c.Jump("column");c.Mark("moreY");S(c,2,18);c.Jump("band");
   c.Mark("nextColumn");L(c,2,10);c.Emit(0xd2);S(c,2,10);c.Jump("column");c.Mark("nextFloor");L(c,2,2);c.Word(0,w.FloorRecordBytes);c.Emit(0x22,0x50);S(c,2,2);c.Jump("floor");
   p.Fault=pc+c.Bytes.Count;c.Mark("fault");W(c,2,1);S(c,2,30);c.Mark("finish");if(!fixedColourContinuation){L(c,2,0);c.Emit(m.WordInstruction(true,2,"TRFloorsEnd"));L(c,11,4);c.Emit(m.WordInstruction(true,11,"TRObjPlotPtr"));}else c.Emit(m.WordInstruction(false,11,"TRObjPlotPtr"));if(!fixedColourContinuation){L(c,2,28);c.Emit(m.WordInstruction(true,2,"PTRLBuildDone"));}c.Emit(0xa4,0x5c,0xa0,0,0x3d,0x4e);Go(c,objects,bank,codeBank);
   p.Draw=pc+c.Bytes.Count;L(c,11,6);c.Emit(0xa0,0x5c,0x3f,0xdf);Go(c,stream,bank,codeBank);System.Func<int,int> map;p.Code=c.FinishCompacted(out map);p.Advance=pc+map(p.Advance-pc);p.Colour=pc+map(p.Colour-pc);p.Draw=pc+map(p.Draw-pc);p.Fault=pc+map(p.Fault-pc);if(drawFix>=0)Bin.W16(p.Code,map(drawFix)+1,p.Draw);Bin.Require(pc+p.Code.Length<=65536,"Rectangle floors cross code bank.");return p;
  }
 }
}







