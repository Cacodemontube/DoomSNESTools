namespace DoomSNESed {
 // Development primitive for map-data-driven filling; not installed in ROMs.
 // R7/R8 point, ROMB:R14 = signed16 y,dx,x,dy (native BSP plane order).
 // R1:R2 = wrapped signed32 cross product, sign flags retained at return.
 // Differences deliberately wrap to16 bits, matching _RLGetXYArea.
 // R0..R6/R14/cache selectors scratch; RAM, R7..R13 and banks unchanged.
 public static class AutomapNativePlaneCode {
  public const int Size=64,Body=40;
  public static byte[] Build(){var bytes=new System.Collections.Generic.List<byte>{
   0xef,0xde,0x3d,0xef,0xde,0xb8,0x11,0x60,
   0x16,0xef,0xde,0x26,0x3d,0xef,0xde,
   0x21,0x3d,0x9f,0x22,0xb4,
   0xef,0xde,0x3d,0xef,0xde,0xb7,0x60,
   0x16,0xef,0xde,0x26,0x3d,0xef,
   0x3d,0x9f,0x22,0x64,0x21,0x3d,0x60,
   0x9b,1
  };while(bytes.Count<Size)bytes.Add(1);return bytes.ToArray();}
 }
}
