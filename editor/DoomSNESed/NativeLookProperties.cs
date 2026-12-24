using System;using System.ComponentModel;
namespace DoomSNESed {
 public sealed class NativeLookProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly int original;
  public NativeLookProperties(EngineSettings settings,byte[] bytes){this.settings=settings;this.bytes=bytes;original=NativeLookSettings.Original(bytes);}
  bool Value(string key,int mask){int value;if(settings.Values!=null&&settings.Values.TryGetValue(key,out value)){Bin.Require(value==0||value==1,"Native look must be on or off.");return value!=0;}return(original&mask)!=0;}
  [Category("Look controls"),DisplayName("Hold Run to look around"),RefreshProperties(RefreshProperties.All),Description("Hold the assigned Run-button action to stop horizontal movement. Up/down look vertically; left/right turn. With a SNES mouse enabled, vertical mouse motion also looks while Run is held. Release retains the viewing pitch. Selecting this turns off jump and crouch on Run. Uses the engine's perspective-shift view, not true3D camera rotation. Analyze checks native ROM space; no maps are removed automatically.")]
  public bool RunHeld {get{return Value(NativeLookSettings.RunKey,2);}set{if(value){PlayerJumpSettings.Set(settings,bytes,false);PlayerCrouchSettings.Set(settings,bytes,false);}NativeLookSettings.Set(settings,bytes,NativeLookSettings.RunKey,value);}}
  [Category("Look controls"),DisplayName("Continuous mouse look"),RefreshProperties(RefreshProperties.All),Description("Use vertical SNES mouse motion to look instead of moving forward/backward. Enables the mouse in port2; the controller remains in port1. Horizontal mouse motion still turns. Requires a compatible SNES mouse device in an emulator or hardware, or PreviewEngine's mouse capture. Can be combined with Run-held look.")]
  public bool MouseLook {get{return Value(NativeLookSettings.MouseKey,1);}set{if(value)NativeMouseSettings.Set(settings,bytes,true);NativeLookSettings.Set(settings,bytes,NativeLookSettings.MouseKey,value);}}
  [Category("Mouse"),DisplayName("Invert vertical look"),Description("Reverse vertical mouse look. Controller Up/Down keep their ordinary look directions. Applies to continuous mouselook and Run-held mouse look.")]
  public bool InvertMouseY {get{return Value(NativeLookSettings.InvertKey,4);}set{NativeLookSettings.Set(settings,bytes,NativeLookSettings.InvertKey,value);}}
 }
}
