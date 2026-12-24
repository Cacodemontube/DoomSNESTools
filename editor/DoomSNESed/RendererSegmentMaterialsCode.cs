using System;
namespace DoomSNESed {
 // rlvsegs3.a: face texture selection, alternate translation and dimensions.
 // Prototype only; the high short-page map requires a widened bank address.
 public static class RendererSegmentMaterialsCode {
  public const int RetailHook=0x43f2,RetailPC=0xc3f2,Entry=8;
  static readonly byte[] native=Convert.FromBase64String("8KLEqAA9mAH6RnE9rWstPlSjAKRboH4XPUC3P98Cpj66Gla6bQnZSiywCvW6PlQYQLwDDBLYKB6gKhla8gBAInz7EsT/YMQDDBDYKB6gKhla8gAgInyT/2DEvD50CcHYKB6gLhla8gBAInz7EsTwABB8CQfv8TZMUT1AtD/fHlOhfu/ePe8eUb456env3iKyCQIB0D3vtz/fmzk=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment material continuation.");int bankAddress=symbols.Address("EMBSP")+2,bank=0x4407-RetailHook,delta=bankAddress>127?1:0;Bin.Require(pc>=0&&pc+native.Length+delta<=65536,"Segment material graph crosses code bank.");
   var b=new byte[native.Length+delta];Buffer.BlockCopy(native,0,b,0,bank);b[bank]=(byte)(delta==0?0xa0:0xf0);if(delta==0)b[bank+1]=(byte)bankAddress;else Bin.W16(b,bank+1,bankAddress);Buffer.BlockCopy(native,bank+2,b,bank+2+delta,native.Length-bank-2);Func<int,int> moved=old=>old+(old>=bank+2?delta:0);
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op),at=moved(p);Bin.Require(p+n<=native.Length,"Partial segment material instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Segment material branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Segment material branch exceeds range.");b[at+1]=(byte)d;}else if(op==0xfb||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown segment material code reference.");Bin.W16(b,at+1,pc+moved(target));}p+=n;}
   symbols.RemapWordInstruction(b,0x43fd-RetailHook,EngineRamLayout.Retail,false,13,"VSegListEnd");Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xc4a2,0)),"Unmapped segment material graph.");}
 }
}