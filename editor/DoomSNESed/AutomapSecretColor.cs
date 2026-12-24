using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class AutomapSecretColor {
  public const string Key="automap.secretWalls";public const int Address=0x6b08;
  public static int Decode(int encoded){return ((ushort)(short)(sbyte)encoded>>1)&255;}
  public static bool Inline(int color){return color>=0&&color<256&&Decode((color*2)&255)==color;}
  public static int[] Original(byte[] b){
   if(b[AutomapLineColorsCode.Hook]==0xb6)return AutomapLineColorsProgramCode.VerifyBaseline(b);
   var owned=EngineStorage.Owned(b).Where(v=>v.Kind==EngineStorage.AutomapLineColorsKind).ToArray();Bin.Require(owned.Length==1,"Unsupported automap line-color helper ownership.");return AutomapLineColorsProgramCode.VerifyInstalled(b,owned[0].InitialAddress+16);
  }
  public static int Get(EngineSettings s,byte[] b){int[] colors=Original(b);int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value:colors[0];}
  public static void Set(EngineSettings s,byte[] b,int value){Bin.Require(value>=0&&value<256,"Choose a native palette index0..255.");int original=Original(b)[0];if(s.Values==null)s.Values=new Dictionary<string,int>();if(value==original)s.Values.Remove(Key);else s.Values[Key]=value;}
  public static void Apply(Rom r,byte[] target,List<Section> free){
   int value;bool secret=r.Project.Engine.Values.TryGetValue(Key,out value);bool ordinary=AutomapEngine.Keys.Take(4).Any(k=>r.Project.Engine.Values.ContainsKey(k));if(!secret&&(!ordinary||r.Bytes[AutomapLineColorsCode.Hook]==0xb6))return;
   int[] colors=Original(r.Bytes);if(secret){Bin.Require(value>=0&&value<256,"Invalid secret-wall palette index.");colors[0]=value;}
   colors[1]=target[0x6b0f];colors[2]=target[0x6b18];colors[3]=target[0x6b26];colors[4]=target[0x6b2c];
   EngineStorage.Allocate(r,target,free,AutomapLineColorsCode.Build(0x1f0010,colors),EngineStorage.AutomapLineColorsKind,31,AutomapLineColorsCode.Hook+3);
  }
 }
}
