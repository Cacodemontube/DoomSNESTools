using System;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public sealed class PowerupDefinition {public string Name,Key;public int Address,Counter;}
 public static class PowerupEngine {
  public static readonly PowerupDefinition[] Powerups={new PowerupDefinition{Name="Berserk",Key="berserk",Address=0x33bb,Counter=0x1f},new PowerupDefinition{Name="Radiation suit",Key="radiation",Address=0x33ec,Counter=0x1e},new PowerupDefinition{Name="Invisibility",Key="invisibility",Address=0x33f8,Counter=0xf5},new PowerupDefinition{Name="Invulnerability",Key="invulnerability",Address=0x3400,Counter=0x20},new PowerupDefinition{Name="Light goggles",Key="goggles",Address=0x3417,Counter=0x21}};
  public static string Key(PowerupDefinition p){return "powerup."+p.Key+".timer";}
  public static PowerupDefinition Resolve(string key){return Powerups.FirstOrDefault(p=>Key(p)==key);}
  static int Read(byte[] b,PowerupDefinition p){Bin.Require(!RomLayout.SourceBuilt(b)&&b[p.Address-1]==0xf0&&b[p.Address+2]==0x3e&&b[p.Address+3]==0xa0&&b[p.Address+4]==p.Counter,"Unsupported native power-up timer.");int value=Bin.U16(b,p.Address);Bin.Require(value>0&&value<=32767,"Unsupported signed power-up timer.");return value;}
  public static int Get(EngineSettings s,byte[] b,PowerupDefinition p){int original=Read(b,p),value;return s.Values!=null&&s.Values.TryGetValue(Key(p),out value)?value:original;}
  public static void Set(EngineSettings s,byte[] b,PowerupDefinition p,int value){int original=Read(b,p);Bin.Require(value>0&&value<=32767,"Power-up timer must be 1..32767 ticks.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Key(p));else s.Values[Key(p)]=value;}
  public static void Apply(Rom rom,byte[] target){foreach(var p in Powerups){int value;if(!rom.Project.Engine.Values.TryGetValue(Key(p),out value))continue;Read(rom.Bytes,p);Bin.Require(value>0&&value<=32767,"Invalid power-up timer.");for(int i=0;i<2;i++){byte b=(byte)(value>>(8*i));if(target[p.Address+i]!=b)rom.Budget.EnginePatched++;target[p.Address+i]=b;}}}
 }
 public class PowerupProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly PowerupDefinition powerup;
  public PowerupProperties(EngineSettings s,byte[] b,PowerupDefinition p){settings=s;bytes=b;powerup=p;PowerupEngine.Get(s,b,p);}
  [RefreshProperties(RefreshProperties.All),Category("Native effect"),DisplayName("Timer (seconds)"),Description("Nominal timer at 60 ticks/second. Rounded to native ticks, maximum 32767. Native update/expiry rules stay unchanged. For Berserk this controls the red tint; its fist-strength flag stays active until the next level.")]
  public double Timer {get{return PowerupEngine.Get(settings,bytes,powerup)/60.0;}set{Bin.Require(!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=1.0/60&&value<=32767.0/60,"Timer must be 1/60..546.1167 seconds.");PowerupEngine.Set(settings,bytes,powerup,(int)Math.Round(value*60,MidpointRounding.AwayFromZero));}}
  [Category("Native effect"),DisplayName("Timer ticks"),ReadOnly(true)]
  public int Ticks {get{return PowerupEngine.Get(settings,bytes,powerup);}}
 }
}
