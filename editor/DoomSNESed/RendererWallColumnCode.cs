using System;
namespace DoomSNESed {
 // Native compressed wall linked-plot reader with single-column output.
 // R11 points to a native head word, R1=physical X, R4=colour-map ROM bank.
 // Entry offset skips decoder code, entering the normal next-plot path.
 public static class RendererWallColumnCode {
  public const int RetailHook=0x6190,RetailPC=0xe190,Entry=0x81;
  static readonly byte[] native=Convert.FromBase64String("75ULEt4uUC1g7Qr03QkQLU/dLgURbd4tUO0K5N0IMwHv3h2VCy4uGbQ/3+8eVbo/399MTOHsCUnhKFa3P1AJ8uIeWS1g7Qre3QnULU/dLgWvbe4uGbQ/3+8eVdm6P9/fKR5MTOHsCRnhKFa3P1AJ8uItUAvtAQmo7/+S4ZX/cOEBSyuwCfdL29scnsAVTUsXwJ4WTdvbS9vbEp7AP98gGh5L29tLGJ4oTSs+VB3ACAX/seHv/5Hh7w==");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,int continuation){
   Bin.Require(pc>=0&&pc+native.Length<=65536&&continuation>=0&&continuation<=65535,"Invalid wall column code placement.");var b=(byte[])native.Clone();
   foreach(int raw in new[]{0x61c2,0x61f2}){int p=raw-RetailHook;Bin.Require(Bin.Matches(b,p,new byte[]{0x4c,0x4c,0xe1,0xec,0x09,b[p+5],0xe1}),"Unmapped wall pixel-pair loop.");b[p+1]=1;b[p+6]=1;}
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial wall column instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Wall column branch leaves graph.");}else if(op==0xff){int target=Bin.U16(native,p+1);if(target==0xe170)Bin.W16(b,p+1,continuation);else{target-=RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown wall column jump.");Bin.W16(b,p+1,pc+target);}}p+=n;}return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native),"Unmapped wall column decoder.");}
 }
}
