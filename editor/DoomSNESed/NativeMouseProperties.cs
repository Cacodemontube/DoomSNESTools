using System;using System.Linq;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 [TypeConverter(typeof(NativeMouseActionConverter))]
 public enum NativeMouseAction {Disabled=0,Fire=1,Use=2,Run=3,NextWeapon=4,Pause=5,Automap=6,StrafeLeft=7,StrafeRight=8,Forward=9,Backward=10,TurnLeft=11,TurnRight=12}
 public sealed class NativeMouseActionConverter:EnumConverter {
  static readonly string[] Names={"Disabled","Fire","Use","Run-button action","Next weapon","Pause","Automap","Strafe left","Strafe right","Forward","Backward","Turn left","Turn right"};
  public NativeMouseActionConverter():base(typeof(NativeMouseAction)){}
  public static string Name(int value){MouseActionCode.Mask(value);return Names[value];}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type type){if(type==typeof(string)&&value is NativeMouseAction)return Name((int)(NativeMouseAction)value);return base.ConvertTo(context,culture,value,type);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var text=value as string;if(text!=null){for(int i=0;i<Names.Length;i++)if(string.Equals(text,Names[i],StringComparison.OrdinalIgnoreCase))return(NativeMouseAction)i;}return base.ConvertFrom(context,culture,value);}
 }
 public sealed class NativeMouseProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly bool baseline;readonly int[] baselineActions;readonly NativeLookProperties look;
  public NativeMouseProperties(EngineSettings s,byte[] b){settings=s;bytes=b;look=new NativeLookProperties(s,b);baseline=NativeMouseSettings.Get(new EngineSettings(),b);baselineActions=MouseActionProfile.Get(new EngineSettings(),b);}
  int GetAction(int field){int value=settings.Values!=null&&settings.Values.TryGetValue(MouseActionProfile.Key(field),out value)?value:baselineActions[field];MouseActionCode.Mask(value);return value;}
  public int[] Actions(){return Enumerable.Range(0,4).Select(GetAction).ToArray();}public void RestoreActions(){var actions=MouseActionCode.Default;for(int i=0;i<4;i++)MouseActionProfile.Set(settings,bytes,i,actions[i]);}
  [Category("Mouse"),DisplayName("Enable port 2 mouse"),Description("Use a controller in port 1 and a SNES mouse in port 2. Applies to the exported ROM, including compatible emulators and PreviewEngine. Click the preview to capture the mouse; Escape releases it. Mouse assignments are independent of controller remapping."),RefreshProperties(RefreshProperties.All)]
  public bool Enabled{get{int value;return settings.Values!=null&&settings.Values.TryGetValue(NativeMouseSettings.Key,out value)?value!=0:baseline;}set{NativeMouseSettings.Set(settings,bytes,value);if(!value)NativeLookSettings.Set(settings,bytes,NativeLookSettings.MouseKey,false);}}
  [Category("Look"),DisplayName("Continuous vertical look"),RefreshProperties(RefreshProperties.All),Description("Use vertical mouse motion to look instead of moving forward/backward. Enables the port2 mouse. The controller remains in port1; horizontal mouse motion still turns.")]
  public bool MouseLook {get{return look.MouseLook;}set{look.MouseLook=value;}}
  [Category("Look"),DisplayName("Invert vertical look"),RefreshProperties(RefreshProperties.All),Description("Reverse vertical mouse look, including mouse look while Run is held. Controller Up/Down directions remain unchanged.")]
  public bool InvertMouseY {get{return look.InvertMouseY;}set{look.InvertMouseY=value;}}
  public int LookMode(){return(look.MouseLook?1:0)|(look.RunHeld?2:0)|(look.InvertMouseY?4:0);}
  [Category("Button actions"),DisplayName("Left button"),RefreshProperties(RefreshProperties.All),Description("Native action while the left button is held. Run-button action follows the Run button setting, including its enabled jump/crouch behavior. Disabled assigns no button action; mouse-axis movement remains available.")]
  public NativeMouseAction LeftButton{get{return(NativeMouseAction)GetAction(0);}set{MouseActionProfile.Set(settings,bytes,0,(int)value);}}
  [Category("Button actions"),DisplayName("Right button"),RefreshProperties(RefreshProperties.All),Description("Native action while the right button is held. Both-button and right-plus-backward gestures have their own assignments and take precedence while active.")]
  public NativeMouseAction RightButton{get{return(NativeMouseAction)GetAction(1);}set{MouseActionProfile.Set(settings,bytes,1,(int)value);}}
  [Category("Gesture actions"),DisplayName("Both buttons"),RefreshProperties(RefreshProperties.All),Description("Action while both physical mouse buttons are held, instead of combining the single-button actions. Native default: Pause. Controller pause remains independently available.")]
  public NativeMouseAction BothButtons{get{return(NativeMouseAction)GetAction(2);}set{MouseActionProfile.Set(settings,bytes,2,(int)value);}}
  [Category("Gesture actions"),DisplayName("Right + backward motion"),RefreshProperties(RefreshProperties.All),Description("Action when moving backward quickly with only the right button held. Replaces the right-button action during that gesture. Native default: Next weapon. Disabled assigns no action during the gesture; choose the same action as Right button to keep it active.")]
  public NativeMouseAction RightBackward{get{return(NativeMouseAction)GetAction(3);}set{MouseActionProfile.Set(settings,bytes,3,(int)value);}}
 }
}
