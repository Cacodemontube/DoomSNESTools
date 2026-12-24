using System;using System.Linq;using System.ComponentModel;
namespace DoomSNESed {
 public static class NativeStartupFlow {
  public const int LegalShow=0x1ff5d5,TitleCall=0x1ffab3,StartMap=0x1ffaba;
  public static readonly string[] Keys={"startup.showCopyright","startup.showTitle","startup.map"};
  static readonly byte[] LegalCall={0x22,0x82,0xff,0x52},Title={0x22,0x57,0xef,0x5f},Skip={0xea,0xea,0xea,0xea};
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  public static void Validate(byte[] bytes){bytes=NativeDemoAllocation.UnwrapActive(NativeSystemInfoAllocation.View(bytes));Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Startup flow requires a supported retail-layout ROM.");Bin.Require(Bin.Matches(bytes,LegalShow-4,new byte[]{0x22,0xb5,0xff,0x5e})&&Bin.Matches(bytes,LegalShow+4,new byte[]{0x22,0x6d,0xfd,0x4e,0x5c,0xd4,0xff,0x52}),"Copyright display/audio-initialization context differs.");Bin.Require(Bin.Matches(bytes,LegalShow,LegalCall)||Bin.Matches(bytes,LegalShow,Skip),"Unknown copyright display call.");Bin.Require(Bin.Matches(bytes,TitleCall-4,new byte[]{0x22,0x90,0x7f,0x40})&&(Bin.Matches(bytes,TitleCall+4,new byte[]{0xc2,0x20,0xa9})||NewGamePrompt.Matches(bytes))&&(Bin.Matches(bytes,StartMap+2,TitleMenuPanel.NativeStore)||OwnedLevelEntry(bytes)),"Native title/new-game entry differs.");Bin.Require(Bin.Matches(bytes,TitleCall,Title)||Bin.Matches(bytes,TitleCall,Skip),"Unknown title display call.");Bin.Require(Bin.U16(bytes,StartMap)<27,"Native starting map is outside the campaign table.");}
  static bool OwnedLevelEntry(byte[] bytes){var menu=TitleMenuAllocation.Find(bytes);return menu!=null&&menu.Maps!=0;}
  static int Check(int field,int value){Bin.Require(field>=0&&field<3&&value>=0&&value<=(field==2?26:1),"Choose an on/off startup setting or a native map slot between 0 and 26.");return value;}
  public static int Get(EngineSettings settings,byte[] bytes,int field){bytes=NativeSystemInfoAllocation.View(bytes);Validate(bytes);Check(field,0);int value;if(settings.Values!=null&&settings.Values.TryGetValue(Keys[field],out value))return Check(field,value);return field==2?Bin.U16(bytes,StartMap):Bin.Matches(bytes,field==0?LegalShow:TitleCall,field==0?LegalCall:Title)?1:0;}
  public static void Set(EngineSettings settings,byte[] bytes,int field,int value){Check(field,value);int original=Get(new EngineSettings(),bytes,field);if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)settings.Values.Remove(Keys[field]);else settings.Values[Keys[field]]=value;if(field==1&&value==0){NativeDemoOptions.DisableForTitle(settings,bytes);TitleMenuSettings.Set(settings,bytes,false);XbandRoulette.Set(settings,bytes,false);}}
  public static void Apply(Rom rom,byte[] target){
   var settings=rom.Project.Engine;
   if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;
   Validate(rom.Bytes);Validate(target);
   int map=Get(settings,rom.Bytes,2);
   // A customized New Game menu resolves a stale starting slot
   // against the final campaign immediately after this startup pass.
   Bin.Require(map==0||XbandRoulette.Slots(rom).Contains(map)||NewGameChoices.Custom(settings,rom.Bytes),
       "Startup map slot "+map+" is disabled. Enable that map or choose an enabled starting map.");
   Action<int,byte[]> write=(p,b)=>{
    for(int i=0;i<b.Length;i++){
     if(target[p+i]!=b[i])rom.Budget.EnginePatched++;
     target[p+i]=b[i];
    }
   };
   for(int f=0;f<3;f++){
    if(!settings.Values.ContainsKey(Keys[f]))continue;
    int value=Get(settings,rom.Bytes,f);
    if(f==2)write(StartMap,new[]{(byte)value,(byte)0});
    else write(f==0?LegalShow:TitleCall,value==0?Skip:f==0?LegalCall:Title);
   }
   Validate(target);
  }
 }
 public sealed class NativeStartupFlowProperties {
  readonly EngineSettings settings;readonly Rom rom;public NativeStartupFlowProperties(EngineSettings s,Rom source){settings=s;rom=source;NativeStartupFlow.Validate(source.Bytes);}
  [Category("Startup screens"),DisplayName("Show copyright screen"),Description("Show the native red copyright text. Turning it off suppresses its display while retaining its audio and hardware initialization. Copyright content remains editable in its own tab. Uses existing ROM bytes.")]public bool Copyright{get{return NativeStartupFlow.Get(settings,rom.Bytes,0)!=0;}set{NativeStartupFlow.Set(settings,rom.Bytes,0,value?1:0);}}
  [Category("Startup screens"),DisplayName("Show title screen"),Description("Turning this off enters a new game after the enabled intro screens. Disables automatic title demos, the title menu and XBAND level selection. Native gameplay startup and starting inventory are retained. Uses existing ROM bytes.")]public bool Title{get{return NativeStartupFlow.Get(settings,rom.Bytes,1)!=0;}set{NativeStartupFlow.Set(settings,rom.Bytes,1,value?1:0);}}
  // The USA table contains 22 maps in 27 positions. Let the grid list
  // actual slots, including the final episode and sparse PWAD campaigns.
  internal int[] Choices(){
   var slots=XbandRoulette.Slots(rom);
   return slots.Length>0&&slots[0]!=0&&rom.Project.Placement==null&&Bin.U16(rom.Bytes,NativeStartupFlow.StartMap)==0?
       new[]{0}.Concat(slots.Skip(1)).ToArray():slots;
  }
  internal string Label(int slot){
   var slots=XbandRoulette.Slots(rom);
   int actual=slot==0&&slots.Length>0?slots[0]:slot;
   var level=rom.Project.Maps.FirstOrDefault(m=>m.Slot==actual);
   return level==null?"Unavailable map":level.Name;
  }
  [Category("Starting level"),DisplayName("Native map slot"),RefreshProperties(RefreshProperties.All),TypeConverter(typeof(StartupSlotConverter)),
   Description("Choose the level entered by New Game. Slot 0 starts the campaign. The final ROM must include the selected map. Applies with or without a visible title.")]
  public int Map{
   get{int map=NativeStartupFlow.Get(settings,rom.Bytes,2);return map==0&&rom.Project.Placement!=null?rom.Project.CampaignSlots[0]:map;}
   set{Bin.Require(Choices().Contains(value),"Choose a playable starting map.");NativeStartupFlow.Set(settings,rom.Bytes,2,value);}
  }
  [Category("Starting level"),DisplayName("Map name"),ReadOnly(true)]public string MapName{get{return Label(Map);}}
 }
}
