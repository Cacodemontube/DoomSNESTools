using System;using System.Linq;
namespace DoomSNESed {
 public static class PlayerAirControl {
  public const string Key="player.movement.airControl";public const int Branch=0x1ba;
  static readonly byte[] Native={0xa0,0x22,0x3d,0xa2,0xc6,0x52,0x11,0x40,0xa0,0x0e,0x52,0x40,0x21,0x60,0x06,0x05,0x01,0xff,0x96,0x82,0x01};
  public static bool Read(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Air-control mapping for relocated engines is not verified.");for(int i=0;i<Native.Length;i++)Bin.Require(i==14?(b[0x1ac+i]==6||b[0x1ac+i]==5):b[0x1ac+i]==Native[i],"Unsupported native player falling check.");return b[Branch]==5;}
  public static bool Get(EngineSettings s,byte[] b){bool original=Read(b);int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value!=0:original;}
  public static void Set(EngineSettings s,byte[] b,bool value){bool original=Read(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Key);else s.Values[Key]=value?1:0;}
  public static void Apply(Rom rom,byte[] target){int value;if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;Read(rom.Bytes);Bin.Require(value==0||value==1,"Invalid air-control setting.");byte code=(byte)(value==1?5:6);if(target[Branch]!=code)rom.Budget.EnginePatched++;target[Branch]=code;}
 }
}
