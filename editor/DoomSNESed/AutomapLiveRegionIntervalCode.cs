namespace DoomSNESed {
 // Private combined BSP ancestry + all leaf-wall containment query. Context
 // grows to90 bytes; only0..11 are inputs,12..89 are scratch. Input width R8,
 // context R13; returns R8 span/R9 sector(or FFFF outside)/R10 valid status.
 // Invalid results must not be painted. No global-map bounds/raster yet.
 // R11/R12/R13 and RAMB/PBR preserved; ROMB becomes native map bank.
 // Separate prototype graphs are intentionally retained until correctness and
 // performance testing permit a shared compact production helper graph.
 public static class AutomapLiveRegionIntervalCode {
  public const int Bsp=48,Leaf=Bsp+AutomapLiveBspIntervalCode.Size,Size=Leaf+AutomapLiveLeafIntervalCode.Size;
  public const int CursorLeaf=Bsp+AutomapLiveBspCursorCode.Size,CursorSize=CursorLeaf+AutomapLiveLeafIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c){c.Word(0,88);c.Emit(0xbd,0x50);}
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildWithCursor(int address){return Build(address,true);}
  static byte[] Build(int address,bool cursor){
   int leaf=cursor?CursorLeaf:Leaf,size=cursor?CursorSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Live region interval crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Pointer(c);c.Emit(0xbb,0x30);
   if(cursor){c.Word(0,118);c.Emit(0xbd,0x50,0x17,0x40);}
   c.Call("bsp","bspReturn");
   c.Emit(0xba,0xca);c.If(9,"return");c.Call("leaf","leafReturn");
   c.Mark("return");Pointer(c);c.Emit(0x1b,0x40,0x9b,1);
   Bin.Require(c.Bytes.Count<=Bsp,"Live region wrapper exceeds BSP offset.");while(c.Bytes.Count<Bsp)c.Emit(1);
   c.Mark("bsp");c.Emit(cursor?AutomapLiveBspCursorCode.Build(address+Bsp):AutomapLiveBspIntervalCode.Build(address+Bsp));c.Mark("leaf");c.Emit(AutomapLiveLeafIntervalCode.Build(address+leaf));c.Finish();return c.Bytes.ToArray();
  }
 }
}

