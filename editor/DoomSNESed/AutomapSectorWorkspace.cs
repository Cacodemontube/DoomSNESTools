namespace DoomSNESed {
 // Candidate transient workspace, only after the current strip's world floor
 // and object draw passes have finished. Never use during tracing/drawing.
 // Retail floor tracing resets its list and initializes records before reuse.
 // Game dispatch/next-strip lifetime tests are still required before install.
 public static class AutomapSectorWorkspace {
  public const int Floors=0x9de2,FloorRecord=86,FloorCapacity=40;
  public const int Context=Floors,Scratch=Floors+16,Vertices=Floors+48,Spans=Floors+176,Size=752;
  public const int IndexedScratch=Floors+32,IndexedVertices=Floors+64,IndexedSpans=Floors+192,Cache=Floors+768,CacheSize=2048,IndexedSize=2816;
  public static void ValidateLayout(byte[] bytes){
   Bin.Require(Size<=FloorRecord*FloorCapacity&&IndexedSize<=FloorRecord*FloorCapacity&&Cache+CacheSize==Floors+IndexedSize&&
    Bin.Matches(bytes,0x4e1c,new byte[]{0xf0,0xe2,0x9d,0x3e,0xa0,0x78,0x60,0x3e,0xa0,0x77})&&
    Bin.Matches(bytes,0x4f86,new byte[]{0xf8,0x8c,0x9d,0xfe,0x50,0x9d,0x3d,0xaa,0x82})&&
    Bin.Matches(bytes,0x5081,new byte[]{0xfb,0x8c,0x9d,0x3d,0xac,0x78}),
    "Unmapped native floor workspace layout or reset paths.");
  }
 }
}
