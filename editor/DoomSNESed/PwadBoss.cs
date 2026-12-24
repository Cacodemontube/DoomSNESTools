using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // DoomFX rlmobjects2.a hardcodes two Barons, sector 30 and height -136.
    // A PWAD's tag 666 may identify several floors with different neighbours.
    // Reuse the game's floor tasks, the death counter and its return path.
    internal static class PwadBoss {
        const int Baron=0x1193,Cyber=0x1163,Hook=0x11a5,Header=16;
        const int FinishDeath=0x9174,Lower=0xdc8b,Resume=0x91b9;
        const int MaxTasks=48;
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTBOS01");
        static readonly byte[] Original={0x3e,0x62,8,0x80,1,0x3e,0xaa,0xbd,0xa6,0x1e,0xf5,0x78,0xff,
            0x3e,0xa7,0xbf,0xa7,0x32,0x3e,0xac,0xbc,0xfc,0x74,0x91,0x3e,0xa8,0xbe,0xff,0x8b,0xdc,1};
        static readonly byte[] Save={0x3e,0xaa,0xbd,0x3e,0xa7,0xbf,0x3e,0xac,0xbc,0x3e,0xa8,0xbe};
        internal static int MapTag(WadFile wad){
            var data=wad.Map("E1M8");
            if(!data.ContainsKey("SECTORS")||!data.ContainsKey("LINEDEFS")||!data.ContainsKey("SIDEDEFS"))return 0;
            byte[] sectors=data["SECTORS"],lines=data["LINEDEFS"];
            if(sectors.Length%26!=0||lines.Length%14!=0)return 0;
            if(!Enumerable.Range(0,sectors.Length/26).Any(i=>Bin.U16(sectors,i*26+24)==666))return 0;
            // Use the same live sector set as the PWAD importer. A deleted
            // room with a smaller tag must not shift the Barons' trigger.
            byte[] sides=data["SIDEDEFS"];
            if(sides.Length%30!=0)return 0;
            var detached=PwadCompatibility.DetachedSectors("E1M8",sectors,lines,sides,null);
            return ConversionOptimizer.Tags(sectors,lines,true,new List<string>(),detached)[666];
        }
        static int Identity(int slot){return slot<0?0:((slot%9+1)<<8)+(slot/9+1);}
        internal static bool MatchesCallback(byte[] image,int offset,byte[] native){
            if(Bin.Matches(image,offset,native))return true;
            if((offset!=Baron&&offset!=Cyber)||!CampaignStorage.Routed(image))return false;
            // A moved boss map changes just the verified EMNUM immediate.
            int id=Bin.U16(image,offset+4);
            if(id!=0&&!Enumerable.Range(0,27).Any(i=>Identity(i)==id))return false;
            var expected=(byte[])native.Clone();Bin.W16(expected,4,id);
            return Bin.Matches(image,offset,expected);
        }
        sealed class Gate {
            public int Slot,Trigger;
            public int[] Counts;
            public readonly SortedDictionary<int,int> Floors=new SortedDictionary<int,int>();
            public static Gate For(Map map,int tag){
                var g=new Gate{Slot=map.Slot,Trigger=tag,Counts=new int[3]};
                for(int i=0;i<3;i++)g.Counts[i]=map.Things.Count(t=>t.Type==12&&(t.Flags&(1<<i))!=0);
                for(int i=0;i<map.Sectors.Count;i++){
                    var sector=map.Sectors[i];
                    if(sector.Tag!=tag)continue;
                    int lowest=map.Faces.Where(f=>!f.Solid&&f.Near==i)
                        .Select(f=>map.Sectors[f.Far].Floor).DefaultIfEmpty(sector.Floor).Min();
                    if(lowest<sector.Floor)g.Floors.Add(i,lowest);
                }
                return g;
            }
            public int Size{get{return Header+89+16*Floors.Count;}}
        }
        static void Native(AutomapSectorPolygonCode.Code c,int address){
            c.Word(0,address);c.Emit(0xa8,0,0x3d,0x98,1);
        }
        static byte[] Bridge(int start){
            var c=new AutomapSectorPolygonCode.Code(0x8000+Hook);
            c.Emit(Save);
            foreach(int offset in new[]{0,48}){
                c.Word(0,start+Header+offset);
                c.Emit(0xa8,(byte)(0x40+(start>>16)),0x3d,0x98,1);
            }
            c.Emit(1,1,1);
            return c.Bytes.ToArray();
        }
        static byte[] Build(int start,Gate g){
            var ram=EngineRamLayout.Retail;
            var c=new AutomapSectorPolygonCode.Code((start+Header)&65535);
            // rlobjects.a maps difficulty 0/1, 2 and 3/4 to three spawn masks.
            c.Emit(ram.WordInstruction(false,0,"SkillLevel"));c.Emit(0x3e,0x62);
            c.If(7,"easy");c.If(9,"middle");
            c.Emit(0xa1,(byte)g.Counts[2]);c.Jump("compare");
            c.Mark("easy");c.Emit(0xa1,(byte)g.Counts[0]);c.Jump("compare");
            c.Mark("middle");c.Emit(0xa1,(byte)g.Counts[1]);
            c.Mark("compare");c.Emit(ram.WordInstruction(false,0,"BaronOfHellCount"));
            c.Emit(0x9e,0x61);c.If(8,"done");c.WordLabel(4,"floor0");
            // r4 holds the next instruction address through _RLAddPlatformFloor.
            // Keep r13 (object count) and r14 (animation pointer) intact.
            Bin.Require(c.Bytes.Count==48,"Unexpected Baron task return offset.");
            c.Emit(ram.WordInstruction(false,0,"RLNumTasks"));
            c.Emit(0xa1,MaxTasks-1,0x61);c.If(6,"done");
            c.Emit(0x28,0xb4,0x98,1);
            c.Mark("start");c.Emit(0x3d,0xaa,0xbd,0xa7,0x32);c.Word(12,Resume);
            Native(c,Lower);
            c.Mark("done");Native(c,FinishDeath);
            int i=0;
            foreach(var pair in g.Floors){
                c.Mark("floor"+i);i++;
                c.WordLabel(4,i==g.Floors.Count?"done":"floor"+i);
                c.Word(6,pair.Key);c.Word(5,pair.Value);c.Jump("start");
            }
            c.Finish();
            var data=new byte[g.Size];
            Tag.CopyTo(data,0);Bin.W16(data,8,data.Length);
            data[10]=(byte)g.Slot;data[11]=(byte)g.Trigger;
            for(i=0;i<3;i++)data[12+i]=(byte)g.Counts[i];
            data[15]=(byte)g.Floors.Count;
            c.Bytes.CopyTo(data,Header);
            int p=Header+c.Bytes.Count;
            foreach(var pair in g.Floors){
                data[p++]=(byte)pair.Key;Bin.W16(data,p,pair.Value);p+=2;
            }
            Bin.Require(p==data.Length,"Unexpected Baron task program length.");
            return data;
        }
        static bool Room(int start,int length){
            return start>=0x80000&&start+length<=0x200000&&
                (start&65535)+length<=65536;
        }
        // Only accept an allocation referenced by both native jumps.
        // Recreate and compare its entire code before protecting or reusing it.
        internal static Section Linked(byte[] bytes){
            if(!Bin.Matches(bytes,Hook,Save))return null;
            int start=((bytes[Hook+16]-0x40)<<16)+Bin.U16(bytes,Hook+13)-Header;
            const string damaged="The PWAD boss floor program is damaged. Reopen the shared project.";
            Bin.Require(Room(start,Header)&&Bin.Matches(bytes,start,Tag)&&Bin.Matches(bytes,Hook,Bridge(start)),damaged);
            int size=Bin.U16(bytes,start+8),count=bytes[start+15];
            var g=new Gate{Slot=bytes[start+10],Trigger=bytes[start+11],
                Counts=new[]{(int)bytes[start+12],bytes[start+13],bytes[start+14]}};
            Bin.Require(count>0&&count<MaxTasks&&g.Slot<27&&g.Trigger>0&&
                Bin.U16(bytes,Baron+4)==Identity(g.Slot)&&Room(start,size)&&size>=Header+3*count,damaged);
            for(int p=start+size-3*count;p<start+size;p+=3){
                int sector=bytes[p];
                Bin.Require(sector<205&&!g.Floors.ContainsKey(sector),damaged);
                g.Floors.Add(sector,Bin.S16(bytes,p+1));
            }
            Bin.Require(g.Size==size&&Bin.Matches(bytes,start,Build(start,g)),damaged);
            return new Section{Start=start,Size=size};
        }
        // A map-specific death trigger is separate from renderer fixes. A
        // successful dry run can still need one, even with drawing unchanged.
        internal static string Changes(byte[] before,byte[] after){
            var changes=new List<string>();
            if(!before.Skip(Hook).Take(Original.Length).SequenceEqual(after.Skip(Hook).Take(Original.Length)))
                changes.Add(Linked(after)!=null?
                    "E1M8 requires a Baron death routine to lower the tagged floors.":
                    "The replacement maps require removing the previous Baron floor routine.");
            if(Bin.U16(before,Baron+4)!=Bin.U16(after,Baron+4))
                changes.Add("The Baron trigger must follow the new level assignment or be disabled to avoid lowering the wrong floor.");
            if(Bin.U16(before,Cyber+4)!=Bin.U16(after,Cyber+4))
                changes.Add("The Cyberdemon exit check must follow the new level assignment.");
            return changes.Count==0?null:string.Join(" ",changes);
        }
        static void SetMap(Rom rom,byte[] image,int offset,int slot){
            int id=Identity(slot);
            if(Bin.U16(image,offset+4)==id)return;
            Bin.Require(Bin.Matches(image,offset,new byte[]{0x3d,0xa0,0x3d,0xf1})&&
                image[offset+6]==0x61&&image[offset+7]==8,"Different native boss level check. Reopen the original ROM.");
            Bin.W16(image,offset+4,id);rom.Budget.EnginePatched+=2;
        }
        internal static void Apply(Rom rom,byte[] image,List<Section> free){
            var project=rom.Project;
            var old=Linked(rom.Bytes);
            if(project.Placement==null&&old==null)return;
            var active=CampaignStorage.Playable(project).ToArray();
            Map gateMap;
            int tag;
            if(project.Placement!=null){
                // The Cyberdemon's exit check follows the source map too.
                var cyber=active.FirstOrDefault(m=>m.SourceMarker=="E2M8");
                if(cyber!=null||active.Any(m=>m.Slot==16&&m.Things.Any(t=>t.Type==13)))
                    SetMap(rom,image,Cyber,cyber==null?-1:cyber.Slot);
                gateMap=active.FirstOrDefault(m=>m.SourceMarker=="E1M8");
                tag=project.Placement.BaronTag;
            }else{
                gateMap=active.FirstOrDefault(m=>m.Slot==rom.Bytes[old.Start+10]);
                tag=rom.Bytes[old.Start+11];
                if(gateMap==null)return;
            }
            Gate gate=gateMap==null||tag==0?null:Gate.For(gateMap,tag);
            if(gate==null||gate.Floors.Count==0||gate.Counts.Max()==0){
                // A custom map without this special must never lower an
                // unrelated sector 30 or reference a nonexistent sector.
                if(old!=null)Original.CopyTo(image,Hook);
                if(old!=null||active.Any(m=>m.Slot==7&&m.Things.Any(t=>t.Type==12)))
                    SetMap(rom,image,Baron,-1);
                if(gate!=null)rom.Budget.MapReport+="Check the Baron trigger. No matching lowering floors or Barons remain.\r\n";
                return;
            }
            Bin.Require(gate.Floors.Count<MaxTasks,"The E1M8 Baron trigger needs more moving floors than the native task list can run. Combine matching tagged sectors.");
            Bin.Require(old!=null||Bin.Matches(image,Hook,Original),"The native Baron death action has changed. Check the original ROM.");
            Bin.Require(Bin.Matches(image,FinishDeath-0x8000,new byte[]{0xfb,0x5e,0x90,0xa0,0x5f,0x3f,0xdf})&&
                Bin.Matches(image,Lower-0x8000,new byte[]{0xb6,0x3f,0x8e,0xf9,0x80,0x30,0x29,0x50}),
                "This game has a different boss or platform handler.");
            SetMap(rom,image,Baron,gate.Slot);
            int start;
            if(old!=null&&old.Size>=gate.Size)start=old.Start;
            else{
                var area=free.Where(s=>s.Size>=gate.Size&&Room(s.Start,gate.Size))
                    .OrderBy(s=>s.Size).ThenBy(s=>s.Start).FirstOrDefault();
                Bin.Require(area!=null,"The E1M8 Baron floors need "+gate.Size+" contiguous bytes in the original map banks. Free map or asset space.");
                start=area.Start;
                Bin.Require(free.Count(s=>s.Start<start+gate.Size&&start<s.Start+s.Size)==1&&
                    Enumerable.Range(start,gate.Size).All(i=>image[i]==255),"The PWAD boss floor program overlaps live map data.");
                area.Start+=gate.Size;area.Size-=gate.Size;
                rom.Budget.Maps+=gate.Size;
            }
            Build(start,gate).CopyTo(image,start);
            Bridge(start).CopyTo(image,Hook);
            if(old==null)rom.Budget.EnginePatched+=Original.Length;
            Bin.Require(Linked(image).Start==start,"Could not verify the native boss floor program.");
            rom.Budget.MapReport+=MapNames.Slot(gate.Slot)+" Baron trigger   "+string.Join(" / ",gate.Counts)+
                " on the three spawn masks. Lower "+gate.Floors.Count+" floors on the last kill. "+gate.Size+" bytes.\r\n";
        }
    }
}
