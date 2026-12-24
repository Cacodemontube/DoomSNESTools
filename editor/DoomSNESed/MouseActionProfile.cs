using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class MouseActionProfile {
  public static string Key(int field){Bin.Require(field>=0&&field<4,"Unknown mouse button or gesture.");return "controls.mouse.action."+field;}
  public static bool Resolve(string key){return Enumerable.Range(0,4).Any(i=>key==Key(i));}
  public static int Pack(int[] actions){MouseActionCode.Validate(actions);int value=0;for(int i=0;i<4;i++)value|=actions[i]<<(i*4);return value;}
  public static int[] Unpack(int value){Bin.Require(value>=0&&value<=65535,"Invalid mouse action profile.");var actions=Enumerable.Range(0,4).Select(i=>(value>>(i*4))&15).ToArray();MouseActionCode.Validate(actions);return actions;}
  public static int[] Get(EngineSettings settings,byte[] rom){var owner=MouseLoaderFormat.Find(rom);var actions=owner==null?MouseActionCode.Default:owner.Actions;for(int i=0;i<4;i++){int value;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key(i),out value))actions[i]=value;}MouseActionCode.Validate(actions);return actions;}
  public static void Set(EngineSettings settings,byte[] rom,int field,int value){string key=Key(field);MouseActionCode.Mask(value);int baseline=Get(new EngineSettings(),rom)[field];if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==baseline)settings.Values.Remove(key);else settings.Values[key]=value;}
 }
}
