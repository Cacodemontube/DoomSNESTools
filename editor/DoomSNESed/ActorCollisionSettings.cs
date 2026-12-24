using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // rlodDiameter/rlodHeight in the native five-byte object definition.
 // These are physical bounds, independent of the billboard artwork.
 public static class ActorCollisionSettings {
  static string Key(int type,bool height){Bin.Require(type>=6&&type<=14,"Choose an original enemy.");return "actorCollision."+type+(height?".height":".diameter");}
  public static bool Resolve(string key){if(key==null)return false;var p=key.Split('.');int type;return p.Length==3&&p[0]=="actorCollision"&&int.TryParse(p[1],out type)&&type>=6&&type<=14&&(p[2]=="height"||p[2]=="diameter")&&key==Key(type,p[2]=="height");}
  public static void Validate(bool height,int value){Bin.Require(height?value>=1&&value<=128:value>=2&&value<=192&&(value&1)==0,height?"Collision height must be1..128 native map units.":"Collision diameter must be an even number2..192 native map units.");}
  public static int Get(EngineSettings settings,byte[] source,int type,bool height){int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key(type,height),out value)){Validate(height,value);return value;}return source[ActorObjectTables.DefinitionAddress(source,type)+(height?3:2)];}
  public static void Set(EngineSettings settings,byte[] source,int type,bool height,int value){Validate(height,value);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==Get(new EngineSettings(),source,type,height))settings.Values.Remove(Key(type,height));else settings.Values[Key(type,height)]=value;}
  public static void Apply(Rom rom,byte[] target){if(rom.Project.Engine==null||rom.Project.Engine.Values==null)return;foreach(var change in rom.Project.Engine.Values.Where(v=>Resolve(v.Key)).ToArray()){var p=change.Key.Split('.');int type=int.Parse(p[1]);bool height=p[2]=="height";Validate(height,change.Value);byte[] definition=Bin.Slice(target,ActorObjectTables.DefinitionAddress(target,type),5);definition[height?3:2]=(byte)change.Value;byte[] updated=ActorObjectTables.UpdateDefinition(target,type,definition);for(int i=0;i<target.Length;i++)if(target[i]!=updated[i]){rom.Budget.EnginePatched++;target[i]=updated[i];}var layout=ActorModule.Find(target);if(layout!=null){rom.EngineBlocks.RemoveAll(b=>b.Kind==ActorObjectTables.Kind);rom.EngineBlocks.Add(ActorModule.Blob(target,layout));}}}
 }
}

