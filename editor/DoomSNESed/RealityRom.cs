// DoomSNESed test editor. GPL-3.0-or-later.
// Reality Engine layouts: Randal Linden's DoomFX source, rle.i, exmy.i,
// rllevels.a, rlobjects.a and ripdoom3.asm. No ROM data is embedded.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using CodeImp.DoomBuilder.Geometry;

namespace DoomSNESed {
    public static class Bin {
        // .NET Framework's Enumerable.Skip walks the preceding bytes. ROM
        // signature checks must inspect only the requested range on the UI thread.
        public static bool Matches(byte[] bytes,int offset,byte[] expected) {
            if(bytes==null||expected==null||offset<0||offset>bytes.Length||expected.Length>bytes.Length-offset)return false;
            for(int i=0;i<expected.Length;i++)if(bytes[offset+i]!=expected[i])return false;
            return true;
        }
        public static byte[] Slice(byte[] bytes,int offset,int length) {
            Require(bytes!=null&&offset>=0&&length>=0&&offset<=bytes.Length&&length<=bytes.Length-offset,"ROM byte range is outside the supplied data.");
            var result=new byte[length];Buffer.BlockCopy(bytes,offset,result,0,length);return result;
        }
        public static int U16(byte[] b, int p) { return b[p] | (b[p+1] << 8); }
        public static int S16(byte[] b, int p) { return (short)U16(b,p); }
        public static void W16(byte[] b, int p, int v) { b[p]=(byte)v; b[p+1]=(byte)(v>>8); }
        public static byte[] Hash(byte[] b) { using(var sha=SHA256.Create()) return sha.ComputeHash(b); }
        public static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        public static void Require(bool ok, string message) { if(!ok) throw new InvalidDataException(message); }
        public static void Atomic(string path, byte[] data) {
            path=Path.GetFullPath(path); Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp-"+Guid.NewGuid().ToString("N");
            try { File.WriteAllBytes(tmp,data); if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path); }
            finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
    }
    public class Point { public int X, Y; public Point() {} public Point(int x,int y) { X=x;Y=y; } [ScriptIgnore]public Vector2D Vec { get { return new Vector2D(X,Y); } } }
    public class Wall { public int SourceFloorAction; public int Start, End, Flags, Angle, Face, Type, Tag; public int BackFace=-1,OffsetX,OffsetY;public string TextTrigger;public LineTextActivation? TextActivation; }
    public enum SectorMotion { None, Door, Lift, MovingFloor, Stairs, Crusher }
    public class Sector { public int Type, Darkness, NeighborDarkness, Floor, Ceiling, FloorTexture, CeilingTexture, Tag; public SectorMotion Motion; }
    public class Thing { public int Type, X, Y, Angle, Flags; }
    public class Face { public int Offset, Near, Far=-1, Upper, Lower; public bool Solid; }
    public class Section { public string Name; public int Start, Size; }
    public class Map {
        public int Slot,SpareDataSlot,ExtraGeometrySlot,ExpandedGroups; public string Name,SourceMarker; public bool NewRoom,EditGeometry,OptimizeReject,ExtendedProjection,PreferBalancedBsp,PreferStorageBsp,PreferCornerBsp,CompactGrid,GroupSight;
        public List<Point> Vertices=new List<Point>(); public List<Wall> Walls=new List<Wall>();
        public List<Sector> Sectors=new List<Sector>(); public List<Thing> Things=new List<Thing>();
        public List<Face> Faces=new List<Face>();
        public int RoomWidth=1024, RoomHeight=1024, RoomTexture=0;
        public override string ToString() { return Name; }
    }
    public class Project { public SpriteProjectDraft CustomSprites;public ActorProjectDraft ActorDraft;public EngineSettings Engine=new EngineSettings();public List<TextReplacement> Texts=new List<TextReplacement>();public bool? ProtectImportedViews,FastCrowdedViews;public bool RetailAssets,CompactAssets,AllowExpandedAssets,PackedLevelAssets,ForceFourMiB;public AudioProject Audio=new AudioProject(); public List<GraphicReplacement> Graphics=new List<GraphicReplacement>();public int[] CampaignSlots;public CampaignPlacement Placement;public int Version=1; public string SourceSha256=Rom.Identity; public List<Map> Maps=new List<Map>(); }

