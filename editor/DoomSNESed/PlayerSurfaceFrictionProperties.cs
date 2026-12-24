using System;using System.ComponentModel;
namespace DoomSNESed {
 public sealed class SurfaceFrictionTarget {public int Color;}
 public sealed class PlayerSurfaceFrictionProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly int color;
  public PlayerSurfaceFrictionProperties(EngineSettings settings,byte[] bytes,int color){this.settings=settings;this.bytes=bytes;this.color=color;PlayerSurfaceFrictionSettings.Get(settings,bytes,color);}
  [Category("Surface"),DisplayName("Floor color index"),ReadOnly(true),Description("Live sector floor palette value. The rule applies to all sectors using this floor color, including sectors changed by native actions. Ceiling colors do not select movement rules.")]
  public int Color {get{return color;}}
  [Category("Surface"),DisplayName("ROM color preview"),ReadOnly(true),Description("Normal in-game palette color read from this ROM. Lighting may shade it differently during gameplay. This is a preview, not a palette editor.")]
  public System.Drawing.Color Preview {get{return AssetPreview.PaletteBytes(bytes,color);}}
  [Category("Surface"),DisplayName("Override friction"),RefreshProperties(RefreshProperties.All),Description("Enable a grounded friction rule for this floor color. Off inherits the global moving/coasting settings. Disabling every rule keeps an existing reusable helper counted in ROM space.")]
  public bool Enabled {get{return PlayerSurfaceFrictionSettings.Get(settings,bytes,color)>=0;}set{if(value==Enabled)return;PlayerSurfaceFrictionSettings.Set(settings,bytes,color,value?PlayerMomentum.Get(settings,bytes,PlayerMomentum.RetentionKey):-1);}}
  [Category("Surface"),DisplayName("Momentum retained (%)"),RefreshProperties(RefreshProperties.All),Description("0..100 percent horizontal velocity retained per native grounded update. Higher values glide more; 100 uses the native maximum99.997%. Editing enables the override. Applies both while moving and coasting on this color. Global snap-to-stop and threshold still apply. Does not change airborne friction, sinking or gravity.")]
  public double Retention {get{int v=PlayerSurfaceFrictionSettings.Get(settings,bytes,color);return Math.Round((v<0?PlayerMomentum.Get(settings,bytes,PlayerMomentum.RetentionKey):v)*100.0/32768,3);}set{Bin.Require(!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=0&&value<=100,"Surface momentum retention must be0..100 percent.");PlayerSurfaceFrictionSettings.Set(settings,bytes,color,Math.Min(32767,(int)Math.Round(value*32768/100,MidpointRounding.AwayFromZero)));}}
  [Category("View sinking"),DisplayName("View sinking depth"),RefreshProperties(RefreshProperties.All),Description("0 disables sinking for this floor color;1..36 lowers the view by native height units while grounded, with a six-unit minimum eye height. Adjusts smoothly using the native frame-time step and the current standing/crouched target. Jumping restores the stance target while airborne. Does not lower the physical actor, change collision size, add liquid damage or alter gravity. Analyze measures the actual retained Engine allocation.")]
  public int SinkingDepth {get{return PlayerSurfaceEyeSettings.Get(settings,bytes,color);}set{PlayerSurfaceEyeSettings.Set(settings,bytes,color,value);}}
 }
}
