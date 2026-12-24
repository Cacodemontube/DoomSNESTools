using System;
namespace DoomSNESed {
 // Complete mixed six-byte draw stream: normal spans use3D texture projection;
 // sky spans retain source panorama sampling. Caller supplies R11=first record,
 // native bitmap setup and colour ROMBR. No trace/visibility generation changes.
 public static class NativeFloorMixedStreamCode {
  public const int DispatchSize=512,Normal=DispatchSize,Size=Normal+NativeFloorSpanEntryCode.Size;
  public static byte[] Build(int address,int arguments,int scale,EngineRamLayout symbols,int textures,int slopes,int colourBank,int continuationPC,int continuationBank,int horizonWord=-1){
   Bin.Require(address>=0x1e0000&&address+Size<=0x1f0000,"Mixed floor stream exceeds native GSU bank5e.");
   int pc=address&65535;var c=new AutomapSectorPolygonCode.Code(pc);c.Mark("loop");c.Emit(0x4b,0x1c,0x9e);c.If(9,"end");c.Emit(0x20,0xc0);c.If(9,"sky");c.Jump("normal");
   c.Mark("sky");c.Emit(RendererFloorSkySpanCode.Build(pc+c.Bytes.Count,symbols,colourBank,pc,horizonWord,scale));
   c.Mark("end");c.Word(0,continuationPC);c.Word(9,continuationBank);c.Emit(0x3d,0x99,1);
   Bin.Require(c.Bytes.Count<=DispatchSize,"Mixed floor dispatch exceeds its fixed layout.");while(c.Bytes.Count<Normal)c.Emit(1);c.Mark("normal");c.Emit(NativeFloorSpanEntryCode.Build(address+Normal,arguments,scale,symbols,textures,slopes,colourBank,pc,0x5e));c.Finish();return c.Bytes.ToArray();
  }
 }
}
