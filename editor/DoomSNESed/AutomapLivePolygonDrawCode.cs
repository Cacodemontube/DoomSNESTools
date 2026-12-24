namespace DoomSNESed {
 // Private complete polygon fill for a supplied Q8 viewport polygon.
 // Fixed scratch context must be known at generation; floor workspace only
 // after world drawing. R13=context,R8=input count, initial polygon at+1536.
 // Native map/view/scale/heading/strip and bitmap must already be configured.
 // Returns R10=0 complete,2 invalid. R11/R12/R13/POR/RAMB/PBR preserved;
 // ROMB becomes map bank. Writes context0..125/128..225/256..3039 and bitmap.
 // Optional edge correction also writes context234..255; requires viewport steps.
 public static class AutomapLivePolygonDrawCode {
  public const int Sector=152,Transform=Sector+AutomapLiveSectorPolygonCode.FixedSize,
   Raster=Transform+AutomapLivePolygonTransformCode.FixedSize,Size=Raster+AutomapSectorFastPolygonCode.RecordedCompactSize;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address,int context,int repairAddress=-1,int discoveryAddress=-1,int visibilityAddress=-1){
   int extra=(discoveryAddress>=0?32:0)+(visibilityAddress>=0?32:0),transform=Transform+extra,raster=Raster+extra,size=Size+extra;
   Bin.Require(address>=0&&address+size<=65536&&context>=0&&context+3040<=65536,"Polygon draw exceeds bank/workspace.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,216);Store(c,12,218);c.Word(2,0);Store(c,2,164);Store(c,2,224);
   c.Mark("next");c.Call("sector","sectorDone");c.Word(0,1);c.Emit(0xba,0x3f,0x60);c.If(8,"return");Store(c,6,222);
   c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0x22,0xb0);Store(c,2,220);
   Load(c,6,222);Pointer(c,10,2304);c.Call("transform","transformDone");c.Emit(0xba,0xca);c.If(9,"invalid");
   Store(c,8,222);Load(c,2,224);c.Emit(0xd2);Store(c,2,224);Load(c,14,222);Load(c,2,220);c.Emit(0x20,0xb2);c.Word(13,context+2304);c.Call("raster","rasterDone");c.Word(13,context);
   if(repairAddress>=0)c.Call("edgeRepair","edgeRepaired");
   c.Jump("next");
   c.Mark("invalid");c.Word(10,2);
   c.Mark("return");Load(c,12,218);Load(c,11,216);c.Emit(0x9b,1);
   if(repairAddress>=0){c.Mark("edgeRepair");c.Word(15,repairAddress);c.Emit(1);}
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Sector,"Polygon draw wrapper exceeds sector offset.");while(c.Bytes.Count<Sector)c.Emit(1);
   c.Mark("sector");c.Emit(AutomapLiveSectorPolygonCode.Build(address+Sector,context,discoveryAddress,visibilityAddress));c.Mark("transform");c.Emit(AutomapLivePolygonTransformCode.Build(address+transform,context));
   c.Mark("raster");c.Emit(repairAddress>=0?AutomapSectorFastPolygonCode.BuildCompactRecorded(address+raster,context+2432,context+2464):AutomapSectorFastPolygonCode.BuildCompact(address+raster,context+2432,context+2464));while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}







