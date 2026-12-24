using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    internal enum MapCheck { Sight,Blast,Collision,Spawns }
    internal sealed class RayCrossing {
        internal int Line;
        internal double Fraction;
        internal string Obstruction;
    }
    internal sealed class SightCheck {
        internal int From,To,Bit=-1;
        internal bool Rejected;
        internal string Table;
        internal List<RayCrossing> Crossings;
        internal bool Visible {get{return From>=0&&To>=0&&!Rejected&&Crossings.All(c=>c.Obstruction==null);}}
    }
    internal sealed class BlastCheck {
        internal int MinRadius=Int32.MaxValue,MaxRadius;
        internal readonly List<int> Exposed=new List<int>(),Shielded=new List<int>();
        internal readonly Dictionary<int,int> Cover=new Dictionary<int,int>();
        internal int Beyond,Ignored;
    }

    // Read-only, per-selection analysis. No editor state or ROM memory is
    // changed. Recreate on map/history changes, never from a paint event.
    internal sealed class MapInspection {
        internal readonly Map Map;
        internal readonly Rom Rom;
        internal readonly MapActorBounds Bounds;
        internal readonly SpawnRoster Roster;
        internal readonly bool OpenDoors;
        readonly EngineSettings settings;
        readonly Dictionary<int,Face> faces;
        readonly HashSet<int> doors;
        readonly int[] ceilings;
        internal MapCollisionGrid Grid;
        internal MapInspection(Rom rom,Map map,int skill,int mode,bool openDoors){
            Bin.Require(map!=null&&map.Sectors.Count>0&&map.Walls.Count>0,"Draw a closed sector before inspecting the map.");
            Rom=rom;Map=map;OpenDoors=openDoors;
            settings=rom==null?new EngineSettings():rom.Project.Engine??new EngineSettings();
            Bounds=new MapActorBounds(rom==null?null:rom.Bytes,settings);
            Roster=new SpawnRoster(map,skill,mode);
            faces=map.Faces.ToDictionary(f=>f.Offset);
            doors=new HashSet<int>(Enumerable.Range(0,map.Sectors.Count).Where(i=>map.Sectors[i].Motion==SectorMotion.Door));
            if(map.EditGeometry)doors.UnionWith(NativeCompiler.DoorSectors(map));
            ceilings=map.Sectors.Select(s=>s.Ceiling).ToArray();
            foreach(var wall in map.Walls)Bin.Require(wall.Start>=0&&wall.Start<map.Vertices.Count&&wall.End>=0&&wall.End<map.Vertices.Count,
                "A linedef has an invalid vertex. Finish editing the geometry first.");
            if(openDoors)foreach(int sector in doors){
                int max=Int32.MaxValue;
                foreach(var f in faces.Values){
                    if(f.Solid||f.Far<0||f.Near<0||f.Near>=ceilings.Length||f.Far>=ceilings.Length)continue;
                    if(f.Near==sector)max=Math.Min(max,map.Sectors[f.Far].Ceiling-4);
                    if(f.Far==sector)max=Math.Min(max,map.Sectors[f.Near].Ceiling-4);
                }
                if(max<Int32.MaxValue)ceilings[sector]=Math.Max(ceilings[sector],max);
            }
        }
        internal Point Position(int actor){var t=Map.Things[actor];return new Point(t.X,t.Y);}
        internal int Sector(Point point){
            int s=GeometryTools.SectorAt(Map,point);return s>=Map.Sectors.Count?-1:s;
        }
        internal bool Monster(int actor){
            var t=Map.Things[actor];
            return (t.Type>=6&&t.Type<=14)||(t.Type>=49&&(t.Flags&64)!=0);
        }
        internal bool Flying(int type){
            if(Rom==null)return type==10||type==11;
            try{
                if(type>=6&&type<=14)return OriginalActorFlight.Get(settings,Rom.Bytes,EnemyEngine.Enemies[type-6],"enabled");
                return type>=49&&(Rom.Bytes[ActorObjectTables.DefinitionAddress(Rom.Bytes,type)]&4)!=0;
            }catch(System.IO.InvalidDataException){return type==10||type==11;}
        }
        bool CanDrop(int type){
            if(type==0)return true;
            if(Rom==null||type<6||type>14)return false;
            int value;
            if(settings.Values!=null&&settings.Values.TryGetValue(EnemyEngine.Key(EnemyEngine.Enemies[type-6],"ledgeDrop"),out value))return value!=0;
            return (EnemyLedges.Mask(Rom.Bytes)&(1<<(type-6)))!=0;
        }
        internal bool Target(int i){return Roster.Loaded(i)&&(Map.Things[i].Flags&0xa0)==0xa0;}
        internal byte[] Reject(out string source){
            int n=Map.Sectors.Count,bytes=(n*n+7)/8;
            if(Map.EditGeometry||Map.NewRoom||Rom==null){
                source=Map.OptimizeReject?"Rebuilt REJECT":"Empty REJECT";
                return Map.OptimizeReject?NativeCompiler.Reject(Map):new byte[bytes];
            }
            if(PwadSectorGroups.Installed(Rom.Bytes)){
                source="ROM sector groups";return PwadSectorGroups.Expand(PwadSectorGroups.Read(Rom,Map.Slot,n));
            }
            int start=Rom.A(Map.Slot,0x34fa),end=Rom.A(Map.Slot,0x3530);
            Bin.Require(start+bytes<=end&&end<=Rom.Bytes.Length,"REJECT data is shorter than its sector matrix.");
            source="ROM REJECT";return Bin.Slice(Rom.Bytes,start,bytes);
        }
        // Segment intersection parameter on the test ray. An endpoint
        // sitting on the wall is not itself an intervening obstruction.
        static double Fraction(Point a,Point b,Point c,Point d){
            long dx=b.X-a.X,dy=b.Y-a.Y,lx=d.X-c.X,ly=d.Y-c.Y;
            long det=dx*ly-dy*lx;
            if(det==0)return -1;
            double t=((c.X-a.X)*ly-(c.Y-a.Y)*lx)/(double)det;
            double u=((c.X-a.X)*dy-(c.Y-a.Y)*dx)/(double)det;
            return u>=0&&u<=1&&t>0&&t<1?t:-1;
        }
        bool Portal(int index,out Face f){
            var w=Map.Walls[index];
            return faces.TryGetValue(w.Face,out f)&&!f.Solid&&f.Near>=0&&f.Near<Map.Sectors.Count&&f.Far>=0&&f.Far<Map.Sectors.Count;
        }
        bool Solid(int i,Face f){
            var w=Map.Walls[i];
            if(doors.Contains(f.Near)||doors.Contains(f.Far)||(w.Flags&16)!=0){
                if(OpenDoors)return false;
                if(ceilings[f.Near]<=Map.Sectors[f.Near].Floor||ceilings[f.Far]<=Map.Sectors[f.Far].Floor)return true;
            }
            return !Map.EditGeometry&&(w.Flags&1)!=0;
        }
        // rlenemies2.a uses a 56-unit targeting height. The lower ray
        // starts 3/8 up the source. Its upper limit adds 3/8 plus another
        // 7/16 towards the target. An impassable rail alone allows sight.
        List<RayCrossing> Trace(Point a,Point b,int sourceZ,int targetZ,bool blast){
            var result=new List<RayCrossing>();
            for(int i=0;i<Map.Walls.Count;i++){
                var w=Map.Walls[i];
                double t=Fraction(a,b,Map.Vertices[w.Start],Map.Vertices[w.End]);
                if(t<0)continue;
                var hit=new RayCrossing{Line=i,Fraction=t};result.Add(hit);Face f;
                if(!Portal(i,out f))hit.Obstruction="Solid wall";
                else if(blast){
                    // _RLRDNode tests segment solidity and the mutable line
                    // bit only. It does not consult the sight REJECT table.
                    if(Solid(i,f))hit.Obstruction="Solid line or closed door";
                }else{
                    int from=GeometryTools.Cross(Map.Vertices[w.Start],Map.Vertices[w.End],a)>0?f.Far:f.Near;
                    int to=from==f.Near?f.Far:f.Near;
                    int bottom=Math.Max(Map.Sectors[from].Floor,Map.Sectors[to].Floor);
                    int top=Math.Min(ceilings[from],ceilings[to]);
                    double low=sourceZ+21+(targetZ-sourceZ-21)*t,high=low+21+24*t;
                    if(top<=bottom)hit.Obstruction=doors.Contains(to)||doors.Contains(from)?"Closed door":"Closed opening";
                    else if(low>=ceilings[to])hit.Obstruction="Ceiling cuts sight";
                    else if(high<Map.Sectors[to].Floor)hit.Obstruction="Floor cuts sight";
                }
            }
            return result.OrderBy(x=>x.Fraction).ToList();
        }
        internal SightCheck Sight(Point a,Point b,int source,int target){
            var result=new SightCheck{From=Sector(a),To=Sector(b)};
            var reject=Reject(out result.Table);
            if(result.From>=0&&result.To>=0){
                // rlenemies.a _RLET2500 and rlinit.a SingleBitArray
                result.Bit=result.From*Map.Sectors.Count+result.To;
                result.Rejected=(reject[result.Bit>>3]&(1<<(result.Bit&7)))!=0;
            }
            int z1=result.From<0?0:Map.Sectors[result.From].Floor,z2=result.To<0?0:Map.Sectors[result.To].Floor;
            if(source>=0&&Flying(Map.Things[source].Type))z1+=32;
            if(target>=0&&Flying(Map.Things[target].Type))z2+=32;
            result.Crossings=Trace(a,b,z1,z2,false);
            return result;
        }
        internal BlastCheck Blast(Point at,bool bfg,int? overrideRadius){
            int radius=-1;
            if(overrideRadius.HasValue)radius=overrideRadius.Value;
            else if(!bfg&&Rom!=null&&NativeBlastSettings.Mode(settings,Rom.Bytes)==BlastRadiusMode.FixedMapUnits)
                radius=NativeBlastSettings.Radius(settings,Rom.Bytes);
            var result=new BlastCheck();
            for(int i=0;i<Map.Things.Count;i++){
                if(!Target(i))continue;
                var t=Map.Things[i];
                if(bfg&&t.Type==0){result.Ignored++;continue;}
                int extent=NativeBlastSettings.TargetRadius(radius,Roster.Address[i]);
                result.MinRadius=Math.Min(result.MinRadius,extent);result.MaxRadius=Math.Max(result.MaxRadius,extent);
                if(!bfg&&!NativeBlastSettings.InRange(extent,t.X-at.X,t.Y-at.Y)){result.Beyond++;continue;}
                var cover=Trace(at,Position(i),0,0,true).FirstOrDefault(hit=>hit.Obstruction!=null);
                if(cover==null)result.Exposed.Add(i);
                else{result.Shielded.Add(i);result.Cover[i]=cover.Line;}
            }
            if(result.MinRadius==Int32.MaxValue)result.MinRadius=result.MaxRadius=Math.Max(0,radius);
            return result;
        }
        static double Distance(Point point,Point a,Point b){
            double x=b.X-a.X,y=b.Y-a.Y,len=x*x+y*y;
            double t=len==0?0:Math.Min(1,Math.Max(0,((point.X-a.X)*x+(point.Y-a.Y)*y)/len));
            double dx=point.X-a.X-x*t,dy=point.Y-a.Y-y*t;
            return Math.Sqrt(dx*dx+dy*dy);
        }
        // rlmove4.a / rlmove5.a check upward step and clearance before
        // permitting the move. Standard walking enemies also test the drop.
        string Direction(int index,Point start,int height,bool flying,bool drop){
            var w=Map.Walls[index];Face f;
            if(!Portal(index,out f))return "Wall";
            if((w.Flags&8)!=0)return "Impassable";
            if(Solid(index,f))return "Solid / door";
            int from=GeometryTools.Cross(Map.Vertices[w.Start],Map.Vertices[w.End],start)>0?f.Far:f.Near;
            int to=from==f.Near?f.Far:f.Near;
            int floor=Map.Sectors[from].Floor,other=Map.Sectors[to].Floor;
            int clearance=Math.Min(ceilings[from],ceilings[to])-Math.Max(floor,other);
            if(clearance<height)return "Headroom "+clearance;
            if(!flying&&other-floor>24)return "Step +"+(other-floor);
            if(!flying&&!drop&&floor-other>24)return "Drop "+(floor-other);
            return null;
        }
        internal CollisionPath Movement(Point a,Point b,int type){
            if(Grid==null)Grid=new MapCollisionGrid(Rom,Map);
            int radius=Math.Max(1,Bounds.Diameter(type)/2);
            // The retail walking collision routines compare with a literal
            // 56 even for enemies whose billboard or targeting height differs.
            bool flying=Flying(type),drop=CanDrop(type);
            int height=flying?Math.Max(1,Bounds.Height(type)):56;
            var result=Grid.Trace(a,b,radius,height);
            foreach(int i in result.Lines){
                Wall w=Map.Walls[i];Point v=Map.Vertices[w.Start],z=Map.Vertices[w.End];
                bool crossing=Fraction(a,b,v,z)>=0;
                double clearance=crossing?0:Math.Min(Math.Min(Distance(v,a,b),Distance(z,a,b)),Math.Min(Distance(a,v,z),Distance(b,v,z)));
                string forward=Direction(i,a,height,flying,drop),back=Direction(i,b,height,flying,drop);
                if(forward==null&&back==null)continue;
                if(!crossing)result.Narrowest=Math.Min(result.Narrowest,clearance);
                if(clearance>=radius)continue;
                if(!crossing)result.Clearance.Add(i);
                if(forward!=null)result.Forward.Add(i,forward);
                if(back!=null)result.Backward.Add(i,back);
            }
            return result;
        }
    }
}