    public sealed partial class Rom {
        internal int RequestedOutputBytes;
        internal bool NativeWorldColumnsRepacked;readonly LineTextAllocation lineTexts;
        public const string Identity="d45e26eb10c323ecd480e5f2326b223e29264c3adde67f48f0d2791128e519e8";
        public const int VertexRam=0x3bb6, TableBank=0x1f0000;
        public readonly string SourceHash;public bool IsModified {get{return SourceHash!=Identity;}}
        public readonly string Resources;public readonly byte[] Bytes; internal readonly byte[] Cartridge; public readonly string PathName;
        public readonly List<Section> Sections=new List<Section>();
        public readonly List<int> WallTextures=new List<int>(), FlatTextures=new List<int>();
        internal readonly Dictionary<int,System.Drawing.Bitmap> WallImages=new Dictionary<int,System.Drawing.Bitmap>();readonly string[] sourceObjectNames;public readonly ActorObjectTableLayout AdditionalActors;
        public readonly List<EngineBlob> EngineBlocks=new List<EngineBlob>();public readonly Project Project=new Project();public StorageSummary Budget;
        public static readonly int[] Tables={0x32a8,0x3314,0x334a,0x3380,0x33b6,0x33ec,0x3422,0x3458,0x348e,0x34c4,0x34fa,0x3530,0x3566,0x35d2,0x3608,0x363e,0x3674,0x36aa,0x36e0,0x3716,0x374c};
        public int Word(int table,int slot) { return Bin.U16(Bytes,RomLayout.At(Bytes,TableBank+table)+CampaignPlacement.Physical(Project,slot)*2); }
        public int Far(int table,int slot) { int p=RomLayout.At(Bytes,TableBank+table)+CampaignPlacement.Physical(Project,slot)*4; return Bin.U16(Bytes,p)|ExpandedLevelSpace.Bank(Bytes[p+2]); }
        public int A(int slot,int table) { return (Far(0x32a8,slot)&0x3f0000)|Word(table,slot); }
        public int B(int slot,int table) { return (Far(0x3566,slot)&0x3f0000)|Word(table,slot); }
        Section[] joinedGeometry;
        public Section GetSection(int slot,string kind) {
            slot=CampaignPlacement.Physical(Project,slot);
            if(kind=="A"&&ExpandedCampaign.Uses(Project)){
                if(joinedGeometry==null)joinedGeometry=ExpandedCampaign.Geometry(this);
                return joinedGeometry[slot];
            }
            string name=MapNames.Slot(slot)+"_"+kind;
            return Sections.Single(s=>s.Name==name);
        }
        readonly int stagingActors;
        public Rom(string path,string resources):this(path,resources,File.ReadAllBytes(path)) {}
        internal Rom(string path,string resources,byte[] raw):this(path,resources,raw,0) {}
        // Compiler-only maps may already contain new actor IDs before their owned
        // module is emitted. Public ROM imports still require installed owners.
        internal static Rom Stage(Rom context,byte[] raw){Bin.Require(context!=null,"Choose the compiler source context.");int count=context.Project.ActorDraft==null||context.Project.ActorDraft.Actors==null?0:context.Project.ActorDraft.Actors.Count;return new Rom(context.PathName,context.Resources,raw,Math.Max(context.stagingActors,count),true);}
        Rom(string path,string resources,byte[] raw,int pendingActors,bool compilerStage=false) {
            Bin.Require(pendingActors>=0&&pendingActors<=186,"Invalid pending actor context.");stagingActors=pendingActors;
            Bin.Require(raw!=null,"Choose complete ROM data.");Resources=resources;PathName=System.IO.Path.GetFullPath(path);
            if(raw.Length==0x200200||raw.Length==0x400200) { Bytes=new byte[raw.Length-512]; Buffer.BlockCopy(raw,512,Bytes,0,Bytes.Length); } else Bytes=(byte[])raw.Clone();
            Cartridge=Bytes;ModifiedRom.Validate(Cartridge);SourceHash=Bin.Hex(Bin.Hash(Cartridge));Project.SourceSha256=SourceHash;
            if(MesenFx3Preview.IsExpanded(Cartridge)){
                Bytes=MesenFx3Preview.Restore(Cartridge);
                Project.AllowExpandedAssets=Project.ForceFourMiB=true;
            }
            Project.ProtectImportedViews=false;
            Project.FastCrowdedViews=PwadViewPasses.PrefersFast(Bytes);
            Bytes=PwadViewPasses.Normalize(Bytes);
            lineTexts=LineTextAllocation.Find(Bytes);if(lineTexts!=null)Project.Engine.TextTriggers=ProjectJson.Create().Deserialize<LineTextOptions>(ProjectJson.Create().Serialize(lineTexts.Document.Options));
            var weaponOwner=AdditionalWeaponCatalog.Find(Bytes);if(weaponOwner!=null)Project.Engine.Weapons=weaponOwner.Capture(this);if(NativeMessageAllocation.Find(Bytes)!=null)Project.Engine.Messages=NativeMessageProject.Capture(this);Project.Engine.Demo=NativeDemoProject.Import(Bytes);var floorOwner=NativeFloorAllocation.Find(Bytes);if(floorOwner!=null)Project.Engine.Floors=floorOwner.Project.Clone();if(NativeProjectileCatalog.Find(Bytes)!=null)Project.Engine.Projectiles=NativeProjectileProject.Capture(this);if(!compilerStage){NativeProjectileCatalog.ValidateInstalled(Bytes);NativeMessageAllocation.ValidateInstalled(Bytes);}
            sourceObjectNames=File.ReadAllLines(System.IO.Path.Combine(resources,"objects.txt"));
            AdditionalActors=ActorModule.Find(Bytes);if(AdditionalActors!=null){ActorMovementAllocation.Capture(Bytes);Bin.Require(sourceObjectNames.Length==70,"Native object catalog must contain70 entries.");sourceObjectNames=sourceObjectNames.Concat(AdditionalActors.Actors.Select((a,i)=>(70+i)+" / "+a.Name)).Concat((AdditionalActors.Pickups??new AdditionalPickupDefinition[0]).Select((p,i)=>(70+AdditionalActors.Actors.Length+i)+" / "+p.Name+" (weapon pickup)")).ToArray();}
            Project.ActorDraft=ActorProjectDraft.Import(Bytes);
            if(sourceObjectNames.Length<70+pendingActors)sourceObjectNames=sourceObjectNames.Concat(Enumerable.Range(sourceObjectNames.Length,70+pendingActors-sourceObjectNames.Length).Select(i=>i+" / Pending actor")).ToArray();
            foreach(string line in File.ReadAllLines(System.IO.Path.Combine(resources,"sections.txt"))) {
                string[] s=line.Split(' '); Sections.Add(new Section {Name=s[0],Start=Convert.ToInt32(s[1],16),Size=Convert.ToInt32(s[2],16)});
            }
            if(RomLayout.SourceBuilt(Bytes)){Sections.Clear();for(int slot=0;slot<27;slot++){if(Word(0x33b6,slot)==0)continue;Bin.Require(slot==0,"This source layout currently supports its linked E1M1 map allocation.");Sections.Add(new Section{Name="E1M1_A",Start=Far(0x32a8,slot),Size=0xb770});Sections.Add(new Section{Name="E1M1_B",Start=Far(0x3566,slot),Size=0x10fe59-Far(0x3566,slot)});}}
            if(IsModified&&!RomLayout.SourceBuilt(Bytes))CampaignDataSpace.Recognize(this);
            foreach(Section s in Sections.Where(s=>s.Name.EndsWith("_A") && s.Size>0)) {
                int slot=(s.Name[1]-'1')*9+(s.Name[3]-'1');
                if(!RomLayout.SourceBuilt(Bytes)&&CampaignStorage.Empty(Bytes,slot))continue;
                Map map=Read(slot); Project.Maps.Add(map);
                foreach(Face f in map.Faces) { Add(WallTextures,f.Upper); if(!f.Solid) Add(WallTextures,f.Lower); }
                foreach(Sector sector in map.Sectors) { Add(FlatTextures,sector.FloorTexture); Add(FlatTextures,sector.CeilingTexture); }
            }
            if(IsModified&&!RomLayout.SourceBuilt(Bytes))CampaignDataSpace.RecognizeGeometry(this);
            // Switch-on frames may never occur in a map's initial faces.
            // Expose every native table entry, including animation-only art.
            WallTextures.Clear();WallTextures.AddRange(NativeWallCatalog.Ids);
            if(IsModified&&!RomLayout.SourceBuilt(Bytes))ModifiedRom.ProtectSections(Bytes,Sections);CampaignStorage.Recognize(this);PwadViewPasses.Protect(Bytes,Sections);WallTextures.Sort(); FlatTextures.Clear(); FlatTextures.AddRange(Enumerable.Range(1,255));
        }
        static void Add(List<int> values,int n) { if(!values.Contains(n))values.Add(n); }
        public Map Read(int slot) {
            Map m=new Map {Slot=slot,Name="E"+(slot/9+1)+"M"+(slot%9+1)};
            int vp=(Far(0x32a8,slot)&0x3f0000)|((Word(0x3380,slot)+VertexRam)&65535);
            int vc=Word(0x33b6,slot), lc=Word(0x3422,slot),sc=Word(0x35d2,slot);
            Bin.Require(vc>0 && vc<=1056 && lc>0 && lc<=1118 && sc>0 && sc<=205,"Invalid Reality Engine map counts: "+m.Name);
            if(PwadSectorGroups.Installed(Bytes)){
                var group=PwadSectorGroups.Read(this,slot,sc);
                m.GroupSight=true;m.OptimizeReject=group.Any(i=>i!=0);
            }
            for(int i=0;i<vc;i++)m.Vertices.Add(new Point(Bin.S16(Bytes,vp+i*4),Bin.S16(Bytes,vp+i*4+2)));
            int lp=A(slot,0x33ec),fp=A(slot,0x3530); Dictionary<int,Face> faces=new Dictionary<int,Face>();
            for(int i=0;i<lc;i++) {
                int p=lp+i*12; Wall w=new Wall {Start=(Bin.U16(Bytes,p)-VertexRam)/4,End=(Bin.U16(Bytes,p+2)-VertexRam)/4,Flags=Bin.U16(Bytes,p+4),Angle=Bin.U16(Bytes,p+6),Face=Bin.U16(Bytes,p+8),Type=Bytes[p+10],Tag=Bytes[p+11]};
                Bin.Require(w.Start>=0 && w.End>=0 && w.Start<vc && w.End<vc,"Invalid vertex reference: "+m.Name);
                m.Walls.Add(w);
            }
            // Segments can refer to back faces that have no direct line reference.
            // EMSEGS is biased by -rlgSize; EMSEGS2 is biased by -1.
            int segp=A(slot,0x3458)+11, segc=Word(0x34c4,slot);var offsetDistances=new Dictionary<int,int>();
            for(int i=0;i<segc;i++) {
                int p=segp+i*11, off=Bin.U16(Bytes,p+7); bool solid=(Bytes[p+4]&1)!=0;
                if(faces.ContainsKey(off))continue;
                int q=fp+off; Face f=new Face {Offset=off,Near=Bytes[q],Solid=solid};
                if(solid) f.Upper=Bytes[q+1]; else { f.Far=Bytes[q+1]; f.Upper=Bytes[q+2]; f.Lower=Bytes[q+3]; }
                faces.Add(off,f); m.Faces.Add(f);
            }
            for(int i=0;i<segc;i++) {
                int p=segp+i*11,line=Bin.U16(Bytes,p+9),off=Bin.U16(Bytes,p+7);
                if(line>=lc)continue;
                Wall w=m.Walls[line];Face front=m.Faces.FirstOrDefault(f=>f.Offset==w.Face);
                if(front!=null && !front.Solid && faces[off].Near==front.Far)w.BackFace=off;
                if(w.Face==off) {
                    // A BSP split adds the distance from the linedef's start
                    // to the segment offset. Recover the linedef offset before
                    // exposing it to editing; otherwise the last split's
                    // distance is added again on every geometry rebuild.
                    int start=(Bin.U16(Bytes,p)-VertexRam)/4;
                    Bin.Require(start>=0&&start<m.Vertices.Count,"Invalid segment start in "+m.Name);
                    int distance=(int)Math.Round((m.Vertices[start].Vec-m.Vertices[w.Start].Vec).GetLength());
                    // Prefer the segment at the actual linedef start. Retail
                    // tools round split distances differently by a pixel;
                    // the zero-distance segment preserves their exact base.
                    int previous;
                    if(!offsetDistances.TryGetValue(line,out previous)||distance<previous){
                        offsetDistances[line]=distance;w.OffsetX=(Bytes[p+5]-distance)&255;w.OffsetY=Bytes[p+6];
                    }
                }
            }
            int sp=Far(0x3566,slot);
            for(int i=0;i<sc;i++) { int p=sp+i*10; m.Sectors.Add(new Sector {Type=Bytes[p]/4,Darkness=Bytes[p+1],NeighborDarkness=Bytes[p+2],Floor=Bin.S16(Bytes,p+3),Ceiling=Bin.S16(Bytes,p+5),FloorTexture=Bytes[p+7],CeilingTexture=Bytes[p+8],Tag=Bytes[p+9]}); }
            Bin.Require(Bin.U16(Bytes,sp+sc*10)==0x524c,"Missing sector terminator: "+m.Name);
            var block=Sections.FirstOrDefault(s=>s.Size>0&&s.Start==sp)??GetSection(slot,"B");
            int dp=B(slot,0x3674),doorEnd=block.Start+block.Size;
            while(dp+8<doorEnd && Bytes[dp]!=255) {int sector=Bytes[dp];if(sector<sc)m.Sectors[sector].Motion=SectorMotion.Door;dp+=8+Bytes[dp+7]*2;}
            int op=B(slot,0x3608);var objectAllocation=MapObjectStorage.Find(Bytes,slot);int end=objectAllocation==null?B(slot,0x363e):op+objectAllocation.BodyBytes;
            Bin.Require(op>=0&&end<=Bytes.Length&&op+2<=end,"Invalid native object-list allocation: "+m.Name);
            while(op+2<=end && Bin.U16(Bytes,op)!=0) {
                int type=Bytes[op+1],len=type<6?8:6;
                Bin.Require(type<sourceObjectNames.Length && op+len+2<=end,"Invalid object list: "+m.Name);
                m.Things.Add(new Thing {Flags=Bytes[op],Type=type,X=Bin.S16(Bytes,op+2),Y=Bin.S16(Bytes,op+4),Angle=type<6?Bin.U16(Bytes,op+6):0});op+=len;
            }
            Bin.Require(op+2<=end&&Bin.U16(Bytes,op)==0,"Native object list has no terminator: "+m.Name);
            if(IsModified&&m.Walls.Any(w=>w.Type==18))
                PwadCompatibility.ReadFloorSwitches(this,m);
            if(lineTexts!=null)lineTexts.Document.Restore(m);return m;
        }
        public string ObjectName(int type) { return type>=0 && type<ObjectNames.Length?ObjectNames[type]:"Unknown"; }
        public bool PlaceableObject(int type){return PlaceableType(type,DraftActorCount);}
        public void Validate(Map m) {Validate(m,DraftActorCount);}
        void Validate(Map m,int actorCount,EngineSettings engine=null) {
            if(RomLayout.SourceBuilt(Bytes)){ValidateSourceMap(m);return;}
            Bin.Require(m.Slot>=0 && m.Slot<27 && Project.Maps.Any(x=>x.Slot==m.Slot),"Unknown map slot.");
            Bin.Require(m.Sectors.Count>0 && m.Sectors.Count<=205 && m.Vertices.Count<=1056 && m.Walls.Count<=1118,"Reality Engine map capacity exceeded: "+m.Sectors.Count+" / 205 sectors, "+m.Vertices.Count+" / 1056 vertices, "+m.Walls.Count+" / 1118 linedefs. Simplify the source map; these are engine limits, not ROM file space.");
            foreach(Sector s in m.Sectors) {
                Bin.Require(s.Floor>=-4096 && s.Ceiling<=4096 && s.Floor<=s.Ceiling && (!m.NewRoom || s.Ceiling-s.Floor>=64),"Floor must be at or below ceiling, within -4096..4096. New rooms need at least 64 units of clearance.");
                Bin.Require(s.Darkness>=0 && s.Darkness<=247 && s.NeighborDarkness>=0 && s.NeighborDarkness<=247,"Darkness must be 0..247.");
                Bin.Require(s.FloorTexture>=0 && s.FloorTexture<255 && s.CeilingTexture>=0 && s.CeilingTexture<=255,"Select floor/ceiling assets present in the ROM.");
                Bin.Require(s.Type>=0 && s.Type<=16,"Unsupported SNES sector effect.");
            }
            foreach(Face f in m.Faces)Bin.Require(WallTextures.Contains(f.Upper) && (f.Solid || WallTextures.Contains(f.Lower)),"Unknown ROM wall asset.");
            Bin.Require(m.Things.Count(t=>t.Type==0)==1,"Every level needs exactly one Player1Start.");
            Map baseline=m.NewRoom || m.EditGeometry?null:Read(m.Slot);
            int tasks=m.Sectors.Count(s=>NativeSectorActions.HasLighting(Project.Engine,Bytes,s.Type));
            int originalTasks=baseline==null?0:baseline.Sectors.Count(s=>NativeSectorActions.HasLighting(new EngineSettings(),Bytes,s.Type));
            Bin.Require(tasks<=Math.Max(48,originalTasks),"The Reality Engine has at most 48 task slots for lighting and platforms.");
            for(int skill=0;skill<3;skill++) {
                int activeMovable=m.Things.Count(t=>(t.Flags&(1<<skill))!=0 && (t.Flags&0x50)==0x40);
                int activeFixed=m.Things.Count(t=>(t.Flags&(1<<skill))!=0 && (t.Flags&0x50)==0);
                int maxMovable=baseline==null?84:Math.Max(84,baseline.Things.Count(t=>(t.Flags&(1<<skill))!=0 && (t.Flags&0x50)==0x40));
                int maxFixed=baseline==null?180:Math.Max(180,baseline.Things.Count(t=>(t.Flags&(1<<skill))!=0 && (t.Flags&0x50)==0));
                Bin.Require(activeMovable<=maxMovable && activeFixed<=maxFixed,"Object capacity exceeded in "+m.Name+" (skill "+(skill+1)+"): "+activeMovable+" / "+maxMovable+" movable and "+activeFixed+" / "+maxFixed+" fixed objects. Scenery converted to actors uses movable slots. Remove actors or convert fewer objects in this map.");
            }
            foreach(Thing t in m.Things) {
                Bin.Require(PlaceableType(t.Type,actorCount,engine),"Select a native object or an additional actor defined in this ROM.");
                if(IsWeaponPickupType(t.Type,actorCount,engine))Bin.Require((t.Flags&0x40)==0,"Weapon pickups must use fixed-object slots.");else if(t.Type>=70)Bin.Require((t.Flags&0x40)!=0,"Additional actors require the native movable-object flag.");
                Bin.Require(t.X>=-32768 && t.X<=32767 && t.Y>=-32768 && t.Y<=32767,"Object coordinates overflow.");
                Bin.Require((t.Flags&7)!=0,"Select at least one skill.");
                Bin.Require(t.Type!=0 || (t.Flags&23)==7,"The player start must exist at every skill.");
                if(m.NewRoom)Bin.Require(Math.Abs(t.X)<m.RoomWidth/2-32 && Math.Abs(t.Y)<m.RoomHeight/2-32,"Place objects inside the room, at least 32 units from a wall.");
            }
            if(m.EditGeometry) {GeometryTools.Validate(m);}
            else if(m.NewRoom) {
                Bin.Require(m.Sectors.Count==1,"This test compiler supports one sector per new room map.");
                Bin.Require(m.RoomWidth>=256 && m.RoomWidth<=4096 && m.RoomHeight>=256 && m.RoomHeight<=4096 && m.RoomWidth%128==0 && m.RoomHeight%128==0,"Room dimensions must be multiples of 128, from 256 to 4096.");
                Bin.Require(WallTextures.Contains(m.RoomTexture),"Select a ROM wall asset.");
            } else {
                Map original=Read(m.Slot);
                Bin.Require(m.Vertices.Count==original.Vertices.Count && m.Walls.Count==original.Walls.Count && m.Sectors.Count==original.Sectors.Count && m.Faces.Count==original.Faces.Count,"Existing-map topology cannot be changed by this test compiler.");
                for(int i=0;i<m.Vertices.Count;i++)Bin.Require(m.Vertices[i].X==original.Vertices[i].X && m.Vertices[i].Y==original.Vertices[i].Y,"Existing vertices are locked to preserve BSP and collision data.");
                for(int i=0;i<m.Sectors.Count;i++)Bin.Require(m.Sectors[i].Floor==original.Sectors[i].Floor && m.Sectors[i].Ceiling==original.Sectors[i].Ceiling && m.Sectors[i].Tag==original.Sectors[i].Tag,"Existing heights and tags are locked to preserve compiled platform behavior.");
                for(int i=0;i<m.Walls.Count;i++) {
                    Wall w=m.Walls[i],o=original.Walls[i];
                    Bin.Require(w.Start==o.Start && w.End==o.End && w.Flags==o.Flags && w.Angle==o.Angle && w.Face==o.Face && w.Type==o.Type && w.Tag==o.Tag,"Existing line geometry/actions are locked ("+m.Name+", wall "+i+").");
                }
                for(int i=0;i<m.Faces.Count;i++)Bin.Require(m.Faces[i].Offset==original.Faces[i].Offset && m.Faces[i].Solid==original.Faces[i].Solid && m.Faces[i].Near==original.Faces[i].Near && m.Faces[i].Far==original.Faces[i].Far,"Existing face links are locked.");
                Bin.Require(ObjectBytes(m.Things).Length<=65503,"Object list exceeds a native ROM bank.");
            }
        }
        static string Serialize(object o) { return ProjectJson.Create().Serialize(o); }
        static object Canonical(object value){
            var dictionary=value as Dictionary<string,object>;
            if(dictionary!=null){var sorted=new SortedDictionary<string,object>(StringComparer.Ordinal);foreach(var pair in dictionary)sorted[pair.Key]=Canonical(pair.Value);return sorted;}
            var array=value as object[];return array==null?value:array.Select(Canonical).ToArray();
        }
        static string MapState(Map map){var json=ProjectJson.Create();return json.Serialize(Canonical(json.DeserializeObject(json.Serialize(map))));}
        public static byte[] ObjectBytes(List<Thing> things) {
            using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)) {
                foreach(Thing t in things) {
                    w.Write((byte)t.Flags);w.Write((byte)t.Type);w.Write((short)t.X);w.Write((short)t.Y);if(t.Type<6)w.Write((ushort)t.Angle);
                }
                w.Write((ushort)0);return ms.ToArray();
            }
        }
        internal bool CustomSpriteColumnsPending;
        public byte[] Compile(){bool demo=NativeDemoBuild.Needs(this),floors=NativeFloorBuild.Needs(this),packing=Project.CompactAssets,levelPacking=Project.PackedLevelAssets;try{if(floors){Project.CompactAssets=true;Project.PackedLevelAssets=true;}if(demo){Bin.Require(!RomLayout.SourceBuilt(Bytes),"Native demo playback is not mapped for this relocated DoomFX engine.");Project.CompactAssets=true;if(Project.CampaignSlots!=null&&!Project.RetailAssets)Project.PackedLevelAssets=true;}byte[] target=CompileCore();int repaired=NativeCompiler.RepairSolidDoorSegments(target),attacks=NativeAttackQueueSafety.Repair(target);if(repaired>0||attacks>0){Budget.DoorSegmentsRepaired+=repaired;Budget.StaleAttackQueuesRepaired+=attacks;Budget.EnginePatched+=attacks;WadConverter.Checksum(target);}byte[] finished=NativeFloorBuild.Finish(this,NativeDemoBuild.Finish(this,target));NativeProjectileCatalog.ValidateInstalled(finished);XbandPractice.Finish(this,finished);PwadSectorGroups.Apply(this,finished);PwadViewSafety.Apply(this,finished);PwadViewPasses.Finish(this,finished);return MesenFx3Preview.Finish(this,finished);}finally{Project.CompactAssets=packing;Project.PackedLevelAssets=levelPacking;}}
        byte[] CompileCore() { NativeWorldColumnsRepacked=false;BuildProgress.Step(35,"Validating native project","Checking actors, sprite dimensions and engine ownership"); if(Project.ActorDraft!=null&&Project.ActorDraft.SceneryActors!=null&&Project.ActorDraft.SceneryActors.Any(t=>t!=0)){Project.ActorDraft.ApplySceneryMaps(Bytes,Project.Maps,ProjectSoundCount(Project.Audio));foreach(var map in Project.Maps)if(Project.CampaignSlots==null||Project.CampaignSlots.Contains(map.Slot))Validate(map);}if(AddedSoundRecompile.Needed(this)){var session=AddedSoundRecompile.Prepare(this);try{var compiled=session.Compile();EngineBlocks.Clear();EngineBlocks.AddRange(session.EngineBlocks.Select(b=>b.Snapshot()));return compiled;}finally{if(session.Budget!=null)Budget=session.Budget;}} NativeMessageAllocation.ValidateDraft(this,Project.Engine);AdditionalWeaponCompile.ValidateDraft(this,Project.Engine,Project.CustomSprites,Project.Audio);SpriteProjectExport.ValidateProject(this);NativeProjectileCatalog.ValidateDraft(this,Project.Engine,Project.CustomSprites,Project.Audio);ActorDeathSafety.Normalize(this);ActorDraftChanged();EngineBlocks.Clear();
            if(RomLayout.SourceBuilt(Bytes))return CompileSourceLayout();
            if(Project.RetailAssets){Bin.Require(Project.Maps.All(AssetMapMatches),"ROM-only asset projects preserve original maps. Start a separate level project to edit their geometry or properties.");var expanded=new byte[0x400000];for(int i=0;i<expanded.Length;i++)expanded[i]=255;Buffer.BlockCopy(Bytes,0,expanded,0,Bytes.Length);var space=ModifiedRom.Expansion(Bytes);Budget=new StorageSummary{Capacity=space.Sum(s=>s.Size)};NativeFloorBuild.Prepare(this,expanded,space);NativeDemoBuild.Prepare(this,expanded,space);WeaponChordAllocation.Prepare(this,expanded,space);LineTextWeaponLayerAllocation.Prepare(this,expanded,space);LineTextAllocation.Prepare(this,expanded,space);AutomapWeaponLayerAllocation.Prepare(this,expanded,space);NativeMessageAllocation.Prepare(this,expanded,space);AdditionalWeaponCompile.Prepare(this,expanded,space);if(Project.CampaignSlots!=null){ValidateCampaign(Project);CampaignStorage.OmitInactive(this,expanded,space);}if(Project.ActorDraft!=null&&Project.ActorDraft.SceneryActors!=null&&Project.ActorDraft.SceneryActors.Any(t=>t!=0))foreach(var map in CampaignStorage.Playable(Project))MapObjectStorage.Write(this,expanded,map,space);SpriteProjectExport.Before(this,expanded,space);BuildProgress.Step(48,"Encoding graphics","Packing textures, sprite columns, screens and tiles");GraphicsAssets.Apply(this,expanded,space);BuildProgress.Step(58,"Building audio","Allocating music sequences, instrument banks and BRR sound samples");AudioBuild.Apply(this,expanded,space,Resources);BuildProgress.Step(68,"Building text","Encoding story, credits, fonts and screen text");TextAssets.Apply(this,expanded,space);BuildProgress.Step(72,"Building engine logic","Validating and installing selected native behavior helpers");EnginePatches.Apply(this,expanded,space);SteppedEnemySettings.Prepare(this,expanded,space);ActorSoundCode.Apply(this,expanded,space);ActorDraftExport.Apply(this,expanded,space);ActorBehaviorExport.Apply(this,expanded,space);ActorProjectileExport.Apply(this,expanded,space);ActorRefireExport.Apply(this,expanded,space);ActorFollowupExport.Apply(this,expanded,space);ActorLedgeExport.Apply(this,expanded,space);ActorBlastExport.Apply(this,expanded,space);SteppedEnemySettings.Apply(this,expanded,space);SpriteProjectExport.After(this,expanded,space);if(AdditionalWeaponCompile.NeedsExport(this))AdditionalWeaponCompile.Apply(this,expanded,space);WeaponChordAllocation.Apply(this,expanded,space);NativeMessageAllocation.ValidateInstalled(expanded);if(Project.ActorDraft!=null&&(Project.ActorDraft.SourceTypes!=null||AdditionalActors!=null&&AdditionalActors.Pickups!=null&&AdditionalActors.Pickups.Length>0&&Project.ActorDraft.Actors.Count!=AdditionalActors.ActorCount))foreach(var map in CampaignStorage.Playable(Project)){Bin.Require(map.Things.Count(t=>t.Type==0)==1,"Actor replacement changes player starts.");MapObjectStorage.Write(this,expanded,map,space);}BuildProgress.Step(79,"Building automap","Preparing selected floor drawing mode and geometry");AutomapWeaponLayerAllocation.Apply(this,expanded,space);AutomapSectorSettings.Apply(this,expanded,space);LineTextAllocation.Apply(this,expanded,space);LineTextWeaponLayerAllocation.Apply(this,expanded,space);CpuRomPointers.Normalize(this,expanded,space);if(Project.CampaignSlots!=null)CampaignRoute.Apply(this,expanded);expanded[0x7fd7]=12;WadConverter.Checksum(expanded);if(Project.CompactAssets&&(!Project.ForceFourMiB||EngineStorage.RequiresPacking(this))){byte[] compact;BuildProgress.Step(84,"Packing ROM allocations","Fitting live assets and engine code into eligible SNES ROM banks");if(RomCompactor.TryCompactWithDiagnostics(this,expanded,out compact,null,space.Where(s=>s.Size>0&&s.Start>=0&&(long)s.Start+s.Size<=0x200000)))return compact;Bin.Require(!EngineStorage.RequiresPacking(this),"Engine data could not be placed in its required GSU ROM bank. Free more space or reduce imported assets. "+Budget.EnginePackingError);Bin.Require(Project.AllowExpandedAssets,"These edits do not fit a compatible 2 MiB ROM. Use smaller artwork, auto-fit samples or fewer music changes. You can also select a 4 MiB Super FX ROM for a compatible emulator. Mesen is recommended.");}return expanded;}
            bool soundStaging=Project.Audio!=null&&Project.Audio.Added!=null;bool expandedStage=IsModified||Project.ForceFourMiB||soundStaging||Project.PackedLevelAssets||NativeDemoBuild.Needs(this);byte[] target=expandedStage?Enumerable.Repeat((byte)255,0x400000).ToArray():(byte[])Bytes.Clone();if(expandedStage)Buffer.BlockCopy(Bytes,0,target,0,Bytes.Length);var graphicsSpace=expandedStage?ModifiedRom.Expansion(Bytes):new List<Section>();Budget=new StorageSummary{Capacity=graphicsSpace.Sum(s=>s.Size)};if(Project.CampaignSlots!=null)ValidateCampaign(Project);CampaignPlacement.WriteTables(this,target);ExpandedLevelSpace.Prepare(this,target,graphicsSpace);NativeFloorBuild.Prepare(this,target,graphicsSpace);NativeDemoBuild.Prepare(this,target,graphicsSpace);WeaponChordAllocation.Prepare(this,target,graphicsSpace);LineTextWeaponLayerAllocation.Prepare(this,target,graphicsSpace);LineTextAllocation.Prepare(this,target,graphicsSpace);AutomapWeaponLayerAllocation.Prepare(this,target,graphicsSpace);NativeMessageAllocation.Prepare(this,target,graphicsSpace);AdditionalWeaponCompile.Prepare(this,target,graphicsSpace);
            int expansionCapacity=graphicsSpace.Where(s=>s.Start>=0x200000).Sum(s=>s.Size);
            bool? sectorRebuild=AutomapSectorSettings.PrepareMapChanges(this,target,graphicsSpace);
            if(Project.CampaignSlots!=null){
                ValidateCampaign(Project);
                BuildProgress.Step(40,"Reserving campaign space","Keeping "+Project.CampaignSlots.Length+" selected maps and freeing unused map sections");
                if(PwadBankLayout.Uses(Project))PwadBankLayout.Prepare(this,target,graphicsSpace);
                else CampaignStorage.OmitInactive(this,target,graphicsSpace);
            }
            foreach(Map m in CampaignStorage.Playable(Project)) { BuildProgress.Step(40,"Compiling map data","E"+(m.Slot/9+1)+"M"+(m.Slot%9+1)+": BSP, collision, objects and platform tables");Validate(m); if(m.EditGeometry) {Section a=CampaignDataSpace.Geometry(this,m,target,graphicsSpace),b=CampaignDataSpace.Reserve(this,target,m,graphicsSpace);NativeBuildInfo info=NativeCompiler.Build(this,target,m);Budget.Capacity+=a.Size+b.Size;Budget.Maps+=info.GeometryBytes+info.DataBytes;if(!IsModified&&!PwadBankLayout.Uses(Project)){
                    CampaignStorage.ReleaseTail(this,target,graphicsSpace,a,info.GeometryBytes);
                    CampaignStorage.ReleaseTail(this,target,graphicsSpace,b,info.DataBytes);
                }continue;} if(m.NewRoom) { RoomCompiler.Build(this,target,m);continue; }
                int sp=Far(0x3566,m.Slot);
                for(int i=0;i<m.Sectors.Count;i++)WriteSector(target,sp+i*10,m.Sectors[i]);
                int fp=A(m.Slot,0x3530);
                foreach(Face f in m.Faces) { int p=fp+f.Offset; if(f.Solid)target[p+1]=(byte)f.Upper;else {target[p+2]=(byte)f.Upper;target[p+3]=(byte)f.Lower;} }
                
            }
            foreach(var editedMap in Project.Maps.Where(m=>!m.EditGeometry&&!m.NewRoom&&(Project.CampaignSlots==null||Project.CampaignSlots.Contains(m.Slot))))MapObjectStorage.Write(this,target,editedMap,graphicsSpace);
            PwadProjection.Install(this,target,graphicsSpace);
            int projection=PwadProjection.Address(target);
            SpriteProjectExport.Before(this,target,graphicsSpace);BuildProgress.Step(48,"Encoding graphics","Packing textures, sprite columns, screens and tiles");GraphicsAssets.Apply(this,target,graphicsSpace);BuildProgress.Step(58,"Building audio","Allocating music sequences, instrument banks and BRR sound samples");AudioBuild.Apply(this,target,graphicsSpace,Resources);BuildProgress.Step(68,"Building text","Encoding story, credits, fonts and screen text");TextAssets.Apply(this,target,graphicsSpace);BuildProgress.Step(72,"Building engine logic","Validating and installing selected native behavior helpers");EnginePatches.Apply(this,target,graphicsSpace);SteppedEnemySettings.Prepare(this,target,graphicsSpace);ActorSoundCode.Apply(this,target,graphicsSpace);ActorDraftExport.Apply(this,target,graphicsSpace);ActorBehaviorExport.Apply(this,target,graphicsSpace);ActorProjectileExport.Apply(this,target,graphicsSpace);ActorRefireExport.Apply(this,target,graphicsSpace);ActorFollowupExport.Apply(this,target,graphicsSpace);ActorLedgeExport.Apply(this,target,graphicsSpace);ActorBlastExport.Apply(this,target,graphicsSpace);SteppedEnemySettings.Apply(this,target,graphicsSpace);SpriteProjectExport.After(this,target,graphicsSpace);if(AdditionalWeaponCompile.NeedsExport(this))AdditionalWeaponCompile.Apply(this,target,graphicsSpace);WeaponChordAllocation.Apply(this,target,graphicsSpace);NativeMessageAllocation.ValidateInstalled(target);CpuRomPointers.Normalize(this,target,graphicsSpace);if(Project.CampaignSlots!=null){ValidateCampaign(Project);PwadBoss.Apply(this,target,graphicsSpace);CampaignRoute.Apply(this,target);}
            var boss=PwadBoss.Linked(target);
            BuildProgress.Step(79,"Building automap","Preparing selected floor drawing mode and geometry");AutomapWeaponLayerAllocation.Apply(this,target,graphicsSpace);AutomapSectorSettings.Apply(this,target,graphicsSpace,sectorRebuild);LineTextAllocation.Apply(this,target,graphicsSpace);LineTextWeaponLayerAllocation.Apply(this,target,graphicsSpace);
            PwadViewPasses.Reserve(this,target,graphicsSpace);
            if(Project.PackedLevelAssets&&Project.CompactAssets&&(!Project.ForceFourMiB||EngineStorage.RequiresPacking(this))){
                byte[] compact;BuildProgress.Step(84,"Packing edited levels and assets","Preserving campaign maps while fitting staged native assets and engine code");
                if(RomCompactor.TryCompactWithDiagnostics(this,target,out compact,null,graphicsSpace.Where(s=>s.Size>0&&s.Start>=0&&(long)s.Start+s.Size<=0x200000))){
                    if(projection!=0)PwadProjection.Verify(compact,projection);
                    if(boss!=null)Bin.Require(Bin.Matches(compact,boss.Start,Bin.Slice(target,boss.Start,boss.Size))&&PwadBoss.Linked(compact)!=null,"Packed data overlaps the boss floor program.");
                    return compact;
                }
                Bin.Require(!EngineStorage.RequiresPacking(this),"Engine data could not be placed in its required GSU ROM bank. Free more space or reduce imported assets. "+Budget.EnginePackingError);
                Bin.Require(Project.AllowExpandedAssets,"Edited levels and assets do not fit a compatible 2 MiB ROM. Reduce imports, or select a 4 MiB Super FX ROM for a compatible emulator. "+Budget.EnginePackingError);
            }
            // Modified map projects reserve expansion space while compiling,
            // but an untouched 2 MiB input (or an in-place edit) need not grow.
            // Keep the expansion if any asset actually used it. Existing 4 MiB
            // inputs retain their size; explicit asset-build policy is above.
            if(IsModified&&Bytes.Length==0x200000&&graphicsSpace.Where(s=>s.Start>=0x200000).Sum(s=>s.Size)==expansionCapacity&&target.Skip(0x200000).All(v=>v==255)){
                Array.Resize(ref target,0x200000);
                Budget.Capacity-=expansionCapacity;
            }
            if(projection!=0)PwadProjection.Verify(target,projection);
            if(!IsModified&&soundStaging&&target.Length==0x400000&&target.Skip(0x200000).All(v=>v==255))Array.Resize(ref target,0x200000);if(IsModified||soundStaging){target[0x7fd7]=(byte)(target.Length==0x200000?11:12);WadConverter.Checksum(target);}else if((Project.Texts.Any(t=>t.Id==MapNames.TextId)||(Project.Engine!=null&&Project.Engine.Any)))WadConverter.Checksum(target);EnemyContactAllocation.Check(target);PlayerDamageEffectsAllocation.Check(target);Budget.OutputBytes=target.Length;Budget.ReusableFree=Math.Max(0,Budget.Capacity-Budget.Maps-Budget.Graphics-Budget.Music-Budget.Sounds-Budget.EngineAllocated);return target;
        }
        public static void WriteSector(byte[] b,int p,Sector s) { b[p]=(byte)(s.Type*4);b[p+1]=(byte)s.Darkness;b[p+2]=(byte)s.NeighborDarkness;Bin.W16(b,p+3,s.Floor);Bin.W16(b,p+5,s.Ceiling);b[p+7]=(byte)s.FloorTexture;b[p+8]=(byte)s.CeilingTexture;b[p+9]=(byte)s.Tag; }
        static void ValidateCampaign(Project p){if(p.CampaignSlots==null)return;Bin.Require(p.CampaignSlots.Length>0&&p.CampaignSlots.Length<=27&&p.CampaignSlots.Distinct().Count()==p.CampaignSlots.Length&&p.CampaignSlots.All(slot=>p.Maps.Any(m=>m.Slot==slot)),"Invalid campaign slot sequence.");Bin.Require(p.CampaignSlots[0]==0||!p.CampaignSlots.Skip(1).Contains(0),"E1M1 is reserved for the first campaign map.");}
        public void SaveProject(string path) { BuildProgress.Step(90,"Saving editable project",System.IO.Path.GetFileName(path)+": native maps, staged assets and settings"); NativeMessageAllocation.ValidateDraft(this,Project.Engine);AdditionalWeaponCompile.ValidateDraft(this,Project.Engine,Project.CustomSprites,Project.Audio);SpriteProjectExport.ValidateProject(this);NativeProjectileCatalog.ValidateDraft(this,Project.Engine,Project.CustomSprites,Project.Audio);NativeMessageAllocation.ValidateDraft(this,Project.Engine);AdditionalWeaponCompile.ValidateDraft(this,Project.Engine,Project.CustomSprites,Project.Audio);Project.Version=Project.CustomSprites==null?1:2;ValidateActorDraft(Project.ActorDraft??ActorProjectDraft.Import(Bytes),Project.Maps);if(ToolsProject.IsPath(path)){var shared=File.Exists(path)?ToolsProject.Read(path):new ToolsProject{BaseRomPath=PathName,BaseRomSha256=SourceHash};shared.CaptureNative(this);shared.Save(path);}else Bin.Atomic(path,System.Text.Encoding.UTF8.GetBytes(Serialize(Project))); }
        public void LoadProject(string path) {
            if(ToolsProject.IsPath(path)){var shared=ToolsProject.Read(path);Bin.Require(shared.Native!=null,"This shared project does not yet contain editable native maps.");LoadProjectData(shared.Native);return;}
            var json=ProjectJson.Create();
            LoadProjectData(json.Deserialize<Project>(File.ReadAllText(path)));
        }
        public void LoadProjectData(Project p) {
            Bin.Require(p!=null && (p.Version==1||p.Version==2&&p.CustomSprites!=null) && p.Maps!=null,"Invalid or incompatible DoomSNESed project.");
            Bin.Require(p.SourceSha256==SourceHash,"This project belongs to a different base ROM. Open the exact ROM used when the project was saved, or open your exported .sfc with Open ROM to edit it directly.");
            CampaignPlacement.Validate(p);
            var expected=new HashSet<int>(Project.Maps.Select(x=>CampaignPlacement.Physical(Project,x.Slot)));
            if(ExpandedCampaign.Uses(Project)||PwadBankLayout.Uses(Project))expected.RemoveWhere(i=>CampaignStorage.Empty(Bytes,i));
            if(ExpandedCampaign.Uses(p)||PwadBankLayout.Uses(p)){
                Bin.Require(!IsModified&&p.CampaignSlots!=null,"Expanded PWAD projects need the original USA ROM.");
                foreach(int slot in p.CampaignSlots){
                    Bin.Require(slot>=0&&slot<27,"Invalid expanded map position.");
                    expected.Add(CampaignPlacement.Physical(p,slot));
                }
            }
            Bin.Require(p.Maps.Count==expected.Count,"This project's map list is incompatible with the loaded ROM.");
            Bin.Require(p.Maps.All(m=>m!=null&&m.Slot>=0&&m.Slot<27&&expected.Remove(CampaignPlacement.Physical(p,m.Slot))),"Invalid project map slots.");
            ExpandedCampaign.Validate(this,p);PwadBankLayout.Validate(this,p);
            var actorDraft=p.ActorDraft??ActorProjectDraft.Import(Bytes);if(p.CustomSprites!=null){p.CustomSprites.Validate();Bin.Require(!RomLayout.SourceBuilt(Bytes),"New sprite directories are not mapped for this relocated DoomFX engine.");Bin.Require((p.Graphics??new List<GraphicReplacement>()).All(g=>g!=null&&(g.Screen!=0||!g.Sprite||g.Id>=0&&g.Id<p.CustomSprites.Count)),"Staged sprite artwork references a frame outside this project.");}actorDraft.SpriteCount=p.CustomSprites==null?0:p.CustomSprites.Count;ValidateActorDraft(actorDraft,p.Maps,p.Audio??new AudioProject(),p.Engine);ValidateCampaign(p);foreach(Map m in p.Maps){if(m.EditGeometry||p.CampaignSlots!=null&&!p.CampaignSlots.Contains(m.Slot))GeometryTools.ValidateDraft(m);else Validate(m,actorDraft.Actors.Count,p.Engine);} NativeProjectileCatalog.ValidateDraft(this,p.Engine,p.CustomSprites,p.Audio);NativeMessageAllocation.ValidateDraft(this,p.Engine);AdditionalWeaponCompile.ValidateDraft(this,p.Engine,p.CustomSprites,p.Audio);Project.Maps.Clear();Project.Maps.AddRange(p.Maps);Project.Engine=p.Engine??new EngineSettings();Project.Texts=p.Texts??new List<TextReplacement>();Project.RetailAssets=p.RetailAssets;Project.PackedLevelAssets=p.PackedLevelAssets;Project.CompactAssets=p.CompactAssets;Project.ProtectImportedViews=p.ProtectImportedViews;Project.FastCrowdedViews=p.FastCrowdedViews;Project.ForceFourMiB=p.ForceFourMiB;Project.AllowExpandedAssets=p.AllowExpandedAssets||p.ForceFourMiB;Project.CampaignSlots=p.CampaignSlots;Project.Placement=p.Placement;Project.Graphics=p.Graphics??new List<GraphicReplacement>();Project.Audio=p.Audio??new AudioProject();Project.ActorDraft=actorDraft;Project.CustomSprites=p.CustomSprites;Project.Version=p.Version;
        }
        public void SavePatch(string path) { SavePatch(path,Compile()); }
        public void SavePatch(string path,byte[] target) {SavePatch(path,target,Project.CampaignSlots!=null);}
        public void SavePatch(string path,byte[] target,bool campaign) {BuildProgress.Step(94,"Saving campaign patch",System.IO.Path.GetFileName(path)+": native ROM differences and campaign metadata");
            Bin.Require(!RomLayout.SourceBuilt(Bytes),"This source-linked engine can be exported as an .sfc ROM for emulators/hardware. PreviewEngine patches require the original 1995 ROM layout.");
            using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)) {
                w.Write(System.Text.Encoding.ASCII.GetBytes(target.Length==0x400000?(IsModified?"DSEMOD6\0":"DSEMOD5\0"):(Project.CompactAssets||IsModified)&&target.Length==0x200000?"DSEAST7\0":IsModified?"DSEMOD6\0":Project.RetailAssets?"DSEMOD5\0":(AudioBuild.HasAudio(Project)||MusicRoutes.Any(Project.Engine))?"DSEAUD4\0":(Project.Graphics!=null&&Project.Graphics.Count>0||Project.Texts!=null&&Project.Texts.Count>0||Project.Engine!=null&&Project.Engine.Any)?"DSEGFX3\0":campaign?"DSECNV2\0":"DSEMAP1\0"));w.Write(Bin.Hash(Cartridge));w.Write(Bin.Hash(target));
                var boundaries=new HashSet<int>(Sections.Where(s=>s.Size>0).SelectMany(s=>new[]{s.Start,s.Start+s.Size}).Concat(new[]{0xed652,0xeeb96,0xeebf6,0x1f37b8,0x1f32a8,0x1f32ac,0x1f3314,0x1f3566,0x1f356a,0x1f35d2,0x1f3782}));int count=0;for(int p=0;p<target.Length;) { if((p<Cartridge.Length?Cartridge[p]:(byte)255)==target[p]) {p++;continue;}int start=p++;while(p<target.Length&&!boundaries.Contains(p)&&(p<Cartridge.Length?Cartridge[p]:(byte)255)!=target[p])p++;count++; }
                w.Write(count);
                for(int p=0;p<target.Length;) { if((p<Cartridge.Length?Cartridge[p]:(byte)255)==target[p]) {p++;continue;}int start=p++;while(p<target.Length&&!boundaries.Contains(p)&&(p<Cartridge.Length?Cartridge[p]:(byte)255)!=target[p])p++;w.Write(start);w.Write(p-start);w.Write(target,start,p-start); }
                w.Flush();Bin.Atomic(path,ms.ToArray());
            }
        }
        public Map MakeRoom(int slot,int width,int height) {
            Map template=Read(0);
            int wall=template.Faces.Where(f=>f.Solid).GroupBy(f=>f.Upper).OrderByDescending(g=>g.Count()).First().Key;
            int floor=template.Sectors.GroupBy(s=>s.FloorTexture).OrderByDescending(g=>g.Count()).First().Key;
            int ceiling=template.Sectors.Where(s=>s.CeilingTexture!=255).GroupBy(s=>s.CeilingTexture).OrderByDescending(g=>g.Count()).First().Key;
            Map m=new Map {Slot=slot,Name="E"+(slot/9+1)+"M"+(slot%9+1),NewRoom=true,RoomWidth=width,RoomHeight=height,RoomTexture=wall};
            m.Sectors.Add(new Sector {Floor=0,Ceiling=128,Darkness=32,NeighborDarkness=32,FloorTexture=floor,CeilingTexture=ceiling});
            m.Things.Add(new Thing {Type=0,Flags=0xef,Angle=0,X=0,Y=0});RoomCompiler.Layout(m);return m;
        }
    }
}
























