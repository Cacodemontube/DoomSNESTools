using System;
namespace DoomSNESed {
 // DoomFX rldrawf.a: preserve native two-pixel floor/sky spans. The only
 // addition changes the panorama sample row, never output coordinates.
 public static class NativeLookLowFloorCode {
  public const int Hook=0x6324,NativePC=0xe324,NativeSize=158,Insert=0x6f;
  static readonly byte[] Native=Convert.FromBase64String("PqIJqFy4P989q4IC/VfjBSlLPaAJqAA9mAFL29s9QB5ZFO/wAAEuULI9wQMMBBAkEBTvTky0TjxMSxyeCdTAGU3b20sSwJ4RUNspuQjM29vb/a/jPaU9oAE/3z2gFE/QUFDAPaQFJFRUUZ4DTQNirn8uUPOAAPT/v7UDA6AAlwMkUPUAgCVQvnQexd++U3QexUw8TLg/3/1X4/9e40s=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,int horizonWord=-1){
   Bin.Require(horizonWord==-1||horizonWord>=0&&horizonWord<=510&&(horizonWord&1)==0,"Invalid native low-detail sky horizon word.");int extra=horizonWord<0?0:9;Bin.Require(pc>=0&&pc<=65536-NativeSize-extra&&Native.Length==NativeSize&&Bin.Matches(Native,Insert,new byte[]{0xae,0x7f,0x2e,0x50}),"Invalid native low-detail floor layout.");
   var code=new byte[NativeSize+extra];Buffer.BlockCopy(Native,0,code,0,Insert);if(extra!=0){byte[] look={0x3d,0xa3,(byte)(horizonWord/2),0xa4,NativeLookProjectionCode.NativeHorizon,0x23,0x64,0x20,0x53};Buffer.BlockCopy(look,0,code,Insert,extra);}Buffer.BlockCopy(Native,Insert,code,Insert+extra,NativeSize-Insert);
   Func<int,int> moved=old=>old+(old>=Insert?extra:0);
   for(int p=0;p<Native.Length;){int op=Native[p],size=Length(op),at=moved(p);Bin.Require(p+size<=Native.Length,"Partial native low-detail floor instruction.");
    if(op>=5&&op<=15){int target=p+2+(sbyte)Native[p+1];Bin.Require(target>=0&&target<NativeSize,"Native low-detail floor branch leaves its graph.");int delta=moved(target)-at-2;Bin.Require(delta>=-128&&delta<=127,"Native low-detail floor branch exceeds range.");code[at+1]=(byte)delta;}
    else if(op==0xfd||op==0xff){int target=Bin.U16(Native,p+1)-NativePC;Bin.Require(target>=0&&target<NativeSize,"Unknown native low-detail floor code reference.");Bin.W16(code,at+1,pc+moved(target));}p+=size;
   }
   return code;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,Hook,Build(NativePC)),"Native low-detail floor/sky drawer differs from the supported layout.");}
  public static byte[] Bridge(int payload){Bin.Require(payload>=0&&payload<=0x200000-(NativeSize+9)&&(payload&65535)<=65536-(NativeSize+9),"Native low-detail floor helper crosses its bank.");return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xa8,(byte)(0x40+(payload>>16)),0x3d,0x98,1};}
 }
}
