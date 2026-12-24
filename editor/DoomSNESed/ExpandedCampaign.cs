using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // All 27 episode positions have real native table rows. Five are blank
    // on the USA cartridge and have no storage of their own. In a 4 MiB
    // conversion we can give them verified expansion blocks. Join adjacent
    // A ranges within a bank so more large maps can stay in the lower ROM.
    // The displaced A half then has zero capacity and must be relocated.
    internal static class ExpandedCampaign {
        internal static bool Uses(Project project){
            return project.Placement!=null&&project.Placement.JoinBanks;
        }
        internal static Section[] Geometry(Section[] original){
            var areas=original.Select(s=>new Section{Name=s.Name,Start=s.Start,Size=s.Size}).ToArray();
            foreach(var head in areas.OrderBy(s=>s.Start)){
                if(head.Size==0)continue;
                int end=head.Start+head.Size;
                var tail=areas.FirstOrDefault(s=>s.Size>0&&s.Start==end);
                if(tail==null||head.Start>>16!=(end+tail.Size-1)>>16)continue;
                head.Size+=tail.Size;
                tail.Size=0;
            }
            return areas;
        }
        internal static Section[] Geometry(Rom rom){
            Bin.Require(!rom.IsModified,"Joined map storage requires the original USA cartridge.");
            return Geometry(Enumerable.Range(0,27).Select(i=>rom.Sections.Single(s=>s.Name==MapNames.Slot(i)+"_A")).ToArray());
        }
        internal static List<int> Available(Rom rom,ExpandedLevelSpace expanded){
            return expanded!=null&&expanded.JoinBanks?Enumerable.Range(0,27).ToList():
                rom.Project.Maps.Select(m=>m.Slot).OrderBy(i=>i).ToList();
        }
        internal static void Assign(Rom rom,Map map,bool joined,bool pooled=false){
            int index=rom.Project.Maps.FindIndex(m=>m.Slot==map.Slot);
            if(index>=0)rom.Project.Maps[index]=map;
            else{
                Bin.Require((pooled||joined&&map.ExpandedGroups==3)&&CampaignStorage.Empty(rom.Bytes,map.Slot),
                    "Missing native storage for "+map.SourceMarker+". Optimize this batch again.");
                rom.Project.Maps.Add(map);
            }
        }
        // Recreate the ownership choices from a stock base. A project may
        // never choose arbitrary addresses or spend a joined tail twice.
        internal static void Validate(Rom rom,Project project){
            if(!Uses(project))return;
            Bin.Require(!rom.IsModified&&project.ForceFourMiB&&project.CampaignSlots!=null,
                "This campaign needs the original USA ROM and the 4 MiB Super FX setting.");
            var layout=Geometry(rom);
            var active=new HashSet<int>(project.CampaignSlots);
            foreach(var map in project.Maps){
                int physical=CampaignPlacement.Physical(project,map.Slot);
                bool blank=CampaignStorage.Empty(rom.Bytes,physical);
                if(!active.Contains(map.Slot)){
                    Bin.Require(!blank,"Unused expansion positions cannot own a map.");
                    continue;
                }
                Bin.Require(map.EditGeometry&&!map.NewRoom&&map.SpareDataSlot==0&&map.ExtraGeometrySlot==0&&
                    (!blank||map.ExpandedGroups==3)&&(layout[physical].Size>0||(map.ExpandedGroups&1)!=0),
                    "The expanded map allocation is incomplete at "+MapNames.Slot(map.Slot)+". Refit the selected batch.");
            }
        }
    }
}
