// GPL-3.0-or-later. Native mappings follow DoomFX ripdoom3.asm XREFTexture,
// XREFTexture2, WADTHINGSPRIORITY, TextureList and FLOORLIST.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
namespace DoomSNESed {
    public sealed class WadFile {
        public sealed class Lump {public string Name;public byte[] Data;}
        public readonly string PathName,SourceHash;public readonly List<Lump> Lumps=new List<Lump>();
        public readonly List<string> Levels=new List<string>();
        public readonly Dictionary<string,string> Titles;
        public WadFile(string path):this(File.ReadAllBytes(path),path){}
        public WadFile(byte[] b,string path){PathName=Path.GetFullPath(path);SourceHash=BitConverter.ToString(Bin.Hash(b));Bin.Require(b.Length>=12,"WAD header is truncated.");string magic=Encoding.ASCII.GetString(b,0,4);Bin.Require(magic=="IWAD"||magic=="PWAD","Choose a Doom IWAD or PWAD.");int count=BitConverter.ToInt32(b,4),directory=BitConverter.ToInt32(b,8);Bin.Require(count>=0&&count<=100000&&directory>=12&&(long)directory+count*16L<=b.Length,"Invalid WAD directory.");
            for(int i=0;i<count;i++){int p=directory+i*16,offset=BitConverter.ToInt32(b,p),length=BitConverter.ToInt32(b,p+4);Bin.Require(offset>=0&&length>=0&&(long)offset+length<=b.Length,"WAD lump is outside the file.");string name=Name(b,p+8);byte[] data=new byte[length];Buffer.BlockCopy(b,offset,data,0,length);Lumps.Add(new Lump{Name=name,Data=data});if(Regex.IsMatch(name,"^E[1-9]M[1-9]$")){Bin.Require(!Levels.Contains(name),"Duplicate level marker: "+name);Levels.Add(name);}}
            Bin.Require(Levels.Count>0,"No Doom 1 E#M# maps found. Hexen/UDMF and Doom 2 MAP## maps are unsupported.");
            Titles=MapNames.WadTitles(this);
        }
        // Some early editors left the bytes after the first NUL uninitialized.
        public static string Name(byte[] b,int p){
            int end=p;
            while(end<p+8&&b[end]!=0)end++;
            return Encoding.ASCII.GetString(b,p,end-p).ToUpperInvariant();
        }
        public Dictionary<string,byte[]> Map(string level){int start=Lumps.FindIndex(l=>l.Name==level);Bin.Require(start>=0,"Missing map "+level);var result=new Dictionary<string,byte[]>();for(int i=start+1;i<Lumps.Count;i++){string name=Lumps[i].Name;if(Regex.IsMatch(name,"^(E[1-9]M[1-9]|MAP[0-9][0-9])$"))break;Bin.Require(name!="BEHAVIOR"&&name!="TEXTMAP","Only classic Doom binary maps are supported.");if(new[]{"VERTEXES","LINEDEFS","SIDEDEFS","SECTORS","THINGS"}.Contains(name)){Bin.Require(!result.ContainsKey(name),"Duplicate map lump "+name);result[name]=Lumps[i].Data;}}foreach(string key in new[]{"VERTEXES","LINEDEFS","SIDEDEFS","SECTORS","THINGS"})Bin.Require(result.ContainsKey(key),level+" is missing "+key);return result;}
    }
    public sealed class WadConverter {
        readonly Rom rom;readonly CompatibilityActions compatibility;readonly Dictionary<string,int> walls=new Dictionary<string,int>(),flats=new Dictionary<string,int>();readonly Dictionary<string,string> aliases=new Dictionary<string,string>();
        public readonly List<string> Report=new List<string>();readonly HashSet<string> warnings=new HashSet<string>();public bool AllowLossy;public LevelEditSet MapEdits;public ConversionOptions Options=new ConversionOptions();
        static readonly int[] PcThings={1,2,3,4,11,14,3004,9,3001,3002,3005,3006,3003,16,7,2001,2005,2002,2003,2004,2006,13,5,6,38,40,39,8,2007,2048,2008,2049,2010,2046,2047,17,2011,2012,2014,2015,2018,2019,2013,2022,2023,2024,2025,2026,2045,2035,2028,10,18,21,27,31,34,35,28,43,44,47,48,55};
        // Expanded builds replace slots as they go. A later level must
        // still use the same object flags as the first import and the
        // recommendations, even if a template's original map is gone.
        readonly int[] objectFlags;
        public WadConverter(Rom source,string resources){rom=source;
            objectFlags=Enumerable.Range(0,PcThings.Length).Select(i=>i<=14?0xe8:i==49?0xa8:0x80).ToArray();
            foreach(var group in source.Project.Maps.SelectMany(m=>m.Things).GroupBy(t=>t.Type)){
                if(group.Key>=0&&group.Key<objectFlags.Length)objectFlags[group.Key]=group.First().Flags&0xe8;
            }
            compatibility=new CompatibilityActions(resources,id=>NativeSectorActions.Slots.Contains(id)&&!RomLayout.SourceBuilt(rom.Bytes)&&NativeSectorActions.Enabled(rom.Project.Engine,rom.Bytes,id));
            string[] lines=File.ReadAllLines(Path.Combine(resources,"TextureList.txt"));for(int i=0;i<lines.Length;i++){string line=lines[i];if(line.Length==0||char.IsWhiteSpace(line[0])||!line.Contains(","))continue;string name=line.Split(',')[0];if(i+1>=lines.Length)break;string next=lines[++i];if(next.StartsWith(" ")){while(i<lines.Length&&lines[i].StartsWith(" "))i++;int number;Bin.Require(i<lines.Length&&int.TryParse(lines[i],out number),"Invalid DoomFX texture mapping.");walls[name]=int.Parse(lines[i])*2;}else aliases[name]=next.Split(',')[0];}
            lines=File.ReadAllLines(Path.Combine(resources,"FloorList.txt"));for(int i=0;i+2<lines.Length;i+=4){int colour;Bin.Require(int.TryParse(lines[i+2],out colour),"Invalid DoomFX floor mapping.");flats[lines[i]]=colour;}
        }
        void Warn(string text){if(warnings.Add(text))Report.Add("SUBSTITUTION: "+text);}
        int Wall(string name){string original=name;var visited=new HashSet<string>();while(aliases.ContainsKey(name)&&visited.Add(name))name=aliases[name];int id;if(walls.TryGetValue(name,out id)&&rom.WallTextures.Contains(id)){if(name!=original)Warn(original+" -> "+name+" (ROM wall "+id+")");return id;}if(original!="-") {Bin.Require(AllowLossy,"Unmapped wall texture "+original+". Enable substitutions or use a supported Doom texture.");Warn(original+" -> STARTAN2 (fallback wall 64)");return PwadWallRepair.Default;}return PwadWallRepair.Blank;}
        int Flat(string name,bool ceiling){if(name.StartsWith("F_SKY")){Bin.Require(ceiling,"Sky is only valid on a ceiling.");return 255;}int colour;if(flats.TryGetValue(name,out colour))return Math.Max(1,Math.Min(254,colour));Bin.Require(AllowLossy,"Unmapped flat "+name+". Enable substitutions to use colour 6.");Warn(name+" -> solid colour 6");return 6;}
        static byte[] Records(Dictionary<string,byte[]> lumps,string name,int size){byte[] b=lumps[name];Bin.Require(b.Length%size==0,"Invalid "+name+" record size.");return b;}
        public Map Import(WadFile wad,string level,int slot,bool merge){var lumps=wad.Map(level);var timedDoors=new List<int>();var m=new Map{Slot=slot,Name=level+" (SNES)",SourceMarker=level,EditGeometry=true,RoomTexture=PwadWallRepair.Default};
            byte[] sectors=Records(lumps,"SECTORS",26),lines=Records(lumps,"LINEDEFS",14),sides=Records(lumps,"SIDEDEFS",30);
            var detached=AllowLossy?PwadCompatibility.DetachedSectors(level,sectors,lines,sides,Report):null;
            var tags=ConversionOptimizer.Tags(sectors,lines,Options.CompactTags,Report,detached);
            byte[] b=Records(lumps,"VERTEXES",4);
            for(int p=0;p<b.Length;p+=4)m.Vertices.Add(new Point(Bin.S16(b,p),Bin.S16(b,p+2)));
            for(int p=0;p<sectors.Length;p+=26){
                // Keep source indices until the faces, timed doors and
                // donut links have been resolved. RemoveUnused then remaps.
                if(detached!=null&&detached.Contains(p/26)){m.Sectors.Add(new Sector());continue;}
                int type=Bin.U16(sectors,p+22),tag=tags[Bin.U16(sectors,p+24)];
                Bin.Require(tag<=255,"Sector tag exceeds 255.");
                bool manualDoor;
                type=compatibility.Sector(type,Options.ClosestActions,AllowLossy,out manualDoor,Warn);
                if(manualDoor)timedDoors.Add(m.Sectors.Count);
                int dark=Math.Max(0,Math.Min(247,255-Bin.U16(sectors,p+20)));
                m.Sectors.Add(new Sector{Floor=Bin.S16(sectors,p),Ceiling=Bin.S16(sectors,p+2),
                    FloorTexture=Flat(WadFile.Name(sectors,p+4),false),CeilingTexture=Flat(WadFile.Name(sectors,p+12),true),
                    Darkness=dark,NeighborDarkness=dark,Type=type,Tag=tag});
            }
            var sectorTags=new HashSet<int>(m.Sectors.Select(s=>s.Tag));
            b=lines;
            for(int p=0;p<b.Length;p+=14){int a=Bin.U16(b,p),z=Bin.U16(b,p+2),flags=Bin.U16(b,p+4),action=Bin.U16(b,p+6),tag=tags[Bin.U16(b,p+8)],right=Bin.U16(b,p+10),left=Bin.U16(b,p+12);Bin.Require(a<m.Vertices.Count&&z<m.Vertices.Count&&a!=z,"Invalid linedef vertices.");Bin.Require(right<sides.Length/30&& (left==65535||left<sides.Length/30),"Invalid sidedef index.");Bin.Require(tag<=255,"Linedef tag exceeds 255.");
                if((flags&2)!=0){Warn("PC monster-only blocking flag dropped; explicit impassable flags are preserved");flags&=~2;}
                int sourceFloor=Options.ClosestActions&&(action==15||action==101||action==55)?action:0;
                if(sourceFloor==15) {
                    action=14;
                    Warn("PC 15 uses the native single-use floor switch (14) with the original 24-unit rise. A 32-unit step would be too high to climb.");
                }else if(sourceFloor==55) {
                    action=18;
                    Warn("PC 55 uses a one-shot floor switch (18) stopping 8 units below the lowest adjacent ceiling. The native switch has no crush damage.");
                }else if(sourceFloor==101) {
                    // A use-only wall cannot be activated by crossing it. The
                    // native S1 floor record accepts a precomputed destination.
                    action=18;
                    Warn("PC 101 uses the native single-use floor switch (18) with the lowest adjacent ceiling as its target.");
                }else if(action==40&&Options.ClosestActions&&left!=65535&&(flags&1)==0&&tag>0&&
                         sectorTags.Contains(tag)&&m.Sectors.Where(s=>s.Tag==tag).All(s=>s.Floor==s.Ceiling)){
                    action=2;
                    Warn("PC 40 on closed sectors becomes a walk-once open door (2). The native opening ends four units below the lowest adjacent ceiling.");
                }else action=compatibility.Line(action,Options.ClosestActions,AllowLossy,Warn,left!=65535&&(flags&3)==0);
                if(AllowLossy&&tag>0&&EngineActions.NeedsSectorTag(action)&&!sectorTags.Contains(tag)){
                    Warn(level+" linedef "+p/14+": PC action "+Bin.U16(b,p+6)+" has no target sector for tag "+
                        Bin.U16(b,p+8)+". Cleared the inactive trigger. Wall and blocking flags retained.");
                    action=tag=sourceFloor=0;
                }
                if((flags&0x18)!=0)Warn("PC texture unpegging flags have no native equivalent and are omitted");
                int near=Bin.U16(sides,right*30+28),far=left==65535?-1:Bin.U16(sides,left*30+28);Bin.Require(near<m.Sectors.Count&&(far<0||far<m.Sectors.Count),"Sidedef references an invalid sector.");
                Face front=GeometryTools.AddFace(m,near,far,Wall(WadFile.Name(sides,right*30+(far<0?20:4))));front.Lower=Wall(WadFile.Name(sides,right*30+12));var w=new Wall{Start=a,End=z,Face=front.Offset,SourceFloorAction=sourceFloor,Flags=(far<0?1:0)|((flags&3)!=0?8:0)|((flags&32)!=0?4:0)|((flags&128)!=0?32:0),Type=action,Tag=tag,OffsetX=Bin.S16(sides,right*30)&255,OffsetY=Bin.S16(sides,right*30+2)&255};
                if(far>=0){Face back=GeometryTools.AddFace(m,far,near,Wall(WadFile.Name(sides,left*30+4)));back.Lower=Wall(WadFile.Name(sides,left*30+12));w.BackFace=back.Offset;if(Bin.S16(sides,left*30)!=Bin.S16(sides,right*30)||Bin.S16(sides,left*30+2)!=Bin.S16(sides,right*30+2))Warn("Different front/back offsets use the front offset in the native line format");if(WadFile.Name(sides,right*30+20)!="-"||WadFile.Name(sides,left*30+20)!="-"){Warn("Masked middle portal textures omitted by default; existing portal geometry and explicit blocking are preserved");}}m.Walls.Add(w);
            }
            PwadCompatibility.ClosedSectors(m,AllowLossy,Report);
            PwadCompatibility.RepairPortalDirections(m,Report);
            foreach(int door in timedDoors){var boundaries=GeometryTools.Boundary(m,door).Select(i=>m.Walls[i]).Where(w=>GeometryTools.Far(m,w)>=0).ToArray();Bin.Require(boundaries.Length>0&&boundaries.All(w=>w.Type==0),"Timed sector "+door+" cannot become a manual door without replacing existing boundary actions. Edit it in the source PWAD.");GeometryTools.Preset(m,door,SectorMotion.Door);}
            PwadCompatibility.RemoveUnused(m,Report);
            int practice=XbandPractice.Get(rom.Project.Engine,rom.Bytes);
            bool retainStarts=SoloStartAllocation.Get(rom.Project.Engine,rom.Bytes)!=SoloPlayerStart.PlayerOne;
            b=Records(lumps,"THINGS",10);for(int p=0;p<b.Length;p+=10){int pc=Bin.U16(b,p+6),flags=Bin.U16(b,p+8);int type=pc==58?9:Array.IndexOf(PcThings,pc);if(type==4&&retainStarts){
                    int mask=flags&7;
                    m.Things.Add(new Thing{Type=4,Flags=0xf8|(mask==0?7:mask),X=Bin.S16(b,p),Y=Bin.S16(b,p+2),Angle=(Bin.U16(b,p+4)%360)*65536/360});
                    continue;
                }
                // Doom reads player starts before the multiplayer-only thing filter.
                if(type==0&&(flags&16)!=0){
                    flags&=~16;
                    Report.Add("Player 1 start retained on every skill. The multiplayer-only flag on a start was ignored.");
                }
                if((flags&16)!=0&&!XbandPractice.Includes(practice,type))continue;if(type>=1&&type<=4)continue;if(type<0){Bin.Require(AllowLossy,"Unsupported thing "+pc+". Enable substitutions to omit it.");Warn("Thing "+pc+" omitted");continue;}int skills=flags&7;if(type==0)skills=7;if(skills==0)continue;int nativeFlags=objectFlags[type];m.Things.Add(new Thing{Type=type,X=Bin.S16(b,p),Y=Bin.S16(b,p+2),Angle=(Bin.U16(b,p+4)%360)*65536/360,Flags=nativeFlags|skills|(flags&16)});}
            Bin.Require(m.Things.Count(t=>t.Type==0)==1,"Map needs exactly one single-player start.");
            // The native camera and controller use the first movable object.
            // PC Doom allows PLAYER1 to appear anywhere in THINGS.
            int player=m.Things.FindIndex(t=>t.Type==0);
            if(player>0){
                var start=m.Things[player];
                m.Things.RemoveAt(player);m.Things.Insert(0,start);
                Report.Add("Placed Player 1 first in the native object list. Original start position and facing retained.");
            }
            if(AllowLossy)PwadCompatibility.ResolveZeroTags(m,tags.Values,Report);
            Options.MergeSectors=merge;ConversionOptimizer.Apply(rom,m,Options,Report,delegate{Merge(m);});Report.Add(level+": "+m.Sectors.Count+" sectors, "+m.Walls.Count+" lines, "+m.Things.Count+" things");return m;
        }
        public void Merge(Map m){int old=m.Sectors.Count;var protectedSectors=PwadGeometryFit.Locked(m);foreach(Wall w in m.Walls.Where(w=>w.Type!=0)){protectedSectors.Add(GeometryTools.Near(m,w));protectedSectors.Add(GeometryTools.Far(m,w));foreach(int i in Enumerable.Range(0,m.Sectors.Count).Where(i=>w.Tag!=0&&m.Sectors[i].Tag==w.Tag))protectedSectors.Add(i);}
            var parent=Enumerable.Range(0,m.Sectors.Count).ToArray();Func<int,int> root=null;root=i=>parent[i]==i?i:(parent[i]=root(parent[i]));foreach(Wall w in m.Walls){int a=GeometryTools.Near(m,w),b=GeometryTools.Far(m,w);if(a<0||b<0||w.Type!=0||(w.Flags&12)!=0||protectedSectors.Contains(a)||protectedSectors.Contains(b))continue;Sector x=m.Sectors[a],y=m.Sectors[b];if(x.Floor==y.Floor&&x.Ceiling==y.Ceiling&&x.FloorTexture==y.FloorTexture&&x.CeilingTexture==y.CeilingTexture&&x.Darkness==y.Darkness&&x.NeighborDarkness==y.NeighborDarkness&&x.Type==0&&y.Type==0&&x.Tag==0&&y.Tag==0)parent[root(b)]=root(a);}
            var roots=Enumerable.Range(0,parent.Length).Select(root).Distinct().ToList();foreach(Face f in m.Faces){f.Near=roots.IndexOf(root(f.Near));if(f.Far>=0)f.Far=roots.IndexOf(root(f.Far));}m.Sectors=roots.Select(i=>m.Sectors[i]).ToList();m.Walls.RemoveAll(w=>{Face f=GeometryTools.Front(m,w);return !f.Solid&&f.Near==f.Far&&w.Type==0&&(w.Flags&12)==0;});var usedFaces=new HashSet<int>(m.Walls.SelectMany(w=>new[]{w.Face,w.BackFace}));m.Faces.RemoveAll(f=>!usedFaces.Contains(f.Offset));var used=m.Walls.SelectMany(w=>new[]{w.Start,w.End}).Distinct().OrderBy(i=>i).ToList();foreach(Wall w in m.Walls){w.Start=used.IndexOf(w.Start);w.End=used.IndexOf(w.End);}m.Vertices=used.Select(i=>m.Vertices[i]).ToList();Report.Add("Optimization: "+(old-m.Sectors.Count)+" static sectors merged; action-linked sectors preserved.");}
        public void Prepare(WadFile wad,string[] levels,bool merge,bool forEditing=false){
            PwadFixPolicy.Stage(rom,Options);
            Report.Add(PwadFixPolicy.Summary(Options));
            var expanded=ExpandedLevelSpace.Planner(rom,levels.Length);
            var available=ExpandedCampaign.Available(rom,expanded);
            bool joined=expanded!=null&&expanded.JoinBanks;
            bool pooled=PwadBankLayout.CanPlan(rom,Options,levels.Length);
            var prepared=new List<LevelRecommendation>();
            Bin.Require(levels.Length>0&&levels.Length<=(pooled?27:available.Count),"Choose 1 to "+(pooled?27:available.Count)+
                " maps for this ROM. Use Compare sizes to check the 4 MiB option.");
            // Changing the play order must never change which layouts fit.
            levels=CampaignPlacement.Order(levels,null);

            var assigned=new List<int>();
            for(int i=0;i<levels.Length;i++){
                string name=levels[i];
                int percent=5+25*i/levels.Length;
                BuildProgress.Step(percent,"Importing PWAD map",name+" ("+(i+1)+" / "+levels.Length+"): geometry, actions, textures and objects");
                Map map=Import(wad,name,available[0],merge);
                bool edited=false;
                if(MapEdits!=null){
                    var saved=MapEdits.Apply(map);
                    edited=!object.ReferenceEquals(saved,map);
                    if(edited)Report.Add(name+": saved DoomSNESed level edits applied before native slot checks.");
                    map=saved;
                }
                var planner=new PwadLevelPlanner(rom,Options,available,i,levels.Length-i-1,Report,expanded);
                if(pooled)planner.GeometryLimit=65520;
                map=planner.Plan(map,edited,forEditing,text=>BuildProgress.Step(percent,"Fitting "+name,text));
                if(pooled){
                    prepared.Add(new LevelRecommendation{Name=name,Edited=edited,ViewMode=planner.ViewMode,
                        Result=map,Info=planner.Info==null?null:NativeCompiler.Measure(rom,map)});
                    continue;
                }
                if(planner.Info!=null)ConversionOptimizer.Budget(map,planner.Info,Report);
                if(!forEditing){
                    BuildProgress.Step(percent,"Checking "+name,"Scanning floors, walls and open doors from sample viewpoints");
                    Report.AddRange(PwadViewSurvey.Scan(map,System.Threading.CancellationToken.None,NativeBuildInfo.Capacity(rom)).Report(RendererSettings.Get(rom.Project.Engine,rom.Bytes)));
                }
                planner.Reserve(map);
                int chosen=map.Slot;
                assigned.Add(chosen);
                ExpandedCampaign.Assign(rom,map,joined);
            }
            if(pooled){
                var fit=new PwadBatchSelection(rom,Options,false,System.Threading.CancellationToken.None,
                    text=>BuildProgress.Step(30,"Placing selected maps",text));
                if(prepared.All(m=>m.Info!=null))Bin.Require(fit.Select(prepared,Report),"Unable to place these maps.");
                else{
                    Bin.Require(forEditing&&prepared.Count<=available.Count,"Resolve oversized draft maps before building.");
                    for(int i=0;i<prepared.Count;i++)prepared[i].Result.Slot=available[i];
                }
                foreach(var pending in prepared){
                    var map=pending.Result;
                    if(pending.Info!=null)ConversionOptimizer.Budget(map,pending.Info,Report);
                    if(!forEditing){
                        BuildProgress.Step(31,"Checking "+pending.Name,"Scanning the final layout, including door approaches");
                        Report.AddRange(PwadViewSurvey.Scan(map,System.Threading.CancellationToken.None,pending.Info.RenderBudget).Report(RendererSettings.Get(rom.Project.Engine,rom.Bytes)));
                    }
                    assigned.Add(map.Slot);
                    ExpandedCampaign.Assign(rom,map,false,!fit.NativePairs);
                }
                pooled=!fit.NativePairs;
            }
            rom.Project.CampaignSlots=assigned.ToArray();
            CampaignPlacement.Arrange(rom.Project,wad,Options.MapDestinations,joined);
            rom.Project.Placement.LinearExits=Options.LinearExits;rom.Project.Placement.PoolBanks=pooled;
        }
        public byte[] Convert(WadFile wad,string[] levels,bool merge){Prepare(wad,levels,merge);int[] slots=rom.Project.CampaignSlots;byte[] image=rom.Compile();Report.Add(CampaignStorage.Report(rom.Budget).TrimEnd());if(!String.IsNullOrEmpty(rom.Budget.XbandReport))Report.Add(rom.Budget.XbandReport.TrimEnd());if(slots[0]!=0)Report.Add("The campaign starts at "+MapNames.Slot(slots[0])+". E1M1 is reserved as a compatibility pointer only.");return image;}
        public static void ApplyCampaign(byte[] image,int[] slots){if(slots[0]!=0)foreach(int table in Rom.Tables){int size=table==0x32a8||table==0x3566?4:2;Buffer.BlockCopy(image,Rom.TableBank+table+slots[0]*size,image,Rom.TableBank+table,size);}int[] route=(int[])slots.Clone();route[0]=0;PatchCampaign(image,route);
            // Large first maps can have a separate storage slot. Entering by
            // that slot (startup or XBAND) must follow the same exit as E1M1.
            if(slots[0]!=0)image[0x1ffbc6+slots[0]]=image[0x1ffbc6];
            Checksum(image);}
        // Verified USA retail NextLevelI byte pattern, from DoomFX rage.a.
        // Route the last selected slot to 27, the native ScoreE3Text/game-over sentinel.
        public static void PatchCampaign(byte[] image,int[] slots){byte[] pattern={1,2,3,4,5,6,7,9,3,10,11,12,13,14,15,16,18,12,19,20,21,22,23,24,25,27,24};int found=-1;for(int i=0;i<=image.Length-pattern.Length;i++){int j=0;while(j<pattern.Length&&image[i+j]==pattern[j])j++;if(j==pattern.Length){Bin.Require(found<0,"Ambiguous next-level table; ROM export stopped.");found=i;}}if(found<0){byte[] anchor={0x12,0,0xf0,3,0x4c,0xe9,0xfa,0x4c,0xbf,0xfa,0xc2,0x20,0x9c,0x38,7,0x22,0xdd,0xff,0x50,0x4c,0xaf,0xfa};if(Bin.Matches(image,0x1ffbb0,anchor)&&Enumerable.Range(0,27).All(i=>image[0x1ffbc6+i]<=27))found=0x1ffbc6;}Bin.Require(found>=0,"USA next-level table was not found; ROM export stopped.");for(int i=0;i<slots.Length;i++)image[found+slots[i]]=(byte)(i+1<slots.Length?slots[i+1]:27);byte[] skillGate={0xc0,0x12,0xf0,0x69,0x3a,0xf0,0x04,0xc0,0x09,0xf0,0x62};Bin.Require((image[0x1ffb4e]==0x12||image[0x1ffb4e]==255)&&(image[0x1ffb55]==9||image[0x1ffb55]==255),"Unexpected USA episode difficulty gate operands; ROM export stopped.");skillGate[1]=image[0x1ffb4e];skillGate[8]=image[0x1ffb55];Bin.Require(Bin.Matches(image,0x1ffb4d,skillGate),"Unexpected USA episode difficulty gate; ROM export stopped.");image[0x1ffb4e]=255;image[0x1ffb55]=255;}
        public static void Checksum(byte[] image){Bin.W16(image,0x7fdc,65535);Bin.W16(image,0x7fde,0);int sum=0;foreach(byte b in image)sum=(sum+b)&65535;Bin.W16(image,0x7fdc,sum^65535);Bin.W16(image,0x7fde,sum);}
    }
}



