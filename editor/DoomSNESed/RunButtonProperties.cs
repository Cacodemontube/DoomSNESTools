using System;using System.ComponentModel;
namespace DoomSNESed {
 public sealed class RunButtonProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly bool crouch,jump,run;readonly NativeLookProperties look;
  public RunButtonProperties(EngineSettings settings,byte[] bytes){this.settings=settings;this.bytes=bytes;look=new NativeLookProperties(settings,bytes);crouch=PlayerCrouchSettings.Original(bytes);jump=PlayerJumpSettings.Original(bytes);PlayerMovement.Verify(bytes);run=bytes[0x3b1]==0xc1;}
  bool Value(string key,bool baseline){int value;if(settings.Values==null||!settings.Values.TryGetValue(key,out value))return baseline;Bin.Require(value==0||value==1,"Invalid Run button setting.");return value!=0;}
  [Category("Run button"),DisplayName("Crouch while holding Run"),RefreshProperties(RefreshProperties.All),Description("Use the original Run button to crouch: collision height 28 instead of 56 and eye height 21 instead of 42. Release to stand when there is enough ceiling space. Without Always run, movement uses walking speed. Adds 5,136 ROM bytes, counted by the storage meter. Disabling restores native controls but retains this reserved helper for reuse.")]
  public bool Crouch {get{return Value(PlayerCrouchSettings.Key,crouch);}set{PlayerCrouchSettings.Set(settings,bytes,value);if(value){PlayerJumpSettings.Set(settings,bytes,false);NativeLookSettings.Set(settings,bytes,NativeLookSettings.RunKey,false);}}}
  [Category("Run button"),DisplayName("Jump when pressing Run"),RefreshProperties(RefreshProperties.All),Description("Use the original Run button to jump. Release and press again for another jump; holding does not repeat. Selecting this turns off crouch on Run. Always run keeps running movement available. Adds 2,064 ROM bytes; disabling retains the allocation for reuse. Uses gravity from Player / Movement, including zero and inverted gravity. Inverted gravity jumps away from the ceiling. Disabling jumping preserves custom falling in the same allocation.")]
  public bool Jump {get{return Value(PlayerJumpSettings.Key,jump);}set{PlayerJumpSettings.Set(settings,bytes,value);if(value){PlayerCrouchSettings.Set(settings,bytes,false);NativeLookSettings.Set(settings,bytes,NativeLookSettings.RunKey,false);}}}
  [Category("Run button"),DisplayName("Hold Run to look around"),RefreshProperties(RefreshProperties.All),Description("Hold the Run-button action to stop horizontal movement and use Up/Down to look, Left/Right to turn. Release retains pitch. Selecting this disables jump and crouch on Run. Mouse look and inversion are also available under Controls / Looking.")]
  public bool LookAround {get{return look.RunHeld;}set{look.RunHeld=value;}}
  [Category("Movement"),DisplayName("Always run"),RefreshProperties(RefreshProperties.All),Description("Use running speed without holding Run. Can be combined with jumping, crouching or Run-held look. During Run-held look horizontal movement stops until release. The Walking and Running top speed properties remain under Player / Movement.")]
  public bool AlwaysRun {get{return Value(PlayerMovement.RunKey,run);}set{PlayerMovement.Set(settings,bytes,true,value?1:0);}}
 }
}
