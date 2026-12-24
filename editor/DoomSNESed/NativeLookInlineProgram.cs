using System;
namespace DoomSNESed {
 // The retail graph has enough audited alignment space for the extra horizon
 // instructions. Keep its entry addresses instead of storing four clones.
 public static class NativeLookInlineProgram {
  public const int Marker=0x4b3e,MarkerSize=8;
  static byte[] Extend(byte[] code,int length){Bin.Require(code.Length<=length,"Inline look graph exceeds its audited native span.");var result=new byte[length];Buffer.BlockCopy(code,0,result,0,code.Length);return result;}
  public static byte[] MarkerBytes(int address){return MarkerVersion(address,1);}
  public static byte[] MarkerVersion(int address,int version){Bin.Require(version==1||version==2,"Unsupported inline look version.");Bin.Require(address>=0&&address<=0x200000-48,"Inline look metadata exceeds native ROM.");return new byte[]{0x4c,0x4b,(byte)address,(byte)(address>>8),(byte)(address>>16),0x49,0x31,(byte)version};}
  public static RendererSessionBlock[] OriginalBlocks(){return OriginalVersion(1);}
  public static RendererSessionBlock[] OriginalVersion(int version){Bin.Require(version==1||version==2,"Unsupported inline look version.");var ws=RendererWorkspaceLayout.Retail;var symbols=EngineRamLayout.Retail;return new[]{
   new RendererSessionBlock(0,0xc964,RendererPreWallsCode.Build(0xc964,ws,symbols,0xcb46,0)),
   new RendererSessionBlock(0,0xcb46,Extend(RendererWallPlotsCode.Build(0xcb46,ws,symbols,0xd159,0),version==1?364:363)),
   new RendererSessionBlock(0,0xd159,Extend(RendererObjectTraceCode.Build(0xd159,ws,symbols,0xd393,0),version==1?549:548)),
   new RendererSessionBlock(0,0xe324,Extend(NativeLookLowFloorCode.Build(0xe324),167))};}
  public static RendererSessionBlock[] Build(int horizonWord=0x1fa,int metadata=-1,int? fixedOffset=null){return BuildVersion(horizonWord,metadata,fixedOffset,1);}
  public static RendererSessionBlock[] BuildVersion(int horizonWord,int metadata,int? fixedOffset,int version){Bin.Require(version==1||version==2,"Unsupported inline look version.");
   Bin.Require(horizonWord>=EngineRamLayout.Retail.Bytes&&horizonWord<=510&&(horizonWord&1)==0&&horizonWord!=0x1fc,"Inline look horizon overlaps live renderer state.");if(fixedOffset.HasValue)NativeLookProjectionCode.Validate(fixedOffset.Value);var ws=RendererWorkspaceLayout.Retail;var symbols=EngineRamLayout.Retail;
   byte[] pre=RendererPreWallsCode.Build(0xc964,ws,symbols,0xcb46,0,true,fixedOffset??0);if(!fixedOffset.HasValue)pre=NativeLookProjectionCode.Dynamic(pre,0xc964,horizonWord,0x5a,0x88);Bin.Require(pre.Length<=Marker-RendererPreWallsCode.RetailHook,"Inline prewalls enter their ownership marker.");pre=Extend(pre,482);if(metadata>=0)Buffer.BlockCopy(MarkerVersion(metadata,version),0,pre,Marker-RendererPreWallsCode.RetailHook,MarkerSize);
   byte[] wall=RendererWallPlotsCode.Build(0xcb46,ws,symbols,0xd159,0,fixedOffset??0);if(!fixedOffset.HasValue)wall=NativeLookProjectionCode.Dynamic(wall,0xcb46,horizonWord,0xab);if(version==2)wall=NativeLookProjectionCode.TrimSkippedByte(wall,0xcb46,26);wall=Extend(wall,version==1?364:363);
   byte[] objects=RendererObjectTraceCode.Build(0xd159,ws,symbols,0xd393,0,fixedOffset??0);if(!fixedOffset.HasValue)objects=NativeLookProjectionCode.Dynamic(objects,0xd159,horizonWord,0x35);if(version==2)objects=NativeLookProjectionCode.TrimSkippedByte(objects,0xd159,24);objects=Extend(objects,version==1?549:548);
   return new[]{new RendererSessionBlock(0,0xc964,pre),new RendererSessionBlock(0,0xcb46,wall),new RendererSessionBlock(0,0xd159,objects),new RendererSessionBlock(0,0xe324,NativeLookLowFloorCode.Build(0xe324,horizonWord))};
  }
  public static int SelectVersion(byte[] rom){try{VerifyVersion(rom,1);return 1;}catch(System.IO.InvalidDataException){VerifyVersion(rom,2);return 2;}}
  public static void VerifyRetail(byte[] rom){VerifyVersion(rom,1);}
  public static void VerifyVersion(byte[] rom,int version){rom=PwadViewPasses.Normalize(rom);Bin.Require(!RomLayout.SourceBuilt(rom),"Inline look needs the supported retail renderer.");foreach(var b in OriginalVersion(version))Bin.Require(Bin.Matches(rom,b.PC-0x8000,PwadProjection.Inline(rom,b)),"Inline look native code/alignment space differs from the supported layout.");}
 }
}
