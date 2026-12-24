using System.Collections.Generic;
namespace DoomSNESed {
 // Explicit source module-alignment tails, never a scan for arbitrary zero bytes.
 // Valid only for the exact neighboring retail renderer templates below.
 public static class RendererPaddingReservation {
  public static Section[] Read(byte[] rom){
   rom=SpriteCatalogHooks.NormalizeRendererConsumers(rom);
   rom=ActorObjectTables.NormalizeRendererConsumers(rom);
   bool compact=SuperFxCompactRevision.Find(rom);rom=SuperFxCompactRevision.Normalize(rom);
   rom=SuperFxRevisionAllocation.NormalizeCaller(rom);
   RendererBspCode.VerifyRetail(rom);RendererVertexInitCode.VerifyRetail(rom);RendererSegmentRotationCode.VerifyRetail(rom);RendererSegmentProjectionCode.VerifyRetail(rom);RendererVisibleSegmentsCode.VerifyRetail(rom);RendererSegmentDepthCode.VerifyRetail(rom);RendererSegmentHeightsCode.VerifyRetail(rom);RendererSegmentMaterialsCode.VerifyRetail(rom);RendererSegmentTexturePositionsCode.VerifyRetail(rom);RendererObjectProducerCode.VerifyRetail(rom);RendererSegmentClipCode.VerifyRetail(rom);RendererWallDistancesCode.VerifyRetail(rom);RendererPreWallsCode.VerifyRetail(rom);RendererWallPlotsCode.VerifyRetail(rom);RendererWallColoursCode.VerifyRetail(rom);RendererWallTexturesCode.VerifyRetail(rom);RendererTraceFloorsCode.VerifyRetail(rom);RendererFloorPlotsCode.VerifyRetail(rom);RendererFloorColoursCode.VerifyRetail(rom);RendererObjectTraceCode.VerifyRetail(rom);RendererObjectColoursCode.VerifyRetail(rom);RendererObjectImagesCode.VerifyRetail(rom);RendererPhaseBridgeCode.VerifyRetail(rom);
   int[,] bounds={{0x3c28,10},{0x3c4e,6},{0x3d8f,2},{0x3fa4,25},{0x41c6,14},{0x42fe,13},{0x43e5,13},{0x448d,13},{0x45ea,18},{0x4845,9},{0x48aa,11},{0x4957,13},{0x5505,10},{0x4cb1,21},{0x4d5a,7},{0x4e06,22},{0x4f69,14},{0x5075,12},{0x537d,14}};bool guards=PwadVisibility.Installed(rom);var result=new List<Section>();for(int i=0;i<bounds.GetLength(0);i++){int at=bounds[i,0],size=bounds[i,1];if(guards&&PwadVisibility.Uses(at)||at==PwadStripGuard.Tail&&PwadStripGuard.Installed(rom))continue;Bin.Require(Bin.Matches(rom,at,new byte[size]),"Renderer alignment padding is already occupied at "+at.ToString("x"));if(!compact||at!=SuperFxCompactRevision.Address)result.Add(new Section{Start=at,Size=size});}return result.ToArray();
  }
 }
}
