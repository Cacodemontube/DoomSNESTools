using System;using System.Collections.Generic;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public enum InventorySkill {Easy=0,Medium=1,Hard=2,UltraViolence=3,Nightmare=4}
 public static class PlayerInventory {
  public static string SkillName(InventorySkill skill){int index=(int)skill;Bin.Require(index>=0&&index<5,"Unknown inventory difficulty.");return new[]{"I'm Too Young to Die","Hey, Not Too Rough!","Hurt Me Plenty","Ultra-Violence","Nightmare!"}[index];}
  static readonly string[] Fields={"armor","bullets","shells","rockets","cells"};
  public static string Key(int field,int skill){return "player.inventory."+skill+"."+Fields[field];}
  public static bool Resolve(string key,out int field,out int skill){field=skill=-1;string[] parts=(key??"").Split('.');return parts.Length==4&&parts[0]=="player"&&parts[1]=="inventory"&&int.TryParse(parts[2],out skill)&&skill>=0&&skill<5&&(field=Array.IndexOf(Fields,parts[3]))>=0;}
  static int[,] Original(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Unmapped player inventory engine.");var blob=EngineStorage.Owned(b).FirstOrDefault(v=>v.Kind==EngineStorage.InventoryKind&&v.Pointers.Length>0);if(blob!=null)return PlayerInventoryCode.Read(b,blob.InitialAddress+16);Bin.Require(b[PlayerInventoryCode.Hook]==0x9c&&Bin.U16(b,PlayerInventoryCode.Hook+1)==0x6e3,"Unsupported player inventory initializer.");var values=new int[5,5];int bullets=EnginePatches.Constants.Single(c=>c.Key=="player.startBullets").Read(b);for(int skill=0;skill<5;skill++)values[1,skill]=bullets;return values;}
  public static int[,] Values(EngineSettings s,byte[] b){var values=Original(b);int bullets;if(s.Values!=null&&s.Values.TryGetValue("player.startBullets",out bullets))for(int skill=0;skill<5;skill++)values[1,skill]=bullets;if(s.Values!=null)foreach(var item in s.Values){int field,skill;if(!Resolve(item.Key,out field,out skill))continue;Bin.Require(item.Value>=0&&item.Value<=32767,"Inventory values must be 0..32767.");values[field,skill]=item.Value;}return values;}
  public static int Get(EngineSettings s,byte[] b,int field,int skill){return Values(s,b)[field,skill];}
  public static void Set(EngineSettings s,byte[] b,int field,int skill,int value){Bin.Require(value>=0&&value<=32767,"Inventory values must be 0..32767.");int baseline=Original(b)[field,skill],bullets;if(field==1&&s.Values!=null&&s.Values.TryGetValue("player.startBullets",out bullets))baseline=bullets;if(s.Values==null)s.Values=new Dictionary<string,int>();if(value==baseline)s.Values.Remove(Key(field,skill));else s.Values[Key(field,skill)]=value;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){bool specific=rom.Project.Engine.Values.Keys.Any(k=>k.StartsWith("player.inventory.")),existing=EngineStorage.Owned(rom.Bytes).Any(b=>b.Kind==EngineStorage.InventoryKind&&b.Pointers.Length>0);if(!specific&&!(existing&&rom.Project.Engine.Values.ContainsKey("player.startBullets")))return;int[,] values=Values(rom.Project.Engine,rom.Bytes);EngineStorage.Allocate(rom,target,free,PlayerInventoryCode.Build(0x1f0010,values),EngineStorage.InventoryKind,31,PlayerInventoryCode.Hook+1);}
 }
 public sealed class PlayerInventoryProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly int skill;
  public PlayerInventoryProperties(EngineSettings s,byte[] b,InventorySkill skill){settings=s;bytes=b;this.skill=(int)skill;PlayerInventory.Values(s,b);}
  int Get(int field){return PlayerInventory.Get(settings,bytes,field,skill);}void Set(int field,int value){PlayerInventory.Set(settings,bytes,field,skill,value);}
  [Category("New game / episode"),DisplayName("Armor"),Description("Starting armor for this skill. New-game/episode initialization only; death and between-map inventory behavior remains native.")]
  public int Armor {get{return Get(0);}set{Set(0,value);}}
  [Category("New game / episode"),DisplayName("Bullets"),Description("Per-skill override. The Startup starting-bullets value supplies all skills unless individually overridden.")]
  public int Bullets {get{return Get(1);}set{Set(1,value);}}
  [Category("New game / episode"),DisplayName("Shells")]
  public int Shells {get{return Get(2);}set{Set(2,value);}}
  [Category("New game / episode"),DisplayName("Rockets")]
  public int Rockets {get{return Get(3);}set{Set(3,value);}}
  [Category("New game / episode"),DisplayName("Cells")]
  public int Cells {get{return Get(4);}set{Set(4,value);}}
 }
}
