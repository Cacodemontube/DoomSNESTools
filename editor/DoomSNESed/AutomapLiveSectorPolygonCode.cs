namespace DoomSNESed {
 // Private combined BSP/wall iterator. Same initialization as polygon cursor.
 // Context2304B with196..201 additionally used. Returns R10=1 polygon,
 // 0 exhausted,2 invalid; R8=count,R9=sector,R6=vertex buffer,R7=area.
 // Both BSP and leaf wall clipping share ONE exact clipping kernel.
 // Empty wall-clipped leaves are skipped. Caller may overwrite polygon buffers
 // after each yield. No raster/production hook. R11/R12/R13/banks preserved.
 public static class AutomapLiveSectorPolygonCode {
  public const int Cursor=138,Split=Cursor+AutomapLivePolygonCursorCode.SharedSize,
   Leaf=Split+AutomapLiveBspPolygonSplitCode.SharedSize,Clip=Leaf+AutomapLiveLeafPolygonCode.SharedSize,
   Size=Clip+AutomapLivePolygonClipCode.Size;
  public const int FixedCursor=104,FixedSplit=FixedCursor+AutomapLivePolygonCursorCode.FixedSharedSize,FixedLeaf=FixedSplit+AutomapLiveBspPolygonSplitCode.FixedSharedSize,FixedClip=FixedLeaf+AutomapLiveLeafPolygonCode.FixedSharedSize,FixedSize=FixedClip+AutomapLivePolygonClipCode.FixedSize;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address,int fixedContext=-1,int discoveryAddress=-1,int visibilityAddress=-1){
   int treeExtra=visibilityAddress>=0?32:0;
   int cursor=fixedContext>=0?FixedCursor:Cursor,split=(fixedContext>=0?FixedSplit:Split)+treeExtra,leaf=(fixedContext>=0?FixedLeaf:Leaf)+treeExtra,clip=treeExtra+(fixedContext>=0?FixedClip:Clip)+(discoveryAddress>=0?32:0),size=treeExtra+(fixedContext>=0?FixedSize:Size)+(discoveryAddress>=0?32:0);
   Bin.Require(address>=0&&address+size<=65536,"Sector polygon iterator crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,196);Store(c,12,198);
   c.Mark("next");c.Call("cursor","cursorDone");c.Word(0,1);c.Emit(0xba,0x3f,0x60);c.If(8,"return");Store(c,9,200);
   c.Emit(0x2e,0xb9,0x29,0xb6);Pointer(c,10,1792);c.Call("leaf","leafDone");c.Emit(0xba,0xca);c.If(9,"invalid");c.Word(0,3);c.Emit(0xb8,0x3f,0x60);c.If(12,"next");c.Word(10,1);Load(c,7,200);c.Jump("return");
   c.Mark("invalid");c.Word(2,3);Store(c,2,164);c.Word(8,0);c.Word(9,65535);c.Word(10,2);
   c.Mark("return");Load(c,12,198);Load(c,11,196);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=cursor,"Sector polygon wrapper exceeds cursor offset.");while(c.Bytes.Count<cursor)c.Emit(1);
   c.Mark("cursor");c.Emit(AutomapLivePolygonCursorCode.BuildShared(address+cursor,address+split,fixedContext,visibilityAddress));
   c.Emit(AutomapLiveBspPolygonSplitCode.BuildShared(address+split,address+clip,fixedContext));
   c.Mark("leaf");c.Emit(AutomapLiveLeafPolygonCode.BuildShared(address+leaf,address+clip,fixedContext,discoveryAddress));
   c.Emit(AutomapLivePolygonClipCode.Build(address+clip,fixedContext));c.Finish();return c.Bytes.ToArray();
  }
 }
}





