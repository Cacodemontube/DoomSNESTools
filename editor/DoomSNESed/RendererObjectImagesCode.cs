using System;
namespace DoomSNESed {
 // rltraceo3.a image strip selection. Leading byte is the source's shared
 // delay-slot boundary (_TRO3S9000-1); entry is +24. Unregistered profile.
 public static class RendererObjectImagesCode {
  public const int RetailHook=0x5460,Entry=24,Size=145;
  static readonly byte[] native=Convert.FromBase64String("ufAczqgAPZgBAAAAAAAAAAAAAAAAAAAA+9gAoFo/3wLb20srsAnZoRhRGkDg4BlAuT9qCesBPmRAFT5SGEv2AEC4n1hQGMCeTRcDuz5aHUCgFVsTPUA9oAVQLWC5agnA2dk9SVAWbbefBLgRPZ9U4wsD07NgP4O1HlDZ2bkRPlLv3j052e/ePTkpPlXvPQXMMQ==");
  public static byte[] Build(int pc,EngineRamLayout symbols,bool high,int nextPC,int nextBank){
   Bin.Require(pc>=0&&pc+native.Length<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid object image graph layout.");Bin.Require(native.Length==Size&&Bin.Matches(native,Size-3,new byte[]{5,0xcc,0x31}),"Missing object image branch delay slot.");var b=(byte[])native.Clone();Bin.Require(Bin.Matches(b,Entry,new byte[]{0xfb,0xd8,0,0xa0,0x5a,0x3f,0xdf}),"Unmapped image list initializer.");Bin.W16(b,Entry+1,symbols.Address("VObjListStart")-2);
   int origin=0x54b6-RetailHook;Bin.Require(Bin.Matches(b,origin,EngineRamLayout.Retail.WordInstruction(false,0,"RLMinPixX")),"Unmapped image strip origin.");Buffer.BlockCopy(symbols.WordInstruction(false,0,high?"RLMinPixX2":"RLMinPixX"),0,b,origin,3);
   Bin.Require(b[0x54b9-RetailHook]==0x50&&b[0x54c4-RetailHook]==0x50,"Unmapped image pixel doubling.");if(high){b[0x54b9-RetailHook]=1;b[0x54c4-RetailHook]=1;}
   Bin.Require(Bin.Matches(b,1,new byte[]{0xf0,0x1c,0xce,0xa8,0,0x3d,0x98,1}),"Unmapped image task continuation.");Bin.W16(b,2,nextPC);b[5]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(PwadViewSafety.Matches(rom,RetailHook,native)&&PwadViewSafety.Matches(rom,RetailHook,Build(0xd460,EngineRamLayout.Retail,false,0xce1c,0)),"Unmapped object image graph.");}
 }
}
