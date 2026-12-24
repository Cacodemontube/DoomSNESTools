using System;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
    public enum MusicScene {E1M1,E1M2,E1M3,E1M4,E1M5,E1M6,E1M7,E1M8,E1M9,E2M1,E2M2,E2M3,E2M4,E2M5,E2M6,E2M7,E2M8,E2M9,E3M1,E3M2,E3M3,E3M4,E3M5,E3M6,E3M7,E3M8,E3M9,Title,Intermission,CompanyLogo}
    public static class MusicRoutes {
        public static readonly MusicScene[] RetailScenes=Enumerable.Range(0,30).Where(i=>!new[]{5,10,13,15,22}.Contains(i)).Select(i=>(MusicScene)i).ToArray();
        public static string Key(int scene){return "music.route."+scene;}
        public static bool Resolve(string key,out int scene){scene=-1;return key!=null&&key.StartsWith("music.route.")&&int.TryParse(key.Substring(12),out scene)&&scene>=0&&scene<30;}
        public static bool Any(EngineSettings settings){return settings!=null&&settings.Values!=null&&settings.Values.Keys.Any(k=>k.StartsWith("music.route."));}
        public static bool Available(Rom rom,int scene){return scene==29?MusicTargets.Available(rom.Bytes,MusicTargets.CompanyLogo):scene==27||scene==28||CampaignStorage.Playable(rom.Project).Any(m=>m.Slot==scene);}
        static int Address(byte[] rom,int scene){return RomLayout.At(rom,scene==27?MusicTargets.TitleOperand:scene==28?MusicTargets.IntermissionOperand:scene==29?MusicTargets.CompanyLogoOperand:AudioRom.SongTable+scene*2);}
        public static int Read(byte[] rom,int scene){return MusicTargets.Read(rom,scene==27?MusicTargets.Title:scene==28?MusicTargets.Intermission:scene==29?MusicTargets.CompanyLogo:((MusicScene)scene).ToString());}
        public static void Apply(Rom rom,byte[] target){
            if(!Any(rom.Project.Engine))return;var source=Enumerable.Range(0,30).Select(i=>i==29&&!MusicTargets.Available(target,MusicTargets.CompanyLogo)?0:Read(target,i)).ToArray();
            foreach(var change in rom.Project.Engine.Values){int scene;if(!Resolve(change.Key,out scene))continue;Bin.Require(change.Value>=0&&change.Value<30&&Available(rom,scene)&&Available(rom,change.Value),"Choose a music scene present in this ROM.");int song=source[change.Value];Bin.Require((song>>8)<48&&(song&255)<19,"Invalid routed music module/song.");int p=Address(target,scene);for(int i=0;i<2;i++)if(target[p+i]!=(byte)(song>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,p,song);}
            // Keep the entry alias synchronized even when only a route
            // changed, after imports have assigned their final song words.
            int[] slots=rom.Project.CampaignSlots;
            if(slots!=null&&slots.Length>0&&slots[0]!=0&&rom.Project.Engine.Values.ContainsKey(Key(slots[0]))){
                int entry=Address(target,0),first=Address(target,slots[0]);
                for(int i=0;i<2;i++)if(target[entry+i]!=target[first+i]){
                    target[entry+i]=target[first+i];rom.Budget.EnginePatched++;
                }
            }
        }
    }
    public sealed class MusicSceneConverter:EnumConverter {
        public MusicSceneConverter():base(typeof(MusicScene)){}
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var properties=context==null?null:context.Instance as MusicRouteProperties;return new StandardValuesCollection(properties==null?MusicRoutes.RetailScenes:properties.Scenes);}
    }
    public sealed class MusicRouteProperties {
        public readonly Rom Rom;readonly EngineSettings settings;readonly int scene;
        internal readonly MusicScene[] Scenes;
        public MusicRouteProperties(Rom rom,EngineSettings settings,int scene):this(rom,settings,scene,
            Enum.GetValues(typeof(MusicScene)).Cast<MusicScene>().Where(s=>MusicRoutes.Available(rom,(int)s)).ToArray()){}
        internal MusicRouteProperties(Rom rom,EngineSettings settings,int scene,MusicScene[] scenes){
            Rom=rom;this.settings=settings;this.scene=scene;Scenes=scenes;
            Bin.Require(Scenes.Contains((MusicScene)scene),"Choose a music slot included in this campaign.");
        }
        [Category("Music order"),DisplayName("Use track assigned to"),TypeConverter(typeof(MusicSceneConverter)),Description("Copies the chosen scene's assigned score after music imports. Swaps/cycles are simultaneous. Uses the destination slots shown in Music after map placement. Choosing this same scene restores its own track.")]
        public MusicScene Track{get{int value;return (MusicScene)(settings.Values.TryGetValue(MusicRoutes.Key(scene),out value)?value:scene);}set{int id=(int)value;Bin.Require(id>=0&&id<30&&Scenes.Contains(value),"Choose an existing music scene.");if(id==scene)settings.Values.Remove(MusicRoutes.Key(scene));else settings.Values[MusicRoutes.Key(scene)]=id;}}
        [Category("Base ROM"),DisplayName("Original module / song")]
        public string Original{get{int value=MusicRoutes.Read(Rom.Bytes,scene);return (value>>8)+" / "+(value&255);}}
    }
}
