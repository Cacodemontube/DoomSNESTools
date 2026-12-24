using System.Collections.Generic;
namespace DoomSNESed {
 // Bounded physical strip clear: flush old pixels, clear owned bytes, set opaque drawing.
 // Unregistered high-detail dispatcher primitive; framebuffer ownership is caller-supplied.
 public static class RendererFramebufferClearCode {
  // Contiguous caller-owned memory only; Doom framebuffer padding contains engine overlays.
  public static byte[] Build(int pc,int start,int bytes,int nextPC){
   Bin.Require(pc>=0&&start>=0&&(start&1)==0&&bytes>0&&(bytes&1)==0&&bytes<=65534&&start+bytes<=65536&&nextPC>=0&&nextPC<=65535,"Invalid framebuffer clear layout.");
   var b=new List<byte>(new byte[]{0xa1,0,0xa2,0,0x3d,0x4c,0xa0,0,0xf1,(byte)start,(byte)(start>>8),0xfc,(byte)(bytes/2),(byte)(bytes/512),0xfd,0,0});int loop=b.Count;b.AddRange(new byte[]{0x31,0xd1,0x3c,0xd1,0xa0,1,0x3d,0x4e,0xff,(byte)nextPC,(byte)(nextPC>>8),1});Bin.Require(pc+b.Count<=65536,"Framebuffer clear crosses code bank.");b[15]=(byte)(pc+loop);b[16]=(byte)((pc+loop)>>8);return b.ToArray();
  }  public static byte[] BuildStrip(int pc,int nextPC){return BuildStrided(pc,RendererFramebufferLayout.Start,RendererFramebufferLayout.Columns,RendererFramebufferLayout.ColumnBytes,RendererFramebufferLayout.ColumnStride,nextPC);}
  public static byte[] BuildStrided(int pc,int start,int columns,int columnBytes,int stride,int nextPC){
   Bin.Require(pc>=0&&start>=0&&(start&1)==0&&columns>0&&columns<=127&&columnBytes>0&&(columnBytes&1)==0&&columnBytes<=65534&&stride>=columnBytes&&(stride&1)==0&&start+(long)(columns-1)*stride+columnBytes<=65536&&nextPC>=0&&nextPC<=65535,"Invalid strided framebuffer clear layout.");int gap=stride-columnBytes;Bin.Require(gap<=65535,"Framebuffer padding exceeds address range.");
   var b=new List<byte>(new byte[]{0xa1,0,0xa2,0,0x3d,0x4c,0xa0,0,0xf1,(byte)start,(byte)(start>>8),0xf2,(byte)gap,(byte)(gap>>8),0xa3,(byte)columns,0xfd,0,0});int outer=b.Count;b.AddRange(new byte[]{0xfc,(byte)(columnBytes/2),(byte)(columnBytes/512)});int inner=b.Count;b.AddRange(new byte[]{0x31,0xd1,0x3c,0xd1,0xe3,9,0,1,0x21,0x52,0xff,(byte)(pc+outer),(byte)((pc+outer)>>8),1});int done=b.Count;b.AddRange(new byte[]{0xa0,1,0x3d,0x4e,0xff,(byte)nextPC,(byte)(nextPC>>8),1});Bin.Require(pc+b.Count<=65536,"Strided framebuffer clear crosses code bank.");b[17]=(byte)(pc+inner);b[18]=(byte)((pc+inner)>>8);b[inner+6]=(byte)(done-(inner+5)-2);return b.ToArray();
  }
 }
}