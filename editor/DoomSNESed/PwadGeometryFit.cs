using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // All operations here run on imported, editable geometry only. Do not
    // change the user's input WAD, saved level edits or native ROM arrays.
    internal static class PwadGeometryFit {
        internal static Map Copy(Map source){
            return GeometryTools.CopyMap(source);
        }
        internal static void Compact(Map m) {
            var active=new HashSet<int>(m.Walls.SelectMany(w=>new[]{w.Face,w.BackFace}));
            m.Faces.RemoveAll(f=>!active.Contains(f.Offset));
            ConversionOptimizer.CompactFaceKeys(m);
            var vertices=new HashSet<int>(m.Walls.SelectMany(w=>new[]{w.Start,w.End}));
            int[] ids=new int[m.Vertices.Count];var points=new List<Point>();
            for(int i=0;i<ids.Length;i++)if(vertices.Contains(i)){
                ids[i]=points.Count;points.Add(m.Vertices[i]);
            }
            foreach(var w in m.Walls){w.Start=ids[w.Start];w.End=ids[w.End];}
            m.Vertices=points;
        }
        static int Root(int[] parent,int n){
            while(parent[n]!=n){parent[n]=parent[parent[n]];n=parent[n];}
            return n;
        }
        internal static void Remap(Map m,int[] parent,bool removeRedundant=true) {
            var roots=Enumerable.Range(0,parent.Length).Where(i=>parent[i]==i).ToArray();
            if(roots.Length==parent.Length)return;
            var ids=new int[parent.Length];
            for(int i=0;i<roots.Length;i++)ids[roots[i]]=i;
            foreach(var f in m.Faces){
                f.Near=ids[Root(parent,f.Near)];
                if(f.Far>=0)f.Far=ids[Root(parent,f.Far)];
            }
            if(removeRedundant)m.Walls.RemoveAll(w=>{
                Face f=GeometryTools.Front(m,w);
                return f.Near==f.Far&&Passive(w)&&(w.Flags&12)==0;
            });
            m.Sectors=roots.Select(i=>m.Sectors[i]).ToList();
            Compact(m);
        }

        // Untagged doors and step chains are dynamic even with sector type 0.
        // Match the native stair walk in NativeCompiler, including direction.
        internal static HashSet<int> Locked(Map m){
            var set=new HashSet<int>(NativeCompiler.DoorSectors(m));
            for(int i=0;i<m.Sectors.Count;i++){
                var s=m.Sectors[i];
                if(s.Tag!=0||s.Type!=0||s.Motion!=SectorMotion.None)set.Add(i);
            }
            foreach(var line in m.Walls.Where(w=>(w.Type==7||w.Type==8||w.Type==9)&&w.Tag>0)){
                int start=m.Sectors.FindIndex(s=>s.Tag==line.Tag);
                if(start<0)continue;
                if(line.Type==9){
                    int ring=PwadCompatibility.DonutRing(m,start);
                    if(ring>=0)set.Add(ring);
                    continue;
                }
                var chain=new HashSet<int>();
                int step=start;
                while(chain.Add(step)){
                    set.Add(step);
                    var next=m.Walls.FirstOrDefault(w=>GeometryTools.Near(m,w)==step&&GeometryTools.Far(m,w)>=0&&
                        !chain.Contains(GeometryTools.Far(m,w))&&m.Sectors[GeometryTools.Far(m,w)].FloorTexture==m.Sectors[start].FloorTexture);
                    if(next==null)break;
                    step=GeometryTools.Far(m,next);
                }
            }
            return set;
        }
        static HashSet<int> Held(Map m,HashSet<int> locked){
            // Keep the neighbors used by height lookups for mobile geometry.
            var result=new HashSet<int>(locked);
            foreach(var wall in m.Walls){
                var f=GeometryTools.Front(m,wall);
                if(f.Far<0||(wall.Flags&8)!=0)continue;
                if(locked.Contains(f.Near)&&m.Sectors[f.Near].Type==0)result.Add(f.Far);
                if(locked.Contains(f.Far)&&m.Sectors[f.Far].Type==0)result.Add(f.Near);
            }
            return result;
        }
        static List<int>[] Adjacent(Map m){
            var result=Enumerable.Range(0,m.Sectors.Count).Select(i=>new List<int>()).ToArray();
            foreach(var wall in m.Walls){
                var f=GeometryTools.Front(m,wall);
                if(f.Far<0||f.Far==f.Near)continue;
                result[f.Near].Add(f.Far);result[f.Far].Add(f.Near);
            }
            return result.Select(r=>r.Distinct().ToList()).ToArray();
        }
        static long[] Area(Map m) {
            var area=new long[m.Sectors.Count];
            foreach(var wall in m.Walls){
                var f=GeometryTools.Front(m,wall);
                var a=m.Vertices[wall.Start];var b=m.Vertices[wall.End];
                long cross=(long)a.Y*b.X-(long)a.X*b.Y;
                area[f.Near]+=cross;if(f.Far>=0)area[f.Far]-=cross;
            }
            return area.Select(v=>Math.Max(1L,Math.Abs(v))).ToArray();
        }
        static bool Tall(Sector s){return s.Ceiling-s.Floor>=56;}
        // DoomFX rlmove4.a and rlmove5.a reject a 25-unit upward step.
        // Keep both directions, including one-way drops, and low headroom.
        static int Travel(Sector a,Sector b){
            if(Math.Min(a.Ceiling,b.Ceiling)-Math.Max(a.Floor,b.Floor)<56)return 0;
            return (a.Floor-b.Floor<=24?1:0)|(b.Floor-a.Floor<=24?2:0);
        }
        static bool Same(Sector a,Sector b,int style){
            if(a.Floor!=b.Floor||a.Ceiling!=b.Ceiling||(a.CeilingTexture==255)!=(b.CeilingTexture==255))return false;
            if(style>=2)return true;
            return a.FloorTexture==b.FloorTexture&&a.CeilingTexture==b.CeilingTexture&&
                (style>0||a.Darkness==b.Darkness&&a.NeighborDarkness==b.NeighborDarkness);
        }
        // Non-contiguous loops can reference one static sector record. This
        // does not join any islands geometrically or consume an extra line.
        internal static void Share(Map m,int style) {
            if(m.Sectors.Count<=205&&style>0)return;
            var locked=Locked(m);
            int[] parent=Enumerable.Range(0,m.Sectors.Count).ToArray();
            var areas=Area(m);
            var ids=parent.Where(i=>!locked.Contains(i)).OrderByDescending(i=>areas[i]).ToArray();
            int left=m.Sectors.Count;
            foreach(int i in ids){
                if(parent[i]!=i)continue;
                foreach(int j in ids){
                    if(i==j||parent[j]!=j||!Same(m.Sectors[i],m.Sectors[j],style))continue;
                    if(style>0&&left<=205)break;
                    parent[j]=i;left--;
                }
            }
            Remap(m,parent);
        }

        // Combine the smaller plain surface with a neighboring larger one.
        // All of its remaining edges must retain the same legal traversal.
        internal static void Join(Map m,int floorStep,int ceilingStep,int style,bool campaign=false){
            var doors=campaign?new HashSet<int>(NativeCompiler.DoorSectors(m)):null;
            var adjacent=Adjacent(m);var area=Area(m);var locked=Locked(m);var held=Held(m,locked);
            int[] parent=Enumerable.Range(0,m.Sectors.Count).ToArray();
            foreach(int i in parent.Where(i=>!locked.Contains(i)).OrderBy(i=>area[i]).ToArray()){
                Sector a=m.Sectors[i];
                if(!Tall(a))continue;
                int chosen=-1;double cost=double.MaxValue;
                var neighbors=adjacent[i].Select(j=>Root(parent,j)).Where(j=>j!=i).Distinct().ToList();
                foreach(int j in neighbors){
                    if(locked.Contains(j))continue;
                    Sector target=m.Sectors[j];
                    int rise=Math.Abs(a.Floor-target.Floor),top=Math.Abs(a.Ceiling-target.Ceiling);
                    if(held.Contains(i)&&(rise+top>0)&&style<3||rise>floorStep||top>ceilingStep||Travel(a,target)!=3)continue;
                    if((campaign||style<2)&&(a.CeilingTexture==255)!=(target.CeilingTexture==255))continue;
                    if(style==0&&!Same(a,target,1))continue;
                    if(neighbors.Any(n=>{
                        var other=m.Sectors[n];
                        // A tagged platform may get its destination from any
                        // neighbor. Keep those heights. A door can tolerate
                        // changes beside it only if both approaches stay
                        // within step height and leave 56 + 4 units of space.
                        if(campaign&&locked.Contains(n)&&other.Type==0&&!doors.Contains(n)&&rise+top>0)return true;
                        if(style>=3&&locked.Contains(n)&&other.Floor==other.Ceiling&&
                            (target.Ceiling-(campaign?Math.Max(other.Floor,target.Floor):other.Floor)<60||
                             target.Floor-other.Floor>24||other.Floor-target.Floor>24))return true;
                        int old=Travel(a,other),now=Travel(target,other);
                        return style>=4?(old&now)!=old:old!=now;
                    }))continue;
                    double amount=rise*4+Math.Min(256,top)+(a.FloorTexture==target.FloorTexture?0:8)+
                        (a.CeilingTexture==target.CeilingTexture?0:4)+Math.Abs(a.Darkness-target.Darkness)/16.0+1.0/area[j];
                    if(amount<cost){cost=amount;chosen=j;}
                }
                if(chosen<0)continue;
                parent[i]=chosen;
                if(held.Contains(i))held.Add(chosen);
                area[chosen]+=area[i];adjacent[chosen].AddRange(neighbors);
            }
            Remap(m,parent);
        }

        // A freestanding high plinth or a thin, unreachable shelf may be
        // represented by its solid outline. Reject playable steps, drops
        // onto a lower floor, doors, actions, decorations with objects and
        // islands that carry any item or teleport destination.
        static bool Opening(Map m,IEnumerable<Wall> border,HashSet<int> group){
            // A narrow window above two lower floors can be a landing
            // reached by running across a gap. A height-only flood cannot
            // distinguish it from decoration. Keep through openings.
            int outside=-1;
            foreach(var wall in border){
                var f=GeometryTools.Front(m,wall);
                if(f.Far<0||(wall.Flags&8)!=0||group.Contains(f.Near)==group.Contains(f.Far))continue;
                int next=group.Contains(f.Near)?f.Far:f.Near;
                if(Travel(m.Sectors[f.Near],m.Sectors[f.Far])==0)continue;
                if(outside>=0&&next!=outside)return true;
                outside=next;
            }
            return false;
        }
        // Keep high window sills that can be reached from a facing
        // ledge across a short gap even when the floor below is too low.
        // Match edges from the lower sector's side so same-facing trim
        // and the adjacent sides of a single tower don't count as a jump.
        static bool Landing(Map m,List<Wall> border,HashSet<int> group){
            foreach(var wall in border){
                if((wall.Flags&8)!=0)continue;
                var face=GeometryTools.Front(m,wall);
                int from=group.Contains(face.Near)?face.Far:face.Near;
                int to=from==face.Near?face.Far:face.Near;
                if(from<0||Travel(m.Sectors[from],m.Sectors[to])==0)continue;
                var a=m.Vertices[face.Near==from?wall.Start:wall.End];
                var b=m.Vertices[face.Near==from?wall.End:wall.Start];
                double x=b.X-a.X,y=b.Y-a.Y;
                var mid=new Point((a.X+b.X)/2,(a.Y+b.Y)/2);
                foreach(var other in m.Walls){
                    if(other.BackFace<0||(other.Flags&8)!=0)continue;
                    var f=GeometryTools.Front(m,other);
                    if(f.Near!=from&&f.Far!=from)continue;
                    int launch=f.Near==from?f.Far:f.Near;
                    if(group.Contains(launch)||launch==from||m.Sectors[launch].Floor+24<m.Sectors[to].Floor||
                        !Tall(m.Sectors[launch]))continue;
                    var p=m.Vertices[f.Near==from?other.Start:other.End];
                    var q=m.Vertices[f.Near==from?other.End:other.Start];
                    double u=q.X-p.X,v=q.Y-p.Y;
                    if(x*u+y*v>=-0.7*Math.Sqrt((x*x+y*y)*(u*u+v*v)))continue;
                    if(Dist(p,q,mid)<=128||Dist(a,b,new Point((p.X+q.X)/2,(p.Y+q.Y)/2))<=128)return true;
                }
            }
            return false;
        }
        internal static void SolidTrim(Map m,int maxWidth) {
            var locked=Locked(m);
            var held=Held(m,locked);
            var faces=m.Faces.ToDictionary(f=>f.Offset);
            var edges=m.Sectors.Select(s=>new List<Wall>()).ToArray();
            foreach(var wall in m.Walls){
                var f=GeometryTools.Front(m,wall);
                edges[f.Near].Add(wall);
                if(f.Far>=0)edges[f.Far].Add(wall);
            }
            var drop=new HashSet<int>();
            foreach(var t in m.Things)locked.Add(GeometryTools.SectorAt(m,new Point(t.X,t.Y),faces));
            for(int i=0;i<m.Sectors.Count;i++){
                if(locked.Contains(i)||held.Contains(i)||edges[i].Count>16||edges[i].Count<3)continue;
                var s=m.Sectors[i];var lines=edges[i];
                if(lines.Any(w=>!Passive(w)||(w.Flags&4)!=0))continue;
                var points=lines.SelectMany(w=>new[]{m.Vertices[w.Start],m.Vertices[w.End]}).ToArray();
                var dx=points.Max(p=>p.X)-points.Min(p=>p.X);var dy=points.Max(p=>p.Y)-points.Min(p=>p.Y);
                if(Math.Min(dx,dy)>maxWidth&&Math.Max(dx,dy)>maxWidth*2)continue;
                bool ok=true;
                foreach(var line in lines){
                    var f=GeometryTools.Front(m,line);int n=f.Near==i?f.Far:f.Near;
                    if(n<0)continue;
                    if(n==i||drop.Contains(n)||s.Floor<=m.Sectors[n].Floor+24){ok=false;break;}
                }
                if(ok&&lines.Any(w=>w.BackFace>=0)&&!Opening(m,lines,new HashSet<int>{i}))drop.Add(i);
            }
            Fill(m,drop);
        }
        static void Fill(Map m,HashSet<int> drop){
            if(drop.Count==0)return;
            var remain=new List<Wall>();
            foreach(var w in m.Walls){
                var f=GeometryTools.Front(m,w);
                if(drop.Contains(f.Near)){
                    if(f.Far<0||drop.Contains(f.Far))continue;
                    int reverse=w.Face;
                    int start=w.Start;w.Start=w.End;w.End=start;
                    w.Face=w.BackFace;w.BackFace=reverse;f=GeometryTools.Front(m,w);
                }
                if(drop.Contains(f.Far)){
                    f.Upper=PwadWallRepair.Close(f,GeometryTools.Back(m,w));
                    f.Solid=true;f.Far=-1;
                    w.Flags|=1;w.BackFace=-1;
                }
                remain.Add(w);
            }
            m.Walls=remain;Compact(m);
            PwadCompatibility.RemoveUnused(m,new List<string>());
        }

        // Try coarser floor heights on long runs of static risers. Start at
        // a lower bound and propagate the 24-unit step constraints in both
        // directions. The original heights are a feasible upper bound. An
        // originally impassable drop must still exceed the step limit.
        internal static void Steps(Map m,int grid,int phase) {
            var locked=Locked(m);var held=Held(m,locked);
            var neighbors=Adjacent(m);
            int n=m.Sectors.Count;
            var floor=new int[n];
            for(int i=0;i<n;i++){
                var a=m.Sectors[i];
                floor[i]=a.Floor;
                if(held.Contains(i)||!Tall(a)||neighbors[i].Any(j=>Travel(a,m.Sectors[j])==0)||
                   !neighbors[i].Any(j=>a.Floor!=m.Sectors[j].Floor&&Travel(a,m.Sectors[j])==3))continue;
                floor[i]=Math.Max(-4096,a.Floor-((a.Floor-phase)%grid+grid)%grid);
            }
            var queue=new Queue<int>(Enumerable.Range(0,n));
            var pending=Enumerable.Repeat(true,n).ToArray();
            while(queue.Count>0){
                int i=queue.Dequeue();pending[i]=false;
                foreach(int j in neighbors[i]){
                    var a=m.Sectors[i];var b=m.Sectors[j];
                    int diff=b.Floor-a.Floor;
                    if(diff< -24)continue;
                    int lower=floor[i]+(diff>24?25:-24);
                    if(floor[j]>=lower)continue;
                    floor[j]=lower;
                    if(!pending[j]){pending[j]=true;queue.Enqueue(j);}
                }
            }
            for(int i=0;i<n;i++)m.Sectors[i].Floor=floor[i];
        }
        // Remove a bounded set of decorative shelves only if neither the
        // player nor a destination, object, trigger or moving sector can
        // enter it. Keep the exterior contour as real blocking walls.
        internal static void Islands(Map m,bool trimWindows=false){
            var held=Held(m,new HashSet<int>(Locked(m).Where(i=>m.Sectors[i].Type!=3||m.Sectors[i].Tag!=0||m.Sectors[i].Motion!=SectorMotion.None)));
            var all=new HashSet<int>(held);
            var faces=m.Faces.ToDictionary(f=>f.Offset);
            foreach(var t in m.Things)all.Add(GeometryTools.SectorAt(m,new Point(t.X,t.Y),faces));
            var enter=Enumerable.Range(0,m.Sectors.Count).Select(i=>new List<int>()).ToArray();
            foreach(var w in m.Walls){
                var f=GeometryTools.Front(m,w);
                var a=f.Near;var b=f.Far;
                if(!Passive(w)||(w.Flags&4)!=0){
                    all.Add(a);
                    // A remote door switch mounted on the front of a
                    // raised alcove can be kept as a solid switch wall.
                    bool raisedSwitch=b>=0&&(w.Type==61||w.Type==63)&&w.Tag>0&&
                        m.Sectors[b].Tag==0&&m.Sectors[b].Floor-m.Sectors[a].Floor>24&&
                        (w.Flags&4)==0;
                    if(b>=0&&!raisedSwitch)all.Add(b);
                }
                if(b<0||a==b||(w.Flags&8)!=0)continue;
                int t=Travel(m.Sectors[a],m.Sectors[b]);
                if((t&1)!=0)enter[b].Add(a);
                if((t&2)!=0)enter[a].Add(b);
            }
            all.Remove(-1);
            var q=new Queue<int>(all);
            while(q.Count>0)foreach(int j in enter[q.Dequeue()])if(all.Add(j))q.Enqueue(j);
            var drop=new HashSet<int>(Enumerable.Range(0,m.Sectors.Count).Where(i=>!all.Contains(i)));
            // Do not fill an entire disconnected room or an arbitrary
            // outdoor expanse. Only trim local clusters of small details.
            var neighbors=Adjacent(m);
            var seen=new HashSet<int>();
            foreach(int i in drop.ToArray())if(seen.Add(i)){
                var group=new HashSet<int>{i};
                q.Enqueue(i);
                while(q.Count>0)foreach(int j in neighbors[q.Dequeue()])if(drop.Contains(j)&&seen.Add(j)){
                    q.Enqueue(j);group.Add(j);
                }
                var border=m.Walls.Where(w=>{
                    var f=GeometryTools.Front(m,w);
                    return f.Far>=0&&(group.Contains(f.Near)!=group.Contains(f.Far));
                }).ToList();
                var points=border.SelectMany(w=>new[]{m.Vertices[w.Start],m.Vertices[w.End]}).ToArray();
                if(points.Length==0||(trimWindows?Landing(m,border,group):Opening(m,border,group))||Math.Min(points.Max(p=>p.X)-points.Min(p=>p.X),points.Max(p=>p.Y)-points.Min(p=>p.Y))>384)
                    drop.ExceptWith(group);
            }
            foreach(int i in drop)if(m.Sectors[i].Type==3)m.Sectors[i].Type=0;
            Fill(m,drop);
        }

        internal static double Dist(Point a,Point b,Point p) {
            double x=b.X-a.X,y=b.Y-a.Y;
            if(x==0&&y==0)return (p.Vec-a.Vec).GetLength();
            double f=Math.Min(1.0,Math.Max(0.0,((p.X-a.X)*x+(p.Y-a.Y)*y)/(x*x+y*y)));
            x=a.X-p.X+f*x;y=a.Y-p.Y+f*y;
            return Math.Sqrt(x*x+y*y);
        }
        // Keep room for a player to cross a walk-over trigger. Protecting
        // only its endpoints still allowed a deep pit to collapse into a
        // triangle with a working teleport line but no way to reach it.
        static List<Point> Approaches(Map m){
            var points=new List<Point>();
            foreach(var wall in m.Walls){
                if(wall.Type!=97&&wall.Type!=39&&wall.Type!=52)continue;
                Point a=m.Vertices[wall.Start],b=m.Vertices[wall.End];
                double dx=b.X-a.X,dy=b.Y-a.Y,length=Math.Sqrt(dx*dx+dy*dy);
                if(length<1)continue;
                int count=Math.Max(1,Math.Min(6,(int)Math.Ceiling(length/64)));
                for(int i=0;i<count;i++){
                    double f=(i+.5)/count;
                    foreach(int step in new[]{0,24,-24}){
                        points.Add(new Point((int)Math.Round(a.X+f*dx+step*dy/length),
                                             (int)Math.Round(a.Y+f*dy-step*dx/length)));
                    }
                }
            }
            return points;
        }
        // Avoid pinching a player-width corridor or shifting a solid line
        // through a pickup, player start or monster.
        static bool Narrow(Map m,Point a,Point b,Point c,List<Point> approaches){
            foreach(var p in approaches){
                if(Dist(a,c,p)+.01<Math.Min(20,Math.Min(Dist(a,b,p),Dist(b,c,p))))return true;
            }
            foreach(var t in m.Things){
                var p=new Point(t.X,t.Y);
                if(Dist(a,c,p)+.01<Math.Min(16,Math.Min(Dist(a,b,p),Dist(b,c,p))))return true;
            }
            foreach(var z in m.Walls){
                var f=GeometryTools.Front(m,z);
                if(f.Far>=0&&(z.Flags&8)==0&&Travel(m.Sectors[f.Near],m.Sectors[f.Far])==3)continue;
                Point u=m.Vertices[z.Start],v=m.Vertices[z.End];
                if(GeometryTools.Same(u,a)||GeometryTools.Same(v,a)||GeometryTools.Same(u,c)||GeometryTools.Same(v,c))continue;
                if((Dist(a,c,u)<34&&Math.Min(Dist(a,b,u),Dist(b,c,u))>=34)||
                   (Dist(a,c,v)<34&&Math.Min(Dist(a,b,v),Dist(b,c,v))>=34))return true;
            }
            return false;
        }
        static bool CanMove(Map m,List<Wall>[] inc,int from,int to,Wall edge,HashSet<int> locked,int mode,List<Point> approaches){
            var a=m.Vertices[from];var b=m.Vertices[to];
            if(inc[from].Count>4||inc[to].Count>5)return false;
            foreach(var line in inc[from]){
                if(!Passive(line))return false;
                if(line==edge)continue;
                int other=line.Start==from?line.End:line.Start;
                if(inc[to].Any(w=>w.Start==other||w.End==other))return false;
                var c=m.Vertices[other];
                if(Cross(a,b,c)==0){
                    if(!Within(b,c,a))return false;
                    continue;
                }
                var f=GeometryTools.Front(m,line);
                if(mode<2&&(locked.Contains(f.Near)||locked.Contains(f.Far)))return false;
                if(Cuts(m,b,a,c,to,from,other))return false;
                if((f.Far<0||(line.Flags&8)!=0||Travel(m.Sectors[f.Near],m.Sectors[f.Far])!=3)&&Narrow(m,b,a,c,approaches))return false;
            }
            return true;
        }
        internal static void Weld(Map m,int maxDistance,int mode){
            var locked=Locked(m);
            var inc=Enumerable.Range(0,m.Vertices.Count).Select(i=>new List<Wall>()).ToArray();
            var counts=new Dictionary<int,int>();
            foreach(var wall in m.Walls){
                inc[wall.Start].Add(wall);inc[wall.End].Add(wall);
                var f=GeometryTools.Front(m,wall);
                int k=Math.Min(f.Near,f.Far)*65536+Math.Max(f.Near,f.Far);
                int n;counts.TryGetValue(k,out n);counts[k]=n+1;
            }
            var candidates=m.Walls.Where(Passive).OrderBy(w=>(m.Vertices[w.Start].Vec-m.Vertices[w.End].Vec).GetLength()).ToArray();
            // A 16-unit door or recessed door track is often the
            // shortest wall in the room. Keep both jambs rectangular.
            var doors=Held(m,new HashSet<int>(NativeCompiler.DoorSectors(m)));
            var pinned=new HashSet<int>();
            var approaches=Approaches(m);
            foreach(var edge in candidates){
                var f=GeometryTools.Front(m,edge);
                if(doors.Contains(f.Near)||doors.Contains(f.Far))continue;
                int k=Math.Min(f.Near,f.Far)*65536+Math.Max(f.Near,f.Far);
                if(f.Far>=0&&counts[k]<=1)continue;
                int a=edge.Start,b=edge.End;
                if((m.Vertices[a].Vec-m.Vertices[b].Vec).GetLength()>maxDistance)continue;
                if(inc[a].Count<inc[b].Count){int x=a;a=b;b=x;}
                if(pinned.Contains(b)||!CanMove(m,inc,b,a,edge,locked,mode,approaches)){
                    int x=a;a=b;b=x;
                    if(pinned.Contains(b)||!CanMove(m,inc,b,a,edge,locked,mode,approaches))continue;
                }
                counts[k]--;
                m.Walls.Remove(edge);inc[a].Remove(edge);inc[b].Remove(edge);
                foreach(var adj in inc[b]){
                    if(adj.Start==b)adj.Start=a;else adj.End=a;
                    inc[a].Add(adj);
                }
                pinned.Add(a);inc[b].Clear();
            }
            Compact(m);
        }
        static bool Within(Point a,Point b,Point p) {
            return p.X>=Math.Min(a.X,b.X)&&p.X<=Math.Max(a.X,b.X)&&p.Y>=Math.Min(a.Y,b.Y)&&p.Y<=Math.Max(a.Y,b.Y);
        }
        static long Cross(Point a,Point b,Point c){return GeometryTools.Cross(a,b,c);}
        internal static bool Inside(Point a,Point b,Point c,Point p){
            long u=Cross(a,b,p),v=Cross(b,c,p),w=Cross(c,a,p);
            return u>=0&&v>=0&&w>=0||u<=0&&v<=0&&w<=0;
        }
        static bool Cuts(Map m,Point a,Point b,Point c,int first,int mid,int last){
            // Never strand an object, erase a neighboring corner or run a
            // replacement edge through another linedef.
            if(m.Things.Any(t=>Inside(a,b,c,new Point(t.X,t.Y))))return true;
            for(int i=0;i<m.Vertices.Count;i++)
                if(i!=first&&i!=mid&&i!=last&&Inside(a,b,c,m.Vertices[i]))return true;
            foreach(var w in m.Walls){
                if(w.Start==first&&w.End==last||w.End==first&&w.Start==last)return true;
                if(w.Start==first||w.End==first||w.Start==last||w.End==last)continue;
                var d=m.Vertices[w.Start];var e=m.Vertices[w.End];
                if(Math.Sign(Cross(a,c,d))*Math.Sign(Cross(a,c,e))<0&&Math.Sign(Cross(d,e,a))*Math.Sign(Cross(d,e,c))<0)return true;
            }
            return false;
        }
        static bool Passive(Wall w){return w.Type==0&&w.Tag==0&&w.TextTrigger==null;}
        // Join matching two-sided portals as well as solid walls. Once
        // visual concessions are enabled, a continuous stretch can use the
        // same texture even if the original had offsets or a small trim.
        internal static void Straighten(Map m,int tolerance,int style) {
            bool changed;
            var locked=Locked(m);
            var approaches=Approaches(m);
            do{
                changed=false;
                var incident=Enumerable.Range(0,m.Vertices.Count).Select(i=>new List<Wall>()).ToArray();
                foreach(var line in m.Walls){incident[line.Start].Add(line);incident[line.End].Add(line);}
                var removed=new HashSet<Wall>();
                foreach(var pair in incident){
                    if(pair.Count!=2)continue;
                    Wall a=pair[0],b=pair[1];
                    if(removed.Contains(a)||removed.Contains(b)||(a.Flags!=b.Flags&&(a.BackFace>=0||b.BackFace>=0||((a.Flags^b.Flags)&~8)!=0))||(!Passive(a)||!Passive(b))&&!(style>=2&&a.Type==b.Type&&a.Tag==b.Tag&&a.Type==22))continue;
                    if(a.End!=b.Start){Wall swap=a;a=b;b=swap;}
                    if(a.End!=b.Start||a.Start==b.End)continue;
                    Face af=GeometryTools.Front(m,a),bf=GeometryTools.Front(m,b);
                    if(af.Near!=bf.Near||af.Far!=bf.Far)continue;
                    if(style==0&&(af.Upper!=bf.Upper||af.Lower!=bf.Lower||a.OffsetY!=b.OffsetY))continue;
                    Point p=m.Vertices[a.Start],q=m.Vertices[a.End],s=m.Vertices[b.End];
                    long cross=Cross(p,q,s);
                    if(cross==0){
                        if((long)(q.X-p.X)*(s.X-q.X)+(long)(q.Y-p.Y)*(s.Y-q.Y)<=0)continue;
                    }else{
                        if(tolerance==0||style<2&&(locked.Contains(af.Near)||locked.Contains(af.Far)))continue;
                        double distance=Math.Abs(cross)/(s.Vec-p.Vec).GetLength();
                        // A long shortcut across a stair's outer edge
                        // can cut off its landing even with a clear line.
                        if(distance>tolerance||distance>80&&af.Far<0&&locked.Contains(af.Near)||
                           Cuts(m,p,q,s,a.Start,a.End,b.End)||
                           ((af.Far<0||(a.Flags&8)!=0||Travel(m.Sectors[af.Near],m.Sectors[af.Far])!=3)&&Narrow(m,p,q,s,approaches)))continue;
                    }
                    a.End=b.End;removed.Add(b);changed=true;
                }
                if(changed){m.Walls.RemoveAll(removed.Contains);Compact(m);}
            }while(changed);
        }
    }
}
