using System;
namespace DoomSNESed {
 // rldrawo.a compressed sprite group decoder, single physical X per plot.
 // R11=backward group end, R4=palette ROM bank. Caller configures transparency.
 // Unregistered renderer primitive; object projection/group generation separate.
 public static class RendererObjectColumnsCode {
  public const int RetailHook=0x63f1,RetailPC=0xe3f1;
  static readonly byte[] native=Convert.FromBase64String("/TzkBQkBPaAJqAA9mAEC6+tLILAXCe/AnhZN0Cs+ZOvrSxzAGAnonihN6+tLP98gGsAVTevrHkvr60sRniFREsDr6z1LI7AJL+/engkH4wj57wUlnu/elQsRIwk/YAsE0wXn7yMJEE8FQNNQCwXT3gXY7yMITk/vngkltD/fLhkeVdm6P9/fTOwJEUzh4ShWtz9QCfLiKR4gBbMT/xHk697v3hOVCxwjCfLsCe8oVrc/UAn24iNg4wrw0wm7794jT53TT9MuGbQ/3+8eVdm6P9/fTOwJxkzh4ShWtz9QCfLiI2DjCuzTKR4Jje/eI0+d0w==");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int doneBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+native.Length<=65536&&doneBank>=0&&doneBank<=127,"Invalid object column graph layout.");var b=(byte[])native.Clone();
   int x=0x642e-RetailHook;Bin.Require(Bin.Matches(b,x,new byte[]{0x21,0x51}),"Unmapped sprite X duplication.");b[x]=1;b[x+1]=1;
   foreach(int raw in new[]{0x6478,0x64c3}){int p=raw-RetailHook;Bin.Require(Bin.Matches(b,p,new byte[]{0x4c,0xec,0x09,b[p+3],0x4c,0xe1,0xe1}),"Unmapped object pixel-pair loop.");b[p+4]=1;b[p+6]=1;}
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial object column instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Object column branch escapes graph.");}else if(op==0xfd||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown object column jump.");Bin.W16(b,p+1,pc+target);}p+=n;}
   symbols.RemapWordInstruction(b,6,EngineRamLayout.Retail,false,0,"RLNextCode");Bin.Require(Bin.Matches(b,9,new byte[]{0xa8,0,0x3d,0x98,1}),"Unmapped object draw task bank.");b[10]=(byte)doneBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native),"Unmapped native object column decoder.");}
 }
}
