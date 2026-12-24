using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    internal enum SpawnStatus { MissingSkill, MultiplayerOnly, Hidden, Loaded, Extra, Full, Start }

    // _RILO2100.._RILO2600, including the regular-first order imposed by
    // XbandPractice.Finish if multiplayer extras would displace normal actors.
    internal sealed class SpawnRoster {
        internal const int MovableLimit=84,FixedLimit=180;
        internal readonly SpawnStatus[] Status;
        internal readonly int[] Address;
        internal readonly int Skill,Mode;
        internal int Fixed,Movable,Extra,Skipped,SkippedExtra,Starts;
        internal bool Loaded(int index){return Status[index]==SpawnStatus.Loaded||Status[index]==SpawnStatus.Extra;}
        internal SpawnRoster(Map map,int skill,int mode){
            Bin.Require(skill>=0&&skill<=2&&mode>=0&&mode<=5,"Choose a skill group and valid practice rules.");
            Skill=skill;Mode=mode;
            Status=new SpawnStatus[map.Things.Count];Address=new int[Status.Length];
            bool reorder=mode!=0&&XbandPractice.ExtraOverflow(map.Things
                .Where(t=>(t.Flags&16)==0||XbandPractice.Includes(mode,t.Type))
                .Select(t=>(int)t.Flags)).Any(n=>n>0);
            for(int pass=0;pass<(reorder?2:1);pass++)for(int i=0;i<map.Things.Count;i++){
                Thing t=map.Things[i];
                bool mp=(t.Flags&16)!=0,moving=(t.Flags&64)!=0;
                if(reorder&&mp!=(pass!=0))continue;
                if((t.Flags&(1<<skill))==0){Status[i]=SpawnStatus.MissingSkill;continue;}
                if(t.Type==4&&mp){Starts++;Status[i]=SpawnStatus.Start;continue;}
                if(mp&&!XbandPractice.Includes(mode,t.Type)){Status[i]=SpawnStatus.MultiplayerOnly;continue;}
                if((mode&4)!=0&&moving&&t.Type!=0){Status[i]=SpawnStatus.Hidden;continue;}
                if(moving?Movable>=MovableLimit:Fixed>=FixedLimit){
                    Status[i]=SpawnStatus.Full;Skipped++;if(mp)SkippedExtra++;continue;
                }
                Status[i]=mp?SpawnStatus.Extra:SpawnStatus.Loaded;
                if(mp)Extra++;
                // rlobjects.a _RILO2200, rloSize=38 and rloSize0=8.
                Address[i]=moving?0x5a8e+38*Movable++:0x6966+8*Fixed++;
            }
        }
    }

    // Native object dimensions are in map units, independent of sprite size.
    // Cache them per inspection. Looking up an extended actor table repeatedly
    // would otherwise validate it for every object on every mouse move.
    internal sealed class MapActorBounds {
        readonly Dictionary<int,int> diameters=new Dictionary<int,int>(),heights=new Dictionary<int,int>();
        readonly byte[] image;
        readonly EngineSettings settings;
        internal MapActorBounds(byte[] image,EngineSettings settings){this.image=image;this.settings=settings;}
        internal int Diameter(int type){return Read(type,false);}
        internal int Height(int type){return Read(type,true);}
        int Read(int type,bool height){
            var cache=height?heights:diameters;
            int value;
            if(cache.TryGetValue(type,out value))return value;
            if(type==0)return height?56:32;
            try{
                if(image==null||image.Length<0x200000||RomLayout.SourceBuilt(image))value=height?56:40;
                else if(type>=6&&type<=14&&settings!=null)value=ActorCollisionSettings.Get(settings,image,type,height);
                else value=image[ActorObjectTables.DefinitionAddress(image,type)+(height?3:2)];
            }catch(System.IO.InvalidDataException){
                // An unsaved additional actor can precede its table. Allow for
                // the largest supported body until its real bounds are known.
                value=height?128:192;
            }
            return cache[type]=value;
        }
    }

    // In solo play the original player object is kept. Only its initial
    // X/Y/angle change. No second mover is added to the native object arrays.
    internal sealed class SoloStartChecks {
        readonly Map map;
        readonly Dictionary<int,Face> faces;
        readonly MapActorBounds bounds;
        readonly HashSet<int> damage=new HashSet<int>{4,5,7,11,16};
        internal SoloStartChecks(Map map,byte[] image,EngineSettings settings){
            this.map=map;bounds=new MapActorBounds(image,settings);
            faces=map.Faces.ToDictionary(f=>f.Offset);
            if(image!=null&&image.Length>=0x200000&&!RomLayout.SourceBuilt(image)){
                foreach(int action in NativeSectorActions.Slots){
                    try{if(NativeSectorActions.Get(settings,image,action,"damage")!=0)damage.Add(action);}
                    catch(System.IO.InvalidDataException){damage.Add(action);}
                }
            }
        }
        // Test a square footprint against a segment. This includes endpoints,
        // diagonal walls and the short edge across the mouth of a narrow gap.
        internal static bool Touches(Point a,Point b,int x,int y,int radius){
            if(Math.Max(a.X,b.X)<=x-radius||Math.Min(a.X,b.X)>=x+radius||
               Math.Max(a.Y,b.Y)<=y-radius||Math.Min(a.Y,b.Y)>=y+radius)return false;
            long dx=b.X-a.X,dy=b.Y-a.Y;
            if(dx==0&&dy==0)return true;
            return Math.Abs(dx*(y-a.Y)-dy*(x-a.X))<(Math.Abs(dx)+Math.Abs(dy))*radius;
        }
        internal string Ground(Thing spot){
            if(spot.Type!=4||(spot.Flags&16)==0)return "Expected a multiplayer deathmatch marker";
            int sector=GeometryTools.SectorAt(map,new Point(spot.X,spot.Y));
            if(sector<0||sector>=map.Sectors.Count)return "Outside the map";
            Sector floor=map.Sectors[sector];
            if(floor.Ceiling-floor.Floor<56)return "Less than 56 units of headroom";
            if(damage.Contains(floor.Type))return "Damaging floor";
            for(int i=0;i<map.Walls.Count;i++){
                Wall wall=map.Walls[i];
                if(!Touches(map.Vertices[wall.Start],map.Vertices[wall.End],spot.X,spot.Y,16))continue;
                Face f;
                if(!faces.TryGetValue(wall.Face,out f)||f.Solid||f.Far<0||f.Near<0||
                   f.Far>=map.Sectors.Count||f.Near>=map.Sectors.Count||(wall.Flags&8)!=0)
                    return "Too close to solid line "+i;
                var a=map.Sectors[f.Near];var b=map.Sectors[f.Far];
                if(Math.Min(a.Ceiling,b.Ceiling)-Math.Max(a.Floor,b.Floor)<56||Math.Abs(a.Floor-b.Floor)>24)
                    return "Blocked opening at line "+i;
            }
            return null;
        }
        internal string Occupied(Thing spot,SpawnRoster roster){
            if((spot.Flags&(1<<roster.Skill))==0)return "Disabled at this skill";
            for(int i=0;i<map.Things.Count;i++){
                Thing t=map.Things[i];
                if(!roster.Loaded(i)||t.Type==0||(t.Flags&8)==0)continue;
                int spacing=16+(bounds.Diameter(t.Type)+1)/2;
                if(Math.Abs(spot.X-t.X)<spacing&&Math.Abs(spot.Y-t.Y)<spacing)
                    return "Overlaps solid object "+i;
            }
            return null;
        }
        internal byte[] Masks(int mode){
            var roster=Enumerable.Range(0,3).Select(s=>new SpawnRoster(map,s,mode)).ToArray();
            var masks=new List<byte>();
            foreach(Thing spot in map.Things.Where(t=>t.Type==4)){
                int mask=0;
                if(Ground(spot)==null)for(int s=0;s<3;s++)if(Occupied(spot,roster[s])==null)mask|=1<<s;
                masks.Add((byte)mask);
            }
            return masks.ToArray();
        }
    }
}
