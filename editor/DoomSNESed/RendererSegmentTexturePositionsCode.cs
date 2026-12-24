using System;
namespace DoomSNESed {
 // rlvsegs4.a: world vertex angles, perpendicular distance and texture offset.
 // Unregistered renderer prototype; no export profile or RAM ownership claim.
 public static class RendererSegmentTexturePositionsCode {
  public const int RetailHook=0x449a,RetailPC=0xc49a,Entry=8,Size=336;
  static readonly byte[] native=Convert.FromBase64String("8ATGqAA9mAH6RnE9rGssPlSgSj/fAqE+KlG6bAniStAK9yqgMFpAGEDQ0BdAk/9dxSmwCgMBT9DxAEA/YbESBwYD9ACAtGA/YgcFJwGxYCgWAwMDAwMDEVDw0f4eUSZWCgQBJk/W7949758dVqAyWkARQNDQQLEYaBdnlP9dxQGrNCtaO9vbuWDxAEBhAwMDAwMDFFDw0eYeVPHR5C0W794977EeVJ8RBLE7797b2z3vn/+wxDsouAoF8ADAmwEAQJsBIrcJ7wEKAyJP0iO4CXUBCgWzE0/Ts2IIByXwACAFTQEHCGUiECMSIBPVoDQ/37JS8QCAHlHg4Bbv3sAmPe8IB7M9nyQFCRBTPZ8kwJ5NVAMDAwMRP3GgSj/f8NHuHlHv3uU9CAfvT9DxAEBRJ7cLCCi4ChcBT5vQuAsDAU/Q8QCAm1EntwoEYPAAgJsB");
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+Size<=65536&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment texture position layout.");
   Bin.Require(native.Length==Size,"Invalid segment texture position template.");var b=(byte[])native.Clone();
   symbols.RemapWordInstruction(b,0x44a5-RetailHook,EngineRamLayout.Retail,false,12,"VSegListEnd");
   foreach(int address in new[]{0x44c8,0x4516,0x454c}){
    int offset=address-RetailHook;Bin.Require(b[offset]==0xff,"Unmapped segment texture position jump.");int target=Bin.U16(b,offset+1)-RetailPC;
    Bin.Require(target>=Entry&&target<Size,"Segment texture position jump escapes graph.");Bin.W16(b,offset+1,pc+target);
   }
   Bin.Require(Bin.Matches(b,0,new byte[]{0xf0,4,0xc6,0xa8,0,0x3d,0x98,1}),"Unmapped segment texture position continuation.");Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xc604,0)),"Unmapped segment texture position graph.");}
 }
}