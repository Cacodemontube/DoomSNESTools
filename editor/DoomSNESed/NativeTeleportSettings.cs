using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
 public static class NativeTeleportSettings {
  public const int Start=0x2ef2;
  public static readonly string[] Keys={"teleport.keepMomentum","teleport.keepAngle","teleport.twoWay"};
  static readonly int[][] Patches={new[]{0x2f7e,0x2f81},new[]{0x2f88},new[]{0x2ef4,0x2ef5,0x2eff,0x2f00}};
  static readonly byte[] Native="2c bc 0b f9 01 3d 43 3e c4 3d 33 2c bc 0b ee 01 3d a0 8e 3e 58 14 40 3e 54 16 40 f3 a9 d7 94 ff fc d6 01 3d ac 8e 94 ff 7f 8d 01 3d a4 a6 24 c0 f0 98 00 3d 40 3f df 3d ae 4b f3 72 30 a6 ff 2e 3e 59 23 3e 5e d6 ef de 64 08 f4 b3 11 3e 5c 11 41 21 b1 09 ea b1 3e 55 3d 40 3e 65 08 f2 11 21 3e 56 bc 12 3e 56 60 1e 41 32 11 ef de d2 d2 21 3d ef de b1 32 d2 d2 32 ef de d2 d2 3d ef de 32 d2 d2 b3 3e 52 11 40 b1 32 d2 d2 60 32 d2 d2 32 ef de d2 d2 3d ef 32 d2 d2 b6 3d 32 22 3e 5c bc 3e 55 3d 40 e0 0b 02 b1 b0 32 fb 08 ab".Split(' ').Select(s=>Convert.ToByte(s,16)).ToArray();
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  public static void Validate(byte[] bytes){Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Teleport controls require a supported retail-layout ROM.");for(int i=0;i<Native.Length;i++){int p=Start+i;if(Patches.Any(v=>v.Contains(p)))continue;Bin.Require(bytes[p]==Native[i],"Native teleport destination/sector code differs.");}foreach(var group in Patches){bool original=group.All(p=>bytes[p]==Native[p-Start]),patched=group.All(p=>bytes[p]==1);Bin.Require(original||patched,"Native teleport option has a partial or unknown patch.");}}
  // Repeatability verifies the same entry prefixes; accept only the two exact
  // direction variants, never arbitrary altered route instructions.
  public static bool MatchesRoute(byte[] bytes,int route,byte[] expected){int p=route&0x7fff;for(int i=0;i<expected.Length;i++){int at=p+i;if(Patches[2].Contains(at)){if(bytes[at]!=expected[i]&&bytes[at]!=1)return false;}else if(bytes[at]!=expected[i])return false;}if(route==0xaef2||route==0xaefd){bool first=bytes[0x2ef4]==1&&bytes[0x2ef5]==1,second=bytes[0x2eff]==1&&bytes[0x2f00]==1;if(first!=second)return false;if(!first&&(!Bin.Matches(bytes,0x2ef4,new byte[]{0x0b,0xf9})||!Bin.Matches(bytes,0x2eff,new byte[]{0x0b,0xee})))return false;}return true;}
  public static bool Get(EngineSettings settings,byte[] bytes,int field){Validate(bytes);Bin.Require(field>=0&&field<Keys.Length,"Choose a teleport setting.");int value;if(settings.Values!=null&&settings.Values.TryGetValue(Keys[field],out value)){Bin.Require(value==0||value==1,"Teleport settings must be on or off.");return value!=0;}return bytes[Patches[field][0]]==1;}
  public static void Set(EngineSettings settings,byte[] bytes,int field,bool value){bool original=Get(new EngineSettings(),bytes,field);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(Keys[field]);else settings.Values[Keys[field]]=value?1:0;}
  public static void Apply(Rom rom,byte[] target){var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;Validate(rom.Bytes);Validate(target);for(int field=0;field<Keys.Length;field++){if(!settings.Values.ContainsKey(Keys[field]))continue;bool enabled=Get(settings,rom.Bytes,field);foreach(int p in Patches[field]){byte next=enabled?(byte)1:Native[p-Start];if(target[p]!=next)rom.Budget.EnginePatched++;target[p]=next;}}}
 }
 public sealed class NativeTeleportProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public NativeTeleportProperties(EngineSettings changes,byte[] source){settings=changes;bytes=source;NativeTeleportSettings.Validate(bytes);}
  [Category("Momentum"),DisplayName("Keep horizontal momentum"),Description("Retain native fixed-point X/Y velocities instead of clearing them on teleport. Destination height and native sector-list removal/addition are unchanged.")]
  public bool Momentum{get{return NativeTeleportSettings.Get(settings,bytes,0);}set{NativeTeleportSettings.Set(settings,bytes,0,value);}}
  [Category("Facing"),DisplayName("Keep entering angle"),Description("Keep the object's current facing instead of taking the destination teleport spot's angle. Applies to the native teleport handlers; destination coordinates and sector bookkeeping stay native.")]
  public bool Angle{get{return NativeTeleportSettings.Get(settings,bytes,1);}set{NativeTeleportSettings.Set(settings,bytes,1,value);}}
  [Category("Crossing"),DisplayName("Allow crossing from either side"),Description("Allow native once/repeat teleport lines to trigger in either crossing direction. Once-only lines still mark themselves used. Does not change actor eligibility, tags or destination selection.")]
  public bool TwoWay{get{return NativeTeleportSettings.Get(settings,bytes,2);}set{NativeTeleportSettings.Set(settings,bytes,2,value);}}
 }
}
