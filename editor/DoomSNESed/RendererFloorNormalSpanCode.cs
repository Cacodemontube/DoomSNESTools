using System.Collections.Generic;
namespace DoomSNESed {
 // Normal (non-sky) native six-byte floor span -> one-pixel dithered output.
 // R11 points to span, ROMBR to colour maps. Zero count returns without advancing.
 // Sky dispatch, strip setup and framebuffer mode belong to the full drawer.
 public static class RendererFloorNormalSpanCode {
  public static byte[] Build(int pc,int continuation){
   Bin.Require(pc>=0&&continuation>=0&&continuation<=65535,"Invalid floor span placement.");var b=new List<byte>();
   b.AddRange(new byte[]{0x4b,0x1c,0x9e,0x09,0,0xc0,0x19,0x4d,0xdb,0xdb,0x4b,0x12,0xc0,0x9e,0x21,0xb0,0xdb,0xdb,0x4b,0xdb,0xdb,0x3d,0x40,0x1e,0x59,0x14,0xef,0xf0,0,1,0x2e,0x50,0xb2,0x3d,0xc1,0x03});
   int evenBranch=b.Count;b.AddRange(new byte[]{0x0c,0,1,0x20,0xb4,0x14,0xef});int kernelBranch=b.Count;b.AddRange(new byte[]{5,0,1});int even=b.Count;b.AddRange(new byte[]{0x10,0xef});int kernel=b.Count;b.AddRange(RendererFloorPixelCode.Build(pc+kernel,continuation));int end=b.Count;b.AddRange(new byte[]{0xff,(byte)continuation,(byte)(continuation>>8),1});
   Bin.Require(pc+b.Count<=65536&&end-5<=127,"Floor span graph exceeds bounded placement.");b[4]=(byte)(end-5);b[evenBranch+1]=(byte)(even-evenBranch-2);b[kernelBranch+1]=(byte)(kernel-kernelBranch-2);return b.ToArray();
  }
 }
}
