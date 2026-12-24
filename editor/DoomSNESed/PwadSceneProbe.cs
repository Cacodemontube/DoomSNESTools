using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DoomSNESed {
    public static partial class NativeCompiler {
        // rlsegs4.a sees every surviving horizontal interval before a strip
        // is traced. Reuse the actual split edges and visit the nearer BSP
        // child first. This is an estimate: the GSU rounds fixed-point
        // endpoints differently and objects and sector heights can move.
        internal sealed class SceneProbe {
            readonly int Width;
            struct Piece {
                public int X,Y,U,V,Line,Near,Far;
                public int Block; // 0 open, 1 door, 2 zero height, 3 solid
            }
            struct Span {public int A,B,Line,Near,Far,Block;}
            readonly Tree tree;
            readonly int root;
            readonly int[] doors;
            readonly Piece[][] pieces;
            readonly Piece[] order;
            readonly Span[] spans;
            readonly bool[] occupied;
            readonly int[] sectors;
            readonly int[] covered;
            readonly int[] narrow,occupiedCount,seenInSection;
            readonly Map map;
            int eyeX,eyeY,count,stamp;
            internal SceneProbe(Map m,int budget){
                map=m;
                Width=RendererWorkspaceLayout.ViewWidth/(budget<NativeBuildInfo.RenderCapacity?1:2);
                covered=new int[Width];
                narrow=new int[Width/3];occupiedCount=new int[narrow.Length];
                seenInSection=new int[m.Sectors.Count*narrow.Length];
                tree=new Tree{PreferBalance=m.PreferBalancedBsp,Storage=m.PreferStorageBsp,Corners=m.PreferCornerBsp,Budget=budget};
                root=tree.Partition(SceneSource(m)).Ref;
                doors=DoorSectors(m);
                var faces=m.Faces.ToDictionary(f=>f.Offset);
                pieces=tree.Leaves.Select(leaf=>leaf.Select(s=>{
                    var f=faces[s.Face];int block=0;
                    if(f.Solid||f.Far<0)block=3;
                    else if(m.Sectors[f.Far].Ceiling<=m.Sectors[f.Far].Floor){
                        // A shared sky leaves the upper part of the view open
                        // even when the lower wall reaches the far ceiling.
                        if(doors.Contains(f.Far))block=1;
                        else if(!mSky(m,f))block=2;
                    }
                    return new Piece{X=s.A.X,Y=s.A.Y,U=s.B.X,V=s.B.Y,Line=s.Line,Near=s.Sector,Far=f.Far,Block=block};
                }).ToArray()).ToArray();
                order=new Piece[pieces.Sum(l=>l.Length)];
                spans=new Span[order.Length];
                sectors=new int[m.Sectors.Count];
                occupied=new bool[sectors.Length];
                foreach(var t in m.Things){
                    int s=GeometryTools.SectorAt(m,new Point(t.X,t.Y),faces);
                    if(s>=0)occupied[s]=true;
                }
            }
            void Visit(int id){
                if(id<0x8000){
                    var n=tree.Nodes[id/28];
                    bool left=(long)(n.B.X-n.A.X)*(eyeY-n.A.Y)>(long)(n.B.Y-n.A.Y)*(eyeX-n.A.X);
                    Visit(left?n.Left.Ref:n.Right.Ref);Visit(left?n.Right.Ref:n.Left.Ref);
                    return;
                }
                foreach(var p in pieces[(id-0x8000)/4]){
                    if((long)(p.U-p.X)*(eyeY-p.Y)>=(long)(p.V-p.Y)*(eyeX-p.X))continue;
                    var q=p;
                    q.X-=eyeX;q.Y-=eyeY;q.U-=eyeX;q.V-=eyeY;
                    order[count++]=q;
                }
            }
            void Locate(int x,int y){eyeX=x;eyeY=y;count=0;Visit(root);}
            int Project(int angle){
                double a=angle*Math.PI/180.0,c=Math.Cos(a),s=Math.Sin(a);
                int n=0;
                for(int i=0;i<count;i++){
                    var p=order[i];
                    double z=p.X*c+p.Y*s,w=p.U*c+p.V*s;
                    if(z<=0&&w<=0)continue;
                    // Crossings behind the eye clip to the edge of the
                    // view. Back faces have already been rejected.
                    double x=p.X*s-p.Y*c,y=p.U*s-p.V*c;
                    if((z>0&&x>=z)||(w>0&&y<=-w))continue;
                    int first=z<=0||x<=-z?0:(int)Math.Ceiling(Width*.5*(1+x/z)-.0001);
                    int last=w<=0||y>=w?Width-1:(int)Math.Floor(Width*.5*(1+y/w)-.0001);
                    if(last<first)continue;
                    spans[n++]=new Span{A=first,B=last,Near=p.Near,Far=p.Far,Line=p.Line,Block=p.Block};
                }
                return n;
            }
            int Intervals(int n,int open,HashSet<int> visible,out int rooms,out int objects,
                PwadViewPoint estimate=null,bool[] openings=null){
                int total=0,left=Width,widthSum=0;stamp++;
                if(estimate!=null){
                    Array.Clear(narrow,0,narrow.Length);
                    Array.Clear(occupiedCount,0,narrow.Length);
                }
                rooms=0;objects=0;
                for(int i=0;i<n&&left>0;i++){
                    var p=spans[i];int x=p.A;
                    bool opaque=openings==null?p.Block>open:p.Block==3||p.Block>0&&!openings[p.Far];
                    while(x<=p.B){
                        while(x<=p.B&&covered[x]==stamp)x++;
                        if(x>p.B)break;
                        total++;
                        if(visible!=null)visible.Add(p.Line);
                        if(sectors[p.Near]!=stamp){
                            sectors[p.Near]=stamp;rooms++;
                            if(occupied[p.Near])objects++;
                        }
                        int start=x;
                        do{
                            if(opaque){covered[x]=stamp;left--;}
                            x++;
                        }while(x<=p.B&&covered[x]!=stamp);
                        if(estimate!=null){
                            // Closed intervals split at each occluder. Count a
                            // piece once in every 3-column section it touches,
                            // matching the smallest visibility retry on GSU.
                            if(total<=PwadVisibility.SegmentLimit)widthSum+=x-start;
                            for(int k=start/3;k<=(x-1)/3;k++){
                                narrow[k]++;
                                int cell=p.Near*narrow.Length+k;
                                if(occupied[p.Near]&&seenInSection[cell]!=stamp){
                                    occupiedCount[k]++;seenInSection[cell]=stamp;
                                }
                            }
                        }
                    }
                }
                if(estimate!=null){
                    estimate.NarrowSegments=narrow.Max();estimate.NarrowObjects=occupiedCount.Max();
                    estimate.DepthLimited=total>PwadVisibility.SegmentLimit&&
                        widthSum>=PwadViewPasses.DepthThreshold(Width==RendererWorkspaceLayout.ViewWidth);
                }
                return total;
            }
            PwadViewPoint At(int angle,int sector,int mode,HashSet<int> visible,bool[] openings=null){
                int n=Project(angle),rooms,objects;
                var p=new PwadViewPoint{X=eyeX,Y=eyeY,Angle=angle,Sector=sector};
                p.Initial=Intervals(n,0,null,out rooms,out objects);
                p.Open=Intervals(n,1,mode==2?visible:null,out rooms,out objects,mode==2&&visible!=null?p:null);
                p.Objects=objects;
                p.Stress=Intervals(n,2,mode==3?visible:null,out rooms,out objects,mode==3&&visible!=null?p:null);
                if(mode==4)p.Selected=Intervals(n,0,visible,out rooms,out objects,visible==null?null:p,openings);
                p.Rooms=rooms;
                return p;
            }
            internal PwadViewPoint Sample(int x,int y,int sector,int bearing,int mode,HashSet<int> visible=null,bool[] openings=null){
                if(sector<0)return null;
                Locate(x,y);
                if(bearing>=0)return At(bearing,sector,mode,visible,openings);
                PwadViewPoint best=null;
                for(int a=0;a<360;a+=10){
                    var p=At(a,sector,mode,null,openings);
                    if(best==null||p.Value(mode)>best.Value(mode))best=p;
                }
                int peak=best.Angle;
                for(int a=peak-9;a<=peak+9;a++){
                    var p=At((a+360)%360,sector,mode,null,openings);
                    if(p.Value(mode)>best.Value(mode))best=p;
                }
                return visible==null?best:At(best.Angle,sector,mode,visible,openings);
            }
            // A regular grid often misses the exact place where the player
            // presses Use. Include the approach to each door from both sides.
            IEnumerable<Point> Approaches(bool detailed){
                foreach(var line in map.Walls){
                    var f=GeometryTools.Front(map,line);
                    if(f.Solid||f.Far<0)continue;
                    bool front=doors.Contains(f.Far),back=doors.Contains(f.Near);
                    if(front==back)continue;
                    var a=map.Vertices[line.Start];var b=map.Vertices[line.End];
                    int dx=b.X-a.X,dy=b.Y-a.Y;
                    double len=Math.Sqrt((double)dx*dx+(double)dy*dy);
                    if(len<24)continue;
                    for(int i=0;i<(detailed?4:1);i++){
                        double k=i==2?.25:i==3?.75:.5,d=(i==1?56:20)*(front?1:-1)/len;
                        yield return new Point(a.X+(int)Math.Round(dx*k+dy*d),a.Y+(int)Math.Round(dy*k-dx*d));
                    }
                }
            }
            internal void Survey(PwadViewSurvey result,Func<int,int,int> standing,List<PwadViewPoint> samples,
                CancellationToken cancel,Action<int> progress){
                bool detailed=result.Detailed;
                int grid=detailed?512:80,step=Math.Max(1,(samples.Count+grid-1)/grid);
                var points=Approaches(detailed).ToList();int approaches=points.Count;
                var changing=new List<PwadViewPoint>();
                var locations=new HashSet<long>();
                points.AddRange(samples.Where((s,i)=>i%step==0).Concat(result.Views).Concat(result.WallViews).Select(s=>new Point(s.X,s.Y)));
                var open=new List<PwadViewPoint>();var stress=new List<PwadViewPoint>();
                for(int i=0;i<points.Count;i++){
                    if((i&7)==0){
                        cancel.ThrowIfCancellationRequested();
                        if(progress!=null)progress(80+20*i/points.Count);
                    }
                    var q=points[i];
                    if(!locations.Add(((long)q.X<<32)|(uint)q.Y))continue;
                    int sector=standing(q.X,q.Y);if(sector<0)continue;
                    Locate(q.X,q.Y);
                    PwadViewPoint door=null,all=null,reveal=null;
                    int stride=i<approaches?15:detailed?12:24;
                    for(int a=0;a<360;a+=stride){
                        var p=At(a,sector,0,null);
                        if(door==null||p.Open>door.Open)door=p;
                        if(i<approaches&&p.Open-p.Initial>=32&&(reveal==null||p.Open-p.Initial>reveal.Open-reveal.Initial))reveal=p;
                        if(all==null||p.Stress>all.Stress)all=p;
                    }
                    int o=door.Angle,s=all.Angle;
                    if(detailed||door.Open>=100||all.Stress>=120)for(int a=-stride/2;a<=stride/2;a+=detailed?2:4){
                        var p=At((o+360+a)%360,sector,0,null);
                        if(p.Open>door.Open)door=p;
                        if(p.Stress>all.Stress)all=p;
                        if(o==s)continue;
                        p=At((s+360+a)%360,sector,0,null);
                        if(p.Open>door.Open)door=p;
                        if(p.Stress>all.Stress)all=p;
                    }
                    if(reveal!=null)changing.Add(reveal);
                    open.Add(door);stress.Add(all);
                }
                result.ScenePositions=open.Count;
                result.DoorViews.AddRange(PwadViewSurvey.Scanner.DistinctPlaces(open,detailed?128:192,2).Take(detailed?16:8));
                // Reserve pins just behind doors even if a more distant
                // point owns the peak for their part of the map.
                foreach(var p in changing.OrderByDescending(a=>a.Open-a.Initial).Take(detailed?4:2)){
                    if(result.DoorViews.Any(q=>q.X==p.X&&q.Y==p.Y&&q.Angle==p.Angle))continue;
                    result.DoorViews.Add(p);
                }
                result.StressViews.AddRange(PwadViewSurvey.Scanner.DistinctPlaces(stress,detailed?128:192,3).Take(detailed?16:8));
                var peak=result.StressViews.FirstOrDefault();
                if(peak!=null&&peak.Stress>PwadVisibility.SegmentLimit)
                    result.NarrowView=Sample(peak.X,peak.Y,peak.Sector,peak.Angle,3,new HashSet<int>());
            }
        }
    }
}
