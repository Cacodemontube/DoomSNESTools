using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class AutomapEnemies {
  public const string ColorKey="automap.enemyColor",EnabledKey="automap.showEnemies";
  public static bool Resolve(string key){return key==ColorKey||key==EnabledKey;}
  public static EngineBlob Blob(byte[] b){return EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.AutomapEnemiesKind&&v.Pointers.Length>0);}
  static int[] Original(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Relocated source automap mappings are not verified.");byte[] init={0xa2,0xc6,0,0xa9,0xff,0xff,0x9f,0xb6,0x70,0x70,0xca,0xca,0x10,0xf8},entry={0x3d,0xa0,0xb9,0x3e,0xa0,0xbc,0xf1,0xb6,0x70,0x3d,0xa0,0xc6,5,0x15,1},tail={0x3e,0xa1,0x3c,0x3e,0x58,0x1d,0x40};Bin.Require(Bin.Matches(b,0x1f3c70,init)&&Bin.Matches(b,0x6d1f,entry)&&Bin.Matches(b,0x6d42,tail),"Unsupported native automap object list/layout.");if(Bin.Matches(b,AutomapEnemiesCode.Hook,AutomapEnemiesCode.Native))return new[]{115,0};var blob=Blob(b);Bin.Require(blob!=null,"Unknown automap enemy bridge.");return AutomapEnemiesCode.Read(b,blob.InitialAddress+16);}
  public static int Get(EngineSettings s,byte[] b,bool enabled){int[] prior=Original(b);int value;return s.Values!=null&&s.Values.TryGetValue(enabled?EnabledKey:ColorKey,out value)?value:prior[enabled?1:0];}
  public static void Set(EngineSettings s,byte[] b,bool enabled,int value){Bin.Require(value>=0&&value<=(enabled?1:255),"Choose an enemy arrow palette index 0..255 or visibility on/off.");int baseline=Original(b)[enabled?1:0];if(s.Values==null)s.Values=new Dictionary<string,int>();string key=enabled?EnabledKey:ColorKey;if(value==baseline)s.Values.Remove(key);else s.Values[key]=value;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){if(!rom.Project.Engine.Values.Keys.Any(Resolve))return;int enable=Get(rom.Project.Engine,rom.Bytes,true);Bin.Require(enable>=0&&enable<=1,"Invalid enemy arrow visibility.");int color=Get(rom.Project.Engine,rom.Bytes,false);Bin.Require(color>=0&&color<=255,"Invalid enemy arrow color.");bool enabled=enable!=0;if(!enabled&&Blob(rom.Bytes)==null)return;EngineStorage.Allocate(rom,target,free,AutomapEnemiesCode.Build(color,enabled),EngineStorage.AutomapEnemiesKind,31,AutomapEnemiesCode.Hook+1);}
 }
}
