using System;using System.Collections.Generic;using System.IO;using System.Linq;
namespace DoomSNESed {
    // Store only map edits. Engine/assets/audio continue to come from the converter.
    public sealed class LevelEditSet {
        public string SourceSha256,WadSha256;public List<Map> Maps=new List<Map>();
        static string HashFile(string path){return BitConverter.ToString(Bin.Hash(File.ReadAllBytes(path)));}
        static Map Copy(Map map){return GeometryTools.CopyMap(map);}
        // JavaScriptSerializer can reorder public fields between calls,
        // especially after deserializing a large edited map. Comparing JSON
        // text used to flag changes to untouched, disabled campaign slots.
        static bool EqualRows<T>(List<T> a,List<T> b,Func<T,T,bool> equal){
            if(a.Count!=b.Count)return false;
            for(int i=0;i<a.Count;i++)if(!equal(a[i],b[i]))return false;
            return true;
        }
        static bool SameMap(Map a,Map b){
            return a.Slot==b.Slot&&a.Name==b.Name&&a.SourceMarker==b.SourceMarker&&
                a.ExpandedGroups==b.ExpandedGroups&&a.ExtendedProjection==b.ExtendedProjection&&a.SpareDataSlot==b.SpareDataSlot&&a.ExtraGeometrySlot==b.ExtraGeometrySlot&&
                a.NewRoom==b.NewRoom&&a.EditGeometry==b.EditGeometry&&a.OptimizeReject==b.OptimizeReject&&
                a.RoomWidth==b.RoomWidth&&a.RoomHeight==b.RoomHeight&&a.RoomTexture==b.RoomTexture&&
                EqualRows(a.Vertices,b.Vertices,(x,y)=>x.X==y.X&&x.Y==y.Y)&&
                EqualRows(a.Walls,b.Walls,(x,y)=>x.Start==y.Start&&x.End==y.End&&x.Flags==y.Flags&&
                    x.Angle==y.Angle&&x.Face==y.Face&&x.Type==y.Type&&x.Tag==y.Tag&&x.BackFace==y.BackFace&&
                    x.OffsetX==y.OffsetX&&x.OffsetY==y.OffsetY&&x.TextTrigger==y.TextTrigger&&
                    x.TextActivation==y.TextActivation&&x.SourceFloorAction==y.SourceFloorAction)&&
                EqualRows(a.Sectors,b.Sectors,(x,y)=>x.Type==y.Type&&x.Darkness==y.Darkness&&
                    x.NeighborDarkness==y.NeighborDarkness&&x.Floor==y.Floor&&x.Ceiling==y.Ceiling&&
                    x.FloorTexture==y.FloorTexture&&x.CeilingTexture==y.CeilingTexture&&x.Tag==y.Tag&&x.Motion==y.Motion)&&
                EqualRows(a.Things,b.Things,(x,y)=>x.Type==y.Type&&x.X==y.X&&x.Y==y.Y&&x.Angle==y.Angle&&x.Flags==y.Flags)&&
                EqualRows(a.Faces,b.Faces,(x,y)=>x.Offset==y.Offset&&x.Near==y.Near&&x.Far==y.Far&&
                    x.Upper==y.Upper&&x.Lower==y.Lower&&x.Solid==y.Solid);
        }
        string Key(Map map){return WadSha256==null?"slot:"+map.Slot:"wad:"+map.SourceMarker;}
        public void Validate(Rom rom,WadFile wad){
            Bin.Require(Maps!=null&&Maps.Count<=27&&Maps.All(m=>m!=null&&m.Slot>=0&&m.Slot<27&&(wad!=null||rom.Project.Maps.Any(p=>p.Slot==m.Slot))),"Invalid returned level list.");
            Bin.Require(Maps.Select(Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()==Maps.Count,"Duplicate returned level edits.");
            Bin.Require(rom.SourceHash==SourceSha256,"Saved level edits belong to a different ROM. Restore the original input or discard level edits first.");
            Bin.Require(WadSha256==(wad==null?null:wad.SourceHash)&&WadSha256==(wad==null?null:HashFile(wad.PathName)),"The PWAD changed after editing. Restore the original input or discard level edits first.");
            Bin.Require(wad==null||Maps.All(m=>wad.Levels.Contains(m.SourceMarker)),"Returned level edits reference a map outside this PWAD.");
        }
        public static LevelEditSet Capture(Rom before,Rom after,WadFile wad,LevelEditSet previous){
            Bin.Require(before.SourceHash==after.SourceHash,"The editor returned a project for a different ROM.");
            var value=new LevelEditSet{SourceSha256=before.SourceHash,WadSha256=wad==null?null:wad.SourceHash};
            if(previous!=null){previous.Validate(before,wad);value.Maps=previous.Maps.Select(Copy).ToList();}
            var slots=before.Project.CampaignSlots;
            foreach(var map in after.Project.Maps){
                var original=before.Project.Maps.Single(m=>m.Slot==map.Slot);
                if(SameMap(original,map))continue;
                Bin.Require(wad==null||slots!=null&&slots.Contains(map.Slot)&&!string.IsNullOrEmpty(original.SourceMarker),"Only campaign levels can be returned to this PWAD conversion. Edit a selected campaign level.");
                var copy=Copy(map);copy.SourceMarker=original.SourceMarker;
                string key=value.Key(copy);value.Maps.RemoveAll(m=>value.Key(m)==key);value.Maps.Add(copy);
            }
            return value;
        }
        public Map Apply(Map input){
            var saved=Maps.SingleOrDefault(m=>Key(m)==Key(input));if(saved==null)return input;
            var result=Copy(saved);result.Slot=input.Slot;return result;
        }
        public void ApplyRetail(Rom rom){
            Validate(rom,null);for(int i=0;i<rom.Project.Maps.Count;i++)rom.Project.Maps[i]=Apply(rom.Project.Maps[i]);
            if(Maps.Count>0){rom.Project.RetailAssets=false;rom.Project.PackedLevelAssets=true;}
        }
        public static LevelEditSet Clone(LevelEditSet value){if(value==null)return null;var json=ProjectJson.Create();return json.Deserialize<LevelEditSet>(json.Serialize(value));}
    }
}
