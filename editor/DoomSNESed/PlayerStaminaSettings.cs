using System;using System.ComponentModel;
namespace DoomSNESed {
 public static class PlayerStaminaSettings {
  public const string EnabledKey="player.stamina.enabled",CapacityKey="player.stamina.capacity",MeterKey="player.stamina.showMeter";
  public static bool Resolve(string key){return key==EnabledKey||key==CapacityKey||key==MeterKey;}
  public static int Get(EngineSettings settings,byte[] rom,bool capacity){var prior=PlayerConditionAllocation.Find(rom);int value=capacity?(prior==null?300:prior.Capacity):(prior!=null&&prior.Stamina?1:0),change;if(settings.Values.TryGetValue(capacity?CapacityKey:EnabledKey,out change))value=change;Bin.Require(capacity?value>=1&&value<=18000:value==0||value==1,"Invalid stamina setting.");return value;}
  public static bool GetMeter(EngineSettings settings,byte[] rom){var prior=PlayerConditionAllocation.Find(rom);int value=prior==null||prior.MeterVisible?1:0,change;if(settings.Values.TryGetValue(MeterKey,out change))value=change;Bin.Require(value==0||value==1,"Invalid stamina meter switch.");return value!=0;}
  public static void SetMeter(EngineSettings settings,byte[] rom,bool value){bool baseline=GetMeter(new EngineSettings(),rom);if(value==baseline)settings.Values.Remove(MeterKey);else settings.Values[MeterKey]=value?1:0;}
  public static void Set(EngineSettings settings,byte[] rom,bool capacity,int value){Bin.Require(capacity?value>=1&&value<=18000:value==0||value==1,"Invalid stamina setting.");int baseline=Get(new EngineSettings(),rom,capacity);string key=capacity?CapacityKey:EnabledKey;if(value==baseline)settings.Values.Remove(key);else settings.Values[key]=value;}
 }
 public sealed class PlayerStaminaProperties {
  readonly EngineSettings settings;readonly byte[] rom;public PlayerStaminaProperties(EngineSettings s,byte[] b){settings=s;rom=b;}
  [Category("Running stamina"),DisplayName("Enabled"),Description("Optional stamina for normal running. Exhaustion changes running to walking until you release Run. Walking or resting restores stamina at the same rate. Uses one inactive movable-object slot and a native ROM helper. The readout is configured under HUD and status bar / Gameplay counters and notifications.")]
  public bool Enabled{get{return PlayerStaminaSettings.Get(settings,rom,false)!=0;}set{PlayerStaminaSettings.Set(settings,rom,false,value?1:0);}}
  [Browsable(false),Category("Running stamina"),DisplayName("Show stamina meter"),Description("Show current stamina as a percentage using the native red Doom font. Requires stamina to be enabled.")]
  public bool ShowMeter{get{return PlayerStaminaSettings.GetMeter(settings,rom);}set{PlayerStaminaSettings.SetMeter(settings,rom,value);}}
  [Category("Running stamina"),DisplayName("Running time (seconds)"),Description("1..300 seconds, measured in native NTSC video ticks.")]
  public int Seconds{get{return PlayerStaminaSettings.Get(settings,rom,true)/60;}set{Bin.Require(value>=1&&value<=300,"Choose1..300seconds.");PlayerStaminaSettings.Set(settings,rom,true,value*60);}}
 }
}
