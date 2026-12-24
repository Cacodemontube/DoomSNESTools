using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public enum ActorSpriteLight { Sector=0, PulsingGlow=0x800, FullBrightness=0x1000 }
 // Native rlodfGlow / rlodfShine, consumed by RLBuildTraceObjs2. Sprite shading only.
 public static class ActorSpriteLighting {
  const int Mask=0x1800;
  static string Key(int type){Bin.Require(type>=6&&type<=14,"Choose an original enemy.");return "actorLight."+type+".mode";}
  public static bool Resolve(string key){if(key==null)return false;var p=key.Split('.');int type;return p.Length==3&&p[0]=="actorLight"&&int.TryParse(p[1],out type)&&type>=6&&type<=14&&p[2]=="mode"&&key==Key(type);}
  static ActorSpriteLight Decode(int flags){return (flags&0x1000)!=0?ActorSpriteLight.FullBrightness:(flags&0x800)!=0?ActorSpriteLight.PulsingGlow:ActorSpriteLight.Sector;}
  static void Validate(ActorSpriteLight value){Bin.Require(Enum.IsDefined(typeof(ActorSpriteLight),value),"Choose sector lighting, pulsing glow or full brightness.");}
  public static ActorSpriteLight Get(byte[] definition){Bin.Require(definition!=null&&definition.Length==5,"Invalid actor definition.");return Decode(Bin.U16(definition,0));}
  public static void Set(byte[] definition,ActorSpriteLight value){Validate(value);Bin.Require(definition!=null&&definition.Length==5,"Invalid actor definition.");Bin.W16(definition,0,(Bin.U16(definition,0)&~Mask)|(int)value);}
  public static ActorSpriteLight Get(EngineSettings settings,byte[] source,int type){int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key(type),out value)){Validate((ActorSpriteLight)value);return (ActorSpriteLight)value;}return Decode(Bin.U16(source,ActorObjectTables.DefinitionAddress(source,type)));}
  public static void Set(EngineSettings settings,byte[] source,int type,ActorSpriteLight value){Validate(value);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==Get(new EngineSettings(),source,type))settings.Values.Remove(Key(type));else settings.Values[Key(type)]=(int)value;}
  public static void Apply(Rom rom,byte[] target){var settings=rom.Project.Engine;if(settings==null||settings.Values==null)return;foreach(var change in settings.Values.Where(v=>Resolve(v.Key)).ToArray()){int type=int.Parse(change.Key.Split('.')[1]);Validate((ActorSpriteLight)change.Value);int flags=Bin.U16(target,ActorObjectTables.DefinitionAddress(target,type));OriginalActorFlight.Flags(rom,target,type,(flags&~Mask)|change.Value);}}
 }
}
