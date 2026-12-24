using System;
namespace DoomSNESed {
 // rltracew.a: allocate clip-zone columns and resolve inverse-distance steps.
 // Uses native end-of-bank backward allocation; global ownership not enabled.
 public static class RendererWallDistancesCode {
  public const int RetailHook=0x48b5,RetailPC=0xc8b5,Entry=15,Size=162;
  static readonly byte[] native=Convert.FromBase64String("AT6jhj6tbPBkyagAPZgBowD0Q3E9pWvVrQACoT4kUbRlCd09RBaVC/UkPlu2P4ojYLM0IxIkPlwZRNTUGkQkPmgXRNTUGESgND/fuJ5NtxHAwVAbUPE0ybhYUMAJCQEDKwkDlwX54bsDP3H8AIAeXO/ePe8hHwEDAwMDAwMDAz9tBwPSIB3SMiI+WCdZKD1a5gi5uDTk5KARtzQkYP/RyKE+");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(pc>=0&&pc+Size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid wall distance graph layout.");Bin.Require(native.Length==Size,"Invalid wall distance template.");var b=(byte[])native.Clone();
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial wall distance instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Wall distance branch escapes graph.");}else if(op==0xf1||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown wall distance code reference.");Bin.W16(b,p+1,pc+target);}p+=n;}
   symbols.RemapWordInstruction(b,1,EngineRamLayout.Retail,true,3,"TRClipZonePtr0");symbols.RemapWordInstruction(b,4,EngineRamLayout.Retail,true,13,"VSegMaxY");symbols.RemapWordInstruction(b,0x48c9-RetailHook,EngineRamLayout.Retail,false,5,"VSegListEnd");
   Bin.Require(Bin.Matches(b,7,new byte[]{0xf0,0x64,0xc9,0xa8,0,0x3d,0x98,1}),"Unmapped wall distance continuation.");Bin.W16(b,8,nextPC);b[11]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xc964,0)),"Unmapped wall distance graph.");}
 }
}
