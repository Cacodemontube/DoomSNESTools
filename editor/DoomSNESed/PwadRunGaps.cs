using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // At a low simulation rate it is possible to lose more than a full
    // step of height in the air between two roofs in a PC map. Fit only
    // short, opposing, axis-aligned gaps over a shared open area. Retain
    // the lower route, all heights, special lines and object locations.
    internal static class PwadRunGaps {
        sealed class Edge {
            public Wall Line;
            public int Low,High,Axis,At,From,To,Dir;
        }
        static int Pos(Point p,int axis){return axis==0?p.X:p.Y;}
        static Point Move(Point p,int axis,int d){
            return new Point(p.X+(axis==0?d:0),p.Y+(axis==1?d:0));
        }
        static IEnumerable<Edge> Ledges(Map m,HashSet<int> locked){
            foreach(var wall in m.Walls){
                if(wall.BackFace<0||wall.Type!=0||wall.Tag!=0||wall.TextTrigger!=null||(wall.Flags&12)!=0)continue;
                int a=GeometryTools.Near(m,wall),b=GeometryTools.Far(m,wall);
                Point p=m.Vertices[wall.Start],q=m.Vertices[wall.End];
                if(m.Sectors[a].Floor>m.Sectors[b].Floor){
                    int tmp=a;a=b;b=tmp;
                    Point t=p;p=q;q=t;
                }
                var low=m.Sectors[a];var high=m.Sectors[b];
                if(locked.Contains(a)||high.Floor-low.Floor<96||
                   Math.Min(high.Ceiling,low.Ceiling)-high.Floor<56)continue;
                if(p.X!=q.X&&p.Y!=q.Y)continue;
                int axis=p.X==q.X?0:1,u=Pos(p,1-axis),v=Pos(q,1-axis);
                if(Math.Abs(u-v)<48)continue;
                yield return new Edge{Line=wall,Low=a,High=b,Axis=axis,At=Pos(p,axis),
                    From=Math.Min(u,v),To=Math.Max(u,v),Dir=Math.Sign(v-u)*(axis==0?1:-1)};
            }
        }
        // The two short jambs beside a recessed sill may slope when
        // its edge moves. Reject any sweep across a vertex or object,
        // and any squeeze of an existing player-width corridor.
        static bool ClearCorner(Map m,Point old,Point moved,Point fixedEnd,Wall[] local){
            foreach(var t in m.Things){
                var p=new Point(t.X,t.Y);
                if(PwadGeometryFit.Inside(old,moved,fixedEnd,p)||
                   PwadGeometryFit.Dist(moved,fixedEnd,p)+.01<Math.Min(16,PwadGeometryFit.Dist(old,fixedEnd,p)))return false;
            }
            foreach(var other in m.Walls){
                if(local.Contains(other))continue;
                Point a=m.Vertices[other.Start],b=m.Vertices[other.End];
                if(GeometryTools.Same(a,fixedEnd)||GeometryTools.Same(b,fixedEnd))continue;
                if(PwadGeometryFit.Inside(old,moved,fixedEnd,a)||PwadGeometryFit.Inside(old,moved,fixedEnd,b)||
                    PwadGeometryFit.Dist(a,b,moved)+.01<Math.Min(34,PwadGeometryFit.Dist(a,b,old)))return false;
                if(Math.Sign(GeometryTools.Cross(moved,fixedEnd,a))*Math.Sign(GeometryTools.Cross(moved,fixedEnd,b))<0&&
                   Math.Sign(GeometryTools.Cross(a,b,moved))*Math.Sign(GeometryTools.Cross(a,b,fixedEnd))<0)return false;
            }
            return true;
        }
        static bool Extend(Map m,Edge ledge,int d,HashSet<int> locked){
            if(locked.Contains(ledge.High))return false;
            var w=ledge.Line;
            var a=m.Vertices[w.Start];var b=m.Vertices[w.End];
            var p=Move(a,ledge.Axis,d);var q=Move(b,ledge.Axis,d);
            if(Math.Abs(p.X)>8192||Math.Abs(p.Y)>8192||Math.Abs(q.X)>8192||Math.Abs(q.Y)>8192)return false;
            var incident=m.Walls.Where(t=>t.Start==w.Start||t.End==w.Start||t.Start==w.End||t.End==w.End).ToArray();
            if((incident.Length!=3&&incident.Length!=5)||incident.Any(t=>t.Type!=0||t.Tag!=0||t.TextTrigger!=null||(t.Flags&4)!=0))return false;
            var frame=incident.Length==5;
            if(frame&&(Math.Abs(d)>16||ledge.To-ledge.From>128))return false;
            if(frame)foreach(int end in new[]{w.Start,w.End}){
                var sides=incident.Where(t=>t!=w&&(t.Start==end||t.End==end)).ToArray();
                if(sides.Length!=2||GeometryTools.Near(m,sides[0])==GeometryTools.Near(m,sides[1]))return false;
            }
            foreach(var v in incident.Where(t=>t!=w)){
                var f=GeometryTools.Front(m,v);
                if(frame){
                    if(!f.Solid||(f.Near!=ledge.High&&f.Near!=ledge.Low))return false;
                }else if(!((f.Near==ledge.High&&f.Far==ledge.Low)||(f.Near==ledge.Low&&f.Far==ledge.High)))return false;
                var u=m.Vertices[v.Start];var tail=m.Vertices[v.End];
                bool start=v.Start==w.Start||v.Start==w.End;
                var old=start?u:tail;var other=start?tail:u;
                if(frame){
                    Point moved=Move(old,ledge.Axis,d);
                    if(!ClearCorner(m,old,moved,other,incident))return false;
                    int side=Pos(old,1-ledge.Axis)==ledge.From?-1:1;
                    if((Pos(other,1-ledge.Axis)-Pos(old,1-ledge.Axis))*side<64||
                       (Pos(other,ledge.Axis)-ledge.At)*ledge.Dir>0)return false;
                }else if(Pos(u,1-ledge.Axis)!=Pos(tail,1-ledge.Axis)||
                         (Pos(other,ledge.Axis)-ledge.At)*ledge.Dir>=0)return false;
            }
            int x0=Math.Min(a.X,q.X),x1=Math.Max(a.X,q.X),y0=Math.Min(a.Y,q.Y),y1=Math.Max(a.Y,q.Y);
            if(m.Things.Any(t=>t.X>=x0&&t.X<=x1&&t.Y>=y0&&t.Y<=y1))return false;
            foreach(var v in m.Walls){
                if(incident.Contains(v))continue;
                var u=m.Vertices[v.Start];var tail=m.Vertices[v.End];
                if(Math.Min(u.X,tail.X)<=x1&&Math.Max(u.X,tail.X)>=x0&&
                   Math.Min(u.Y,tail.Y)<=y1&&Math.Max(u.Y,tail.Y)>=y0)return false;
            }
            m.Vertices[w.Start]=p;m.Vertices[w.End]=q;
            return true;
        }
        internal static int Apply(Map m){
            var locked=PwadGeometryFit.Locked(m);
            var ledges=Ledges(m,locked).ToList();
            var pairs=new List<Tuple<Edge,Edge>>();
            for(int i=0;i<ledges.Count;i++)for(int j=0;j<i;j++){
                var a=ledges[i];var b=ledges[j];
                if(a.Low!=b.Low||a.Axis!=b.Axis||a.Dir==b.Dir||Math.Min(a.To,b.To)-Math.Max(a.From,b.From)<48)continue;
                int space=a.Dir*(b.At-a.At);
                if(space<56||space>80||Math.Abs(m.Sectors[a.High].Floor-m.Sectors[b.High].Floor)>24)continue;
                pairs.Add(Tuple.Create(a,b));
            }
            // A series of rooftop jumps over the same street is quite
            // different from a single post or pit. Never close the gap.
            var courses=new HashSet<int>(pairs.GroupBy(p=>p.Item1.Low).Where(g=>g.Count()>=3&&
                g.SelectMany(p=>new[]{p.Item1.High,p.Item2.High}).Distinct().Count()>=2).Select(g=>g.Key));
            var moved=new HashSet<Wall>();
            int changed=0;
            foreach(var pair in pairs){
                var a=pair.Item1;var b=pair.Item2;
                if(!courses.Contains(a.Low)||moved.Contains(a.Line)||moved.Contains(b.Line))continue;
                if(a.To-a.From>b.To-b.From){var tmp=b;b=a;a=tmp;}
                int extra=Math.Min(16,(b.At-a.At)*a.Dir-48);
                if(Extend(m,a,a.Dir*extra,locked)||Extend(m,b,b.Dir*extra,locked)){
                    moved.Add(a.Line);moved.Add(b.Line);changed++;
                }
            }
            return changed;
        }
    }
}
