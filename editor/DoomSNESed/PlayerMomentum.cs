using System;using System.Linq;
namespace DoomSNESed {
 public static class PlayerMomentum {
  public const string RetentionKey="player.movement.retention",ThresholdKey="player.movement.stopThreshold",SnapKey="player.movement.snapStop";
  public const int Start=0x415,Retention=0x416,Snap=0x42e;
  static readonly byte[] Template={0xf6,0,0x60,0x11,0x42,0xd2,0xd2,0x42,0x9f,4,0x90,0xb1,0x9f,4,0xe2,0xe2,0x32,0x42,0xd2,0xc0,0x95,0xa1,3,0x3f,0x61,6,0x1a,0xd2,0xa1,0xfe,0x61,7,0x14,1,0x42,0xc0,0x95,0xa1,3,0x3f,0x61,6,9,0xa1,0xfe,0x61,7,5,0x60,0x90,0xe2,0xe2,0x32};
  public static bool Resolve(string key){return key==RetentionKey||key==ThresholdKey||key==SnapKey;}
  public static void Verify(byte[] bytes){Bin.Require(!RomLayout.SourceBuilt(bytes),"Player friction mapping for relocated engines is not verified.");bool helper=HasHelper(bytes);int[] fields={1,2,22,25,29,38,44};for(int i=0;i<Template.Length;i++)if((!helper||i<3||i>=17)&&!fields.Contains(i))Bin.Require(bytes[Start+i]==Template[i],"Unsupported native player friction/stop code.");int threshold=bytes[0x42b]-1;Bin.Require(Bin.U16(bytes,Retention)<=32767&&threshold>=0&&threshold<=126&&bytes[0x43b]==threshold+1&&bytes[0x432]==((-threshold)&255)&&bytes[0x441]==((-threshold)&255)&&(bytes[Snap]==6||bytes[Snap]==5),"Inconsistent native momentum parameters.");}
  static bool HasHelper(byte[] bytes){if(bytes[PlayerCoastingCode.Hook]==0x11)return false;if(PlayerSurfaceFrictionAllocation.Find(bytes)!=null)return true;Bin.Require(PlayerCoasting.Blob(bytes)!=null,"Unsupported native coasting bridge.");return true;}
  public static int Get(EngineSettings s,byte[] bytes,string key){Verify(bytes);Bin.Require(Resolve(key),"Unknown momentum parameter.");int value;return s.Values!=null&&s.Values.TryGetValue(key,out value)?value:key==RetentionKey?PlayerCoasting.Original(bytes)[0]:key==ThresholdKey?bytes[0x42b]-1:bytes[Snap]==6?1:0;}
  static void Validate(string key,int value){Bin.Require(Resolve(key)&&value>=0&&value<=(key==RetentionKey?32767:key==ThresholdKey?126:1),"Invalid momentum/stop parameter.");}
  public static void Set(EngineSettings s,byte[] bytes,string key,int value){Validate(key,value);int baseline=Get(new EngineSettings(),bytes,key);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==baseline)s.Values.Remove(key);else s.Values[key]=value;}
  public static void Apply(Rom rom,byte[] target){if(!rom.Project.Engine.Values.Keys.Any(Resolve))return;Verify(rom.Bytes);Action<int,int> write=(p,value)=>{if(target[p]!=value)rom.Budget.EnginePatched++;target[p]=(byte)value;};foreach(var item in rom.Project.Engine.Values.Where(v=>Resolve(v.Key))){Validate(item.Key,item.Value);if(item.Key==RetentionKey){write(Retention,item.Value&255);write(Retention+1,item.Value>>8);}else if(item.Key==SnapKey)write(Snap,item.Value==1?6:5);else{foreach(int p in new[]{0x42b,0x43b})write(p,item.Value+1);foreach(int p in new[]{0x432,0x441})write(p,(-item.Value)&255);}}}
 }
}
