using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  int audioMapLoadGeneration,wadLoadGeneration;bool wadLoading;
  sealed class AudioMapInfo {internal Rom Source;internal readonly EngineRomCache Preview=new EngineRomCache();}
  static AudioMapInfo ReadAudioMapInfo(string path,string resources){
   var info=new AudioMapInfo();
   if(File.Exists(path))info.Source=info.Preview.Get(path,resources);
   return info;
  }
  void BindAudioMapInfo(AudioMapInfo info){
   previewSource.AdoptIfEmpty(info.Preview);
   musicBase=info.Source;
   RefreshCampaignMusic(true);
   musicMaps.Enabled=true;
   if(engineMetadataReady!=null)engineMetadataReady(info.Source);
  }
  async Task RefreshAudioMapsAsync(){
   if(musicMaps==null)return;int generation=++audioMapLoadGeneration;string path=romPath.Text,data=resources;musicMaps.Enabled=false;
   try{
    var info=await Task.Run(()=>ReadAudioMapInfo(path,data));
    if(IsDisposed||generation!=audioMapLoadGeneration)return;
    BindAudioMapInfo(info);
   }catch(Exception ex){
    if(IsDisposed||generation!=audioMapLoadGeneration)return;
    musicBase=null;RefreshCampaignMusic(true);musicMaps.Enabled=true;
    report.Text="Cannot read ROM music. "+ex.Message;
   }
  }
  async Task LoadWadAsync(){
   string path=wadPath.Text;int generation=++wadLoadGeneration;wadLoading=true;mapDestinations=null;linearExits=false;reduceViewStrips=null;compactLayouts=null;compactExpandedGrids=false;ResetMapPlan();build.Enabled=analyze.Enabled=auto.Enabled=false;musicMaps.Enabled=false;wad=null;levels.Items.Clear();report.Text="Reading PWAD directory and level markers...";
   try{var source=string.IsNullOrWhiteSpace(path)?null:await Task.Run(()=>new WadFile(path));if(IsDisposed||generation!=wadLoadGeneration||wadPath.Text!=path)return;wad=source;levels.BeginUpdate();try{levels.Items.Clear();if(wad!=null)foreach(string level in wad.Levels)levels.Items.Add(level,wad.Levels.Count<=27||levels.Items.Count==0);}finally{levels.EndUpdate();}await RefreshAudioMapsAsync();if(!IsDisposed&&wad!=null)report.Text="Found "+wad.Levels.Count+" levels. Check maps or select an episode, then choose Simple optimization, Enhanced optimization or Manual settings.";}
   catch(Exception ex){if(IsDisposed||generation!=wadLoadGeneration)return;wad=null;levels.Items.Clear();report.Text=ex.Message;}finally{if(!IsDisposed&&generation==wadLoadGeneration){wadLoading=false;build.Enabled=analyze.Enabled=true;musicMaps.Enabled=true;RefreshMapPlan();}}
  }
 }
}
