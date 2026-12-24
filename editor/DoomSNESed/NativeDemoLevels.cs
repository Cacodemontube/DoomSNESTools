using System;
using System.Linq;

namespace DoomSNESed {
    // PWAD markers survive best-fit slot changes and sparse campaigns.
    // Once a ROM is written the physical slot is the durable identity.
    public sealed class NativeDemoLevel {
        public readonly int Slot;
        public readonly string Marker,Label;

        public NativeDemoLevel(int slot,string marker,string label){
            Slot=slot;Marker=marker;Label=label;
        }
        public override string ToString(){return Label;}
        public bool Matches(NativeDemoEntry entry){
            return !string.IsNullOrEmpty(entry.Marker)
                ? string.Equals(Marker,entry.Marker,StringComparison.OrdinalIgnoreCase)
                : entry.Slot==Slot&&Slot>=0;
        }
        public static string MapId(int slot){return "E"+(slot/9+1)+"M"+(slot%9+1);}
        public static NativeDemoLevel[] Available(Rom rom){
            return Available(rom.Project,XbandRoulette.Slots(rom));
        }
        internal static NativeDemoLevel[] Available(Project project,int[] slots=null){
            return (slots??CampaignStorage.Playable(project).Select(m=>m.Slot).ToArray()).Select(slot=>{
                var m=project.Maps.Single(x=>x.Slot==slot);
                string id=MapId(slot);
                string label=string.IsNullOrWhiteSpace(m.SourceMarker)?m.Name:m.SourceMarker;
                if(string.IsNullOrWhiteSpace(label))label=id;
                else if(!label.StartsWith(id,StringComparison.OrdinalIgnoreCase))label=id+"   "+label;
                return new NativeDemoLevel(slot,m.SourceMarker,label);
            }).ToArray();
        }
        internal static int Resolve(Rom rom,NativeDemoEntry entry,int index){
            var levels=Available(rom);
            var match=levels.FirstOrDefault(m=>m.Matches(entry));
            if(match==null&&string.IsNullOrEmpty(entry.Marker)&&entry.Slot==-1){
                int startup=NativeStartupFlow.Get(rom.Project.Engine??new EngineSettings(),rom.Bytes,2);
                match=startup==0?levels.FirstOrDefault():levels.FirstOrDefault(v=>v.Slot==startup);
            }
            string level=string.IsNullOrEmpty(entry.Marker)?(entry.Slot<0?"the starting map":MapId(entry.Slot)):entry.Marker;
            Bin.Require(match!=null,"Demo "+(index+1)+" needs "+level+". Enable that level or reassign or remove the recording in Engine > Screens and menus > Demo playback.");
            return match.Slot;
        }
        internal static NativeDemoProject Bind(Rom rom,NativeDemoProject project){
            if(project==null)return null;
            project.Validate();
            if(!project.UsesPlaylist()||project.Removed)return project;
            var bound=project.Clone();
            int number=0;
            foreach(var entry in bound.Entries()){
                entry.Slot=Resolve(rom,entry,number++);
                entry.Marker=null;
            }
            return bound;
        }
    }
}