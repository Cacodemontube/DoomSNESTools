using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class IntermissionResults {
  public const string Key="screens.intermission.showResults";
  public const int Hook=0x1f5952,Size=32,Kind=29;
  public static readonly byte[] Native={0xad,0x16,0x42};
  public static byte[] Bridge(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Intermission helper exceeds CPU bank5F.");return new byte[]{0x4c,(byte)p,(byte)(p>>8)};}
  public static byte[] Build(bool results,bool location){
   var b=Enumerable.Repeat((byte)0xea,Size).ToArray();byte[] code=results?new byte[]{0xad,0x16,0x42,0x4c,0x55,0x59}:location?new byte[]{0x22,0x9b,0xff,0x52,0xc2,0x30,0x4c,0xc4,0x5a}:new byte[]{0xc2,0x30,0x4c,0x8f,0x5a};Buffer.BlockCopy(code,0,b,0,code.Length);
   Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("DSTSCR01"),0,b,16,8);b[24]=(byte)(results?1:0);b[25]=(byte)(location?1:0);return b;
  }
  public static bool ReadPayload(byte[] b,int p){Bridge(p);Bin.Require(b[p+24]<=1&&b[p+25]<=1&&Bin.Matches(b,p,Build(b[p+24]!=0,b[p+25]!=0)),"Unsupported intermission results helper.");return b[p+24]!=0;}
  public static bool Get(EngineSettings s,byte[] b){
   IntermissionBehavior.Read(b);bool original=true;
   if(!Bin.Matches(b,Hook,Native)){Bin.Require(b[Hook]==0x4c,"Unsupported intermission results entry.");int p=0x1f0000+Bin.U16(b,Hook+1);Bin.Require(p>=0x1f0010&&p+Size<=b.Length&&Bin.Matches(b,p-16,System.Text.Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(b,p-8)==Kind&&Bin.U16(b,p-6)==Size&&Bin.U16(b,p-4)==31&&Bin.U16(b,p-2)==1,"Unrecognized intermission results ownership.");original=ReadPayload(b,p);}
   int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value!=0:original;
  }
  public static void Set(EngineSettings s,byte[] b,bool show){bool baseline=Get(new EngineSettings(),b);if(s.Values==null)s.Values=new Dictionary<string,int>();if(show==baseline)s.Values.Remove(Key);else s.Values[Key]=show?1:0;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var s=rom.Project.Engine;bool requested=s.Values.ContainsKey(Key),locationChanged=s.Values.ContainsKey(IntermissionBehavior.Key);bool installed=!Bin.Matches(rom.Bytes,Hook,Native);
   if(!requested&&!(installed&&locationChanged))return;bool results=Get(s,rom.Bytes);int value;if(s.Values.TryGetValue(Key,out value))Bin.Require(value==0||value==1,"Invalid intermission results setting.");
   Bin.Require(Bin.Matches(rom.Bytes,Hook+3,new byte[]{0x48,0xad,0x14,0x42})&&Bin.Matches(rom.Bytes,0x1f5a0e,new byte[]{0x22,0x9b,0xff,0x52,0xc2,0x10}),"Unsupported intermission result/display context.");
   EngineStorage.Allocate(rom,target,free,Build(results,IntermissionBehavior.Get(s,rom.Bytes)),Kind,31,Hook+1);
  }
 }
}
