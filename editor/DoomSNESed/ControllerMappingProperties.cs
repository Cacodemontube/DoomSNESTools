using System;using System.ComponentModel;
namespace DoomSNESed {
 public enum SnesBinding {Disabled=0,B=1,Y=2,Select=3,Start=4,Up=5,Down=6,Left=7,Right=8,A=9,X=10,L=11,R=12}
 public sealed class ControllerMappingProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public ControllerMappingProperties(EngineSettings s,byte[] b){settings=s;bytes=b;}
  SnesBinding Get(int i){return(SnesBinding)ControllerPollSettings.Get(settings,bytes)[i];}void Set(int i,SnesBinding v){ControllerPollSettings.Set(settings,bytes,i,(int)v);}
  [Category("Weapon selection"),DisplayName("L + R + Up / Down weapon cycling"),Description("Hold both mapped shoulder buttons to stop walking and turning. Tap Up for the next owned weapon or Down for the previous one. Release both to move normally. X still cycles weapons.")]
  public bool ShoulderWeaponCycle{get{return WeaponChordAllocation.Get(settings,bytes);}set{WeaponChordAllocation.Set(settings,bytes,value);}}
  public void RestoreNative(){for(int i=0;i<12;i++)ControllerPollSettings.Set(settings,bytes,i,i+1);}
  [Category("Actions"),DisplayName("Fire (Y)"),Description("Choose the physical SNES button that sends the native Y action. Applies to gameplay and its pause/menu controls; startup title menus keep their original buttons.")]public SnesBinding Fire{get{return Get(1);}set{Set(1,value);}}
  [Category("Actions"),DisplayName("Run / alternate action (B)"),Description("Choose the physical button that sends native B. Its behavior follows Controls / Run button, including enabled jumping, crouching or Run-held look.")]public SnesBinding Run{get{return Get(0);}set{Set(0,value);}}
  [Category("Actions"),DisplayName("Use (A)")]public SnesBinding Use{get{return Get(8);}set{Set(8,value);}}
  [Category("Actions"),DisplayName("Cycle weapon (X)")]public SnesBinding Weapon{get{return Get(9);}set{Set(9,value);}}
  [Category("Actions"),DisplayName("Pause (Start)"),Description("Keep a reachable Pause binding. Disabled or shared bindings can prevent use of in-game menus; reopening the ROM in the tool lets you restore them.")]public SnesBinding Pause{get{return Get(3);}set{Set(3,value);}}
  [Category("Actions"),DisplayName("Automap (Select)")]public SnesBinding Automap{get{return Get(2);}set{Set(2,value);}}
  [Category("Movement"),DisplayName("Forward (Up)")]public SnesBinding Forward{get{return Get(4);}set{Set(4,value);}}
  [Category("Movement"),DisplayName("Backward (Down)")]public SnesBinding Backward{get{return Get(5);}set{Set(5,value);}}
  [Category("Movement"),DisplayName("Turn left (Left)")]public SnesBinding Left{get{return Get(6);}set{Set(6,value);}}
  [Category("Movement"),DisplayName("Turn right (Right)")]public SnesBinding Right{get{return Get(7);}set{Set(7,value);}}
  [Category("Movement"),DisplayName("Strafe left (L)")]public SnesBinding StrafeLeft{get{return Get(10);}set{Set(10,value);}}
  [Category("Movement"),DisplayName("Strafe right (R)")]public SnesBinding StrafeRight{get{return Get(11);}set{Set(11,value);}}
 }
}
