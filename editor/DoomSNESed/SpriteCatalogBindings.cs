using System;using System.Linq;
namespace DoomSNESed {
 // Exact guards for the source-backed producer and image-strip graph. This
 // does not install a catalog or make an unowned ROM allocation persistent.
 public static class SpriteCatalogBindings {
  static readonly byte[] ProducerLookup={0x11,0x50,0xa0,0x5a,0x3f,0xdf,0xf0,0,0x80,0x1e,0x51,0xf1,0xd0,0x81,0xef,0xde,0x3d,0xef,0x1e,0x51};
  internal static byte[] NativeLookup {get{return (byte[])ProducerLookup.Clone();}}
  public static byte[] Producer(byte[] graph,SpriteCatalogDirectory directory){
   Bin.Require(graph!=null&&directory!=null,"Missing sprite producer/directory.");
   var matches=Enumerable.Range(0,Math.Max(0,graph.Length-ProducerLookup.Length+1)).Where(p=>Bin.Matches(graph,p,ProducerLookup)).ToArray();
   Bin.Require(matches.Length==1,"Sprite producer lookup is missing or ambiguous.");
   var result=(byte[])graph.Clone();int offset=matches[0];result[offset+3]=directory.Bank;Bin.W16(result,offset+7,directory.Address);Bin.W16(result,offset+12,directory.DataAddress);return result;
  }
  public static byte[] Images(byte[] graph,SpriteCatalogDirectory directory){
   int offset=RendererObjectImagesCode.Entry+3;
   Bin.Require(graph!=null&&directory!=null&&graph.Length==RendererObjectImagesCode.Size&&Bin.Matches(graph,offset,new byte[]{0xa0,0x5a,0x3f,0xdf}),"Sprite image graph bank differs from the native format.");
   var result=(byte[])graph.Clone();result[offset+1]=directory.Bank;return result;
  }
 }
}
