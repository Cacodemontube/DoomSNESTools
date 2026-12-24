using System;using System.ComponentModel;
namespace DoomSNESed {
 public static class AutomapEngine {
  public static readonly string[] Keys={"automap.wall","automap.floor","automap.ceiling","automap.computer","automap.arrows","automap.rotate"};
  public static readonly int[] Addresses={0x6b0f,0x6b18,0x6b26,0x6b2c,0x6d19};
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0||key==AutomapBackground.Key||key==AutomapSecretColor.Key;}
  public static void Verify(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Automap mappings for relocated engines are not verified.");foreach(int p in Addresses)Bin.Require(b[p-1]==0xa0,"Unsupported automap color instruction.");Bin.Require(b[0x6b2d]==0x94&&b[0x6b31]==0x4e&&b[0x6d1a]==0x4e,"Unsupported automap color callbacks.");Bin.Require(b[0x6a60]==0xa0&&b[0x6a61]==0x4a&&b[0x6a62]==0x3f&&b[0x6a67]==3,"Unsupported automap rotation code.");Bin.Require((b[0x6a64]==0x3d&&b[0x6a65]==0xa0&&b[0x6a66]==0x14)||(b[0x6a64]==0xf0&&b[0x6a65]==0&&b[0x6a66]==0),"Unsupported automap orientation loader.");}
  public static int Get(EngineSettings s,byte[] b,int field){Verify(b);int value;return s.Values!=null&&s.Values.TryGetValue(Keys[field],out value)?value:field==5?(b[0x6a64]==0x3d?1:0):b[Addresses[field]];}
  public static void Set(EngineSettings s,byte[] b,int field,int value){Verify(b);Bin.Require(value>=0&&value<=(field==5?1:255),"Choose a native palette index (0..255) or rotation on/off.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();int original=field==5?(b[0x6a64]==0x3d?1:0):b[Addresses[field]];if(value==original)s.Values.Remove(Keys[field]);else s.Values[Keys[field]]=value;}
  public static void Apply(Rom rom,byte[] target){AutomapBackground.Apply(rom,target);for(int field=0;field<Keys.Length;field++){int value;if(!rom.Project.Engine.Values.TryGetValue(Keys[field],out value))continue;Verify(rom.Bytes);Bin.Require(value>=0&&value<=(field==5?1:255),"Invalid automap setting.");byte[] data=field==5?(value==1?new byte[]{0x3d,0xa0,0x14}:new byte[]{0xf0,0,0}):new[]{(byte)value};int p=field==5?0x6a64:Addresses[field];for(int i=0;i<data.Length;i++){if(target[p+i]!=data[i])rom.Budget.EnginePatched++;target[p+i]=data[i];}}}
 }
 public enum AutomapFloorDrawingMode { Precise=0,Fast=1 }
 public sealed class AutomapProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly bool sectorBaseline;
  public AutomapProperties(EngineSettings s,byte[] b){settings=s;bytes=b;AutomapEngine.Verify(b);var sector=AutomapSectorAllocation.Find(b);sectorBaseline=sector!=null&&sector.Enabled;}
  [Category("Zoom"),DisplayName("Starting zoom (%)"),Description("100% is the retail starting scale. Native range3.125%..399.988%. Starting zoom must lie between the zoom limits. This is the in-game automap,not the editor camera.")]
  public decimal StartingZoom{get{return NativeAutomapZoom.Percent(settings,bytes,0);}set{NativeAutomapZoom.SetPercent(settings,bytes,0,value);}}
  [Category("Zoom"),DisplayName("Minimum zoom (%)"),Description("Native zoom-out limit. Raising it also brings the starting zoom and maximum into range. Uses existing native instruction bytes.")]
  public decimal MinimumZoom{get{return NativeAutomapZoom.Percent(settings,bytes,1);}set{NativeAutomapZoom.SetPercent(settings,bytes,1,value);}}
  [Category("Zoom"),DisplayName("Maximum zoom (%)"),Description("Native zoom-in limit. Lowering it also brings the starting zoom and minimum into range. A custom maximum reserves144 native bank5f bytes;native button remapping,zoom stepping and map visibility remain unchanged. The reservation is retained when restoring defaults.")]
  public decimal MaximumZoom{get{return NativeAutomapZoom.Percent(settings,bytes,2);}set{NativeAutomapZoom.SetPercent(settings,bytes,2,value);}}
  public System.Drawing.Color Color(int index){return AssetPreview.PaletteBytes(bytes,index);}
  int Get(int field){return AutomapEngine.Get(settings,bytes,field);}void Set(int field,int value){AutomapEngine.Set(settings,bytes,field,value);}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Lines"),DisplayName("Solid wall color"),Description("Native palette index0..255 for ordinary solid walls. Secret/disguised walls have a separate color.")]
  public int Wall {get{return Get(0);}set{Set(0,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Lines"),DisplayName("Secret / disguised wall color"),Description("Any native palette index0..255. Discovery/computer-map rules remain native. Custom secret colors use a shared272-byte classifier, counted in ROM allocation. Helpers already in the loaded ROM remain reserved when colors are reset.")]
  public int SecretWall {get{return AutomapSecretColor.Get(settings,bytes);}set{AutomapSecretColor.Set(settings,bytes,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Lines"),DisplayName("Floor change color")]
  public int Floor {get{return Get(1);}set{Set(1,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Lines"),DisplayName("Ceiling / door color")]
  public int Ceiling {get{return Get(2);}set{Set(2,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Lines"),DisplayName("Computer-map color")]
  public int Computer {get{return Get(3);}set{Set(3,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Objects"),DisplayName("Player arrow color"),Description("Player arrow color. Optional enemy arrows have an independent color.")]
  public int Arrows {get{return Get(4);}set{Set(4,value);}}
  [Category("Objects"),DisplayName("Show enemy arrows"),Description("Draw arrows for living enemies, including undiscovered enemies. Filters player, projectiles and items. Off retains the retail player-only map. Requires a 176-byte native helper, counted by the ROM meter.")]
  public bool ShowEnemies {get{return AutomapEnemies.Get(settings,bytes,true)!=0;}set{AutomapEnemies.Set(settings,bytes,true,value?1:0);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Objects"),DisplayName("Enemy arrow color"),Description("Independent native palette index 0..255. Used when Show enemy arrows is enabled.")]
  public int EnemyColor {get{return AutomapEnemies.Get(settings,bytes,false);}set{AutomapEnemies.Set(settings,bytes,false,value);}}
  [Editor(typeof(AutomapColorEditor),typeof(System.Drawing.Design.UITypeEditor)),Category("Background"),DisplayName("Background color"),Description("Native palette color used to clear the automap bitmap. Retained while the transparent gameplay overlay is enabled; used again when the overlay option is disabled.")]
  public int Background {get{AutomapEngine.Verify(bytes);int value;return settings.Values!=null&&settings.Values.TryGetValue(AutomapBackground.Key,out value)?value:AutomapBackground.Read(bytes);}set{AutomapEngine.Verify(bytes);AutomapBackground.Read(bytes);Bin.Require(value>=0&&value<256,"Choose a palette index 0..255.");if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==AutomapBackground.Read(bytes))settings.Values.Remove(AutomapBackground.Key);else settings.Values[AutomapBackground.Key]=value;}}
  [Category("Overlay"),DisplayName("Transparent gameplay overlay"),RefreshProperties(RefreshProperties.All),Description("Draw map lines/arrows over the native world instead of clearing the background. Use the map button to toggle it, or choose Always visible below; movement, firing and weapon cycling remain available. Map lines cover weapon graphics while the status bar stays above the map. Additional native ROM space is shown in the allocation meter. Map zoom shortcuts are disabled in this mode. Map lines are opaque; the background is transparent.")]
  public bool Overlay {get{return AutomapOverlay.Get(settings,bytes)!=0;}set{AutomapOverlay.Set(settings,bytes,value);}}
  [Category("Overlay"),DisplayName("Always visible"),RefreshProperties(RefreshProperties.All),Description("Keep the transparent automap visible throughout gameplay without pressing the map button. Enables the transparent gameplay overlay. Turning this off returns to the map-button toggle. Shares the overlay dispatcher and weapon draw lists; native ROM usage is shown in the allocation meter.")]
  public bool AlwaysOverlay {get{return AutomapOverlay.Get(settings,bytes)==2;}set{AutomapOverlay.SetAlways(settings,bytes,value);}}
  [Category("Overlay"),DisplayName("Cycle overlay / full map / game"),RefreshProperties(RefreshProperties.All),Description("Each fresh map-button press selects transparent map, regular full map, then gameplay. The transparent view allows ordinary weapon controls; the full map retains native map zoom shortcuts. Enables the overlay and disables Always visible. Uses a 176-byte input dispatcher plus the overlay weapon draw lists, counted in native ROM allocation.")]
  public bool CycleModes {get{return AutomapOverlay.Get(settings,bytes)==3;}set{AutomapOverlay.SetCycle(settings,bytes,value);}}
  [Category("Orientation"),DisplayName("Rotate with player"),Description("When off, uses a fixed native view angle of zero for the map transform. Object arrows retain their own world headings.")]
  public bool Rotate {get{return Get(5)!=0;}set{Set(5,value?1:0);}}
  [Category("Sectors"),DisplayName("Floor drawing mode"),Description("Precise checks edge pixels against the native map geometry. Fast skips edge cleanup for quicker redraws, with occasional one-pixel seams. Both modes only fill mapped areas; a computer area map reveals the remaining areas. Turn off Show sector floor colors for the original lines-only map.")]
  public AutomapFloorDrawingMode FloorDrawingMode {get{int value;if(settings.Values!=null&&settings.Values.TryGetValue(AutomapSectorSettings.ModeKey,out value))return (AutomapFloorDrawingMode)value;var owned=AutomapSectorAllocation.Find(bytes);return owned!=null&&owned.FastFloors?AutomapFloorDrawingMode.Fast:AutomapFloorDrawingMode.Precise;}set{Bin.Require(value==AutomapFloorDrawingMode.Precise||value==AutomapFloorDrawingMode.Fast,"Choose a supported floor drawing mode.");if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();var owned=AutomapSectorAllocation.Find(bytes);int baseline=owned!=null&&owned.FastFloors?1:0;if((int)value==baseline)settings.Values.Remove(AutomapSectorSettings.ModeKey);else settings.Values[AutomapSectorSettings.ModeKey]=(int)value;}}
  [Category("Sectors"),DisplayName("Show sector floor colors"),Description("Fill mapped BSP areas using their live floor palette colors; a computer area map reveals the remaining floors. Uses about 8 KB of native ROM code and reuses existing map geometry. Enabled older sector-color builds are upgraded automatically when rebuilt. Undiscovered branches and empty cleanup rows are skipped; fully revealed detailed maps can still render slowly. Floor colors are opaque, including over the gameplay overlay.")]
  public bool SectorColors {get{int value;return settings.Values!=null&&settings.Values.TryGetValue(AutomapSectorSettings.Key,out value)?value!=0:sectorBaseline;}set{if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==sectorBaseline)settings.Values.Remove(AutomapSectorSettings.Key);else settings.Values[AutomapSectorSettings.Key]=value?1:0;}}
 }
}



