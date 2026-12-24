using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // rage.a uses a 27-byte NextLevelI table for normal exits. Secret
    // switches dispatch to M9 via two CPY operands and an E3 fallback.
    internal static class CampaignRoute {
        const int NextTable=0x1ffbc6,Dispatch=0x1ffb29;
        static readonly byte[] code={0x8d,0xf0,6,0xa9,8,0xc0,2,0xf0,8,0xa9,17,0xc0,11,0xf0,2,0xa9,26};
        internal static Dictionary<int,int> Branches(int[] slots,IEnumerable<int> secretMaps,bool linear){
            var links=new Dictionary<int,int>();
            if(linear)return links;
            foreach(int from in secretMaps.OrderBy(i=>i)){
                int secret=from/9*9+8;
                if(from!=secret&&slots.Contains(secret)&&!links.ContainsValue(secret))links.Add(from,secret);
            }
            return links;
        }
        internal static Dictionary<int,int> Next(int[] slots,Dictionary<int,int> links){
            var next=new Dictionary<int,int>();
            var normal=slots.Where(slot=>!links.ContainsValue(slot)).ToArray();
            for(int i=0;i<normal.Length;i++)next.Add(normal[i],i+1==normal.Length?27:normal[i+1]);
            foreach(var pair in links)next[pair.Value]=next[pair.Key];
            return next;
        }
        internal static bool HasBoth(Map map){
            return map.Walls.Any(w=>w.Type==51)&&map.Walls.Any(w=>w.Type==11||w.Type==52);
        }
        static bool Known(byte[] data){
            for(int i=0;i<code.Length;i++){
                byte value=data[Dispatch+i];
                if(i==6||i==12){if(value>=27)return false;}
                else if(value!=code[i])return false;
            }
            return true;
        }
        static bool Matches(byte[] image,int[] slots,Dictionary<int,int> branches){
            if(!Known(image))return false;
            var expected=Next(slots,branches);
            if(expected.Any(p=>image[NextTable+p.Key]!=p.Value)||image[NextTable]!=expected[slots[0]])return false;
            foreach(var pair in branches){
                int level=pair.Key==slots[0]&&Bin.U16(image,NativeStartupFlow.StartMap)==0?0:pair.Key;
                int target=level==image[Dispatch+6]?8:level==image[Dispatch+12]?17:26;
                if(pair.Value!=target)return false;
            }
            return true;
        }
        internal static bool Recover(Rom rom){
            var maps=rom.Project.Maps.OrderBy(m=>m.Slot).ToArray();
            var slots=maps.Select(m=>m.Slot).ToArray();
            if(slots.Length==0||slots.Length>27)return false;
            if(slots[0]!=0&&(rom.Far(0x32a8,0)!=rom.Far(0x32a8,slots[0])||rom.Far(0x3566,0)!=rom.Far(0x3566,slots[0])))return false;
            var branches=Branches(slots,maps.Where(HasBoth).Select(m=>m.Slot),false);
            if(branches.Count==0||!Matches(rom.Bytes,slots,branches))return false;
            rom.Project.CampaignSlots=slots;
            return true;
        }
        // Older shared projects flattened action 51 to 11. Only restore
        // an exact oriented source line that is still a normal exit switch.
        internal static void RecoverSwitches(Map map,WadFile input){
            var lumps=input.Map(map.SourceMarker);
            var vertices=lumps["VERTEXES"];var lines=lumps["LINEDEFS"];
            for(int i=0;i+14<=lines.Length;i+=14){
                if(Bin.U16(lines,i+6)!=51)continue;
                int a=Bin.U16(lines,i)*4,z=Bin.U16(lines,i+2)*4;
                if(a+4>vertices.Length||z+4>vertices.Length)continue;
                foreach(var wall in map.Walls.Where(w=>w.Type==11)){
                    var u=map.Vertices[wall.Start];var v=map.Vertices[wall.End];
                    if(u.X==Bin.S16(vertices,a)&&u.Y==Bin.S16(vertices,a+2)&&v.X==Bin.S16(vertices,z)&&v.Y==Bin.S16(vertices,z+2))
                        wall.Type=51;
                }
            }
        }
        static void UseNormalExit(byte[] image,int slot){
            int p=Rom.TableBank+0x32a8+slot*4;
            int lines=ExpandedLevelSpace.Bank(image[p+2])|Bin.U16(image,Rom.TableBank+0x33ec+2*slot);
            int count=Bin.U16(image,Rom.TableBank+0x3422+2*slot);
            Bin.Require(count<=1118&&lines+12*count<=image.Length,"Invalid map line table for secret exits.");
            // Native S1 switch 11 and 51 share the same record structure.
            for(int i=0;i<count;i++)if(image[lines+12*i+10]==51)image[lines+12*i+10]=11;
        }
        internal static void Apply(Rom rom,byte[] image){
            var p=rom.Project;
            var slots=p.CampaignSlots;
            var maps=CampaignStorage.Playable(p).ToArray();
            var switches=maps.Where(m=>m.Walls.Any(w=>w.Type==51)).ToArray();
            var branches=Branches(slots,switches.Where(HasBoth).Select(m=>m.Slot),p.Placement!=null&&p.Placement.LinearExits);
            bool relocated=p.Placement!=null;
            bool routed=relocated||branches.Count!=0&&CampaignStorage.Routed(rom.Bytes)&&Matches(rom.Bytes,slots,branches);
            WadConverter.ApplyCampaign(image,slots);
            if(!routed)return;
            // Keep the duplicate pointer for older readers. New Game and the
            // XBAND selector can start the actual slot, including a sparse
            // episode. Preserve an explicit startup choice from Engine.
            if(relocated&&slots[0]!=0&&Bin.U16(image,NativeStartupFlow.StartMap)==0){
                NativeStartupFlow.Validate(image);
                Bin.W16(image,NativeStartupFlow.StartMap,slots[0]);
                rom.Budget.EnginePatched++;
            }
            foreach(var map in switches.Where(m=>!branches.ContainsKey(m.Slot))){
                UseNormalExit(image,map.Slot);
                rom.Budget.MapReport+=MapNames.Slot(map.Slot)+" uses a normal exit in this selection.\r\n";
            }
            var next=Next(slots,branches);
            if(branches.Count>0){
                Bin.Require(Known(image),"The secret exit code differs in this ROM. Choose sequential M9 play in Arrange maps.");
                foreach(var pair in branches){
                    if(pair.Value!=26)image[Dispatch+(pair.Value==8?6:12)]=(byte)(pair.Key==slots[0]&&Bin.U16(image,NativeStartupFlow.StartMap)==0?0:pair.Key);
                    rom.Budget.MapReport+="Secret exit  "+MapNames.Slot(pair.Key)+" -> "+MapNames.Slot(pair.Value)+
                        " -> "+(next[pair.Key]==27?"ending":MapNames.Slot(next[pair.Key]))+"\r\n";
                }
                foreach(var pair in next)image[NextTable+pair.Key]=(byte)pair.Value;
                image[NextTable]=(byte)next[slots[0]];
            }
            rom.Budget.MapReport+="Normal route  "+string.Join(" -> ",slots.Where(s=>!branches.ContainsValue(s)).Select(MapNames.Slot))+
                " -> episode 3 ending\r\n";
            WadConverter.Checksum(image);
        }
    }
}
