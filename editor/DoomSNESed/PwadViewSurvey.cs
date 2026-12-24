using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;

namespace DoomSNESed {
    internal sealed class PwadViewPoint {
        public int X,Y,Angle,Sector,Records,Layers,Crossings;
        public int Initial,Open,Stress,Rooms,Objects,Selected;
        public int NarrowSegments,NarrowObjects;
        public bool DepthLimited;
        public string AfterRedraw(){
            if(DepthLimited)return "Very deep view. The renderer can keep the cutoff to avoid long stalls.";
            return "In three columns, up to ~"+NarrowSegments+" segments and "+NarrowObjects+" occupied sectors."+
                (NarrowSegments>PwadVisibility.SegmentLimit||NarrowObjects>PwadVisibility.SectorLimit?
                " Gaps can persist. Break up long sight lines.":" Check the view while moving.");
        }
        public int Value(int mode){return mode==2?Open:mode==3?Stress:mode==4?Selected:Value(mode==1);}
        public int Value(bool walls){return walls?Crossings:Records;}
        public string Direction {
            get {
                string[] compass={"E","NE","N","NW","W","SW","S","SE"};
                return compass[((Angle+22)/45)%8]+" "+Angle+"\u00b0";
            }
        }
        public string Position {get{return X+", "+Y;}}
        public string Risk {get{return PwadViewSurvey.Rating(Records);}}
    }

    // Estimate the fixed renderer's per-strip demand. A map-wide count of
    // sectors or BSP segments cannot tell how many surfaces overlap in view.
    // The survey uses the SNES floor and ceiling data after conversion.
    internal sealed class PwadViewSurvey {
        internal const int Limit=RendererWorkspaceLayout.FloorCapacity, Watch=32;
        public readonly List<PwadViewPoint> Views=new List<PwadViewPoint>();
        internal const int WallLimit=RendererAdaptiveStrips.CrossingBudget, WallWatch=WallLimit*4/5;
        // A sweep is normalized to 72 columns. Standard detail traces half
        // as many columns, with a different guard budget. Neither threshold
        // is a guaranteed crash point. Match the blue watch band on the map.
        internal static int WallBudget(bool high){return high?WallLimit:PwadStripGuard.Crossings;}
        internal static int WallLoad(int crossings,bool high){
            return high?crossings:(crossings+1)/2;
        }
        internal int PeakWalls(bool high){return WallLoad(Highest(true),high);}
        internal bool BusyWalls(bool high){
            return high?PeakWalls(true)>WallLimit:PeakWalls(false)>=WallBudget(false)*4/5;
        }
        public readonly List<PwadViewPoint> WallViews=new List<PwadViewPoint>();
        internal readonly List<PwadViewPoint> DoorViews=new List<PwadViewPoint>(),StressViews=new List<PwadViewPoint>();
        internal int ScenePositions;
        internal PwadViewPoint NarrowView;
        internal string SceneError;
        internal List<PwadViewPoint> Ranked(int mode){return mode==2?DoorViews:mode==3?StressViews:Ranked(mode==1);}
        internal int Highest(int mode){var v=Ranked(mode);return v.Count==0?0:v[0].Value(mode);}
        internal List<PwadViewPoint> Ranked(bool walls){return walls?WallViews:Views;}
        internal int Highest(bool walls){return Ranked(walls).Count==0?0:Ranked(walls)[0].Value(walls);}
        internal int Highlight {
            get {
                if(Highest(2)>PwadVisibility.SegmentLimit)return 2;
                if(Highest(3)>PwadVisibility.SegmentLimit)return 3;
                if(Peak>=Watch)return 0;
                if(Highest(2)>=PwadVisibility.SegmentLimit*4/5)return 2;
                return -1;
            }
        }
        public int Positions;
        public bool Detailed;
        public int Peak {get{return Views.Count==0?0:Views[0].Records;}}
        internal static string Rating(int records){
            return records>Limit?"Over 40":records>=Watch?"Near limit":"Lower";
        }
        internal string Summary(){
            if(Views.Count==0)return "No standing viewpoints found.";
            return "Estimated peak "+Peak+" / "+Limit+" floor and ceiling records in one strip. "+
                Positions+" locations sampled. "+(Peak>=Watch?"Check the highlighted views.":"Moving doors can reveal more surfaces.");
        }
        internal IEnumerable<string> Report(bool highDetail=true){
            yield return (Detailed?"Detailed view scan: ":"Quick view scan: ")+Summary();
            foreach(var p in Views.Where(v=>v.Records>=Watch).Take(4))
                yield return "  Test sector "+p.Sector+" at ("+p.Position+"), facing "+p.Direction+
                    ". Estimated "+p.Records+" records, up to "+p.Layers+" visible boundaries along a ray.";
            if(SceneError!=null)yield return "  Door scan unavailable: "+SceneError;
            if(DoorViews.Count>0){
                var p=DoorViews[0];
                yield return "  Open doors: "+p.Open+" / "+PwadVisibility.SegmentLimit+" estimated visible segments at ("+
                    p.Position+"), facing "+p.Direction+" (initially "+p.Initial+"). "+ScenePositions+" locations sampled.";
                var s=StressViews[0];
                if(s.Stress>=PwadVisibility.SegmentLimit*4/5||s.Rooms>=PwadVisibility.SectorLimit){
                    yield return "  All openings stress test: "+s.Stress+" segments and "+s.Rooms+" sectors at ("+s.Position+
                        "), facing "+s.Direction+". Some shutters and lifts may never open together. Test the ROM here.";
                }
            }
            if(NarrowView!=null)yield return "  Smallest redraw estimate for the busiest opening. "+NarrowView.AfterRedraw();
            if(BusyWalls(highDetail)){
                var p=WallViews[0];
                yield return "  Busy walls at ("+p.Position+"), facing "+p.Direction+". Estimated "+PeakWalls(highDetail)+
                    (highDetail?" wall crossings per 72 columns. With drawing protection, high detail splits the actual trace above "+WallLimit+".":
                        " wall crossings per 36 columns. Standard detail protection has a budget of "+WallBudget(false)+" per strip.");
            }
        }

        // rltracef.a reuses a record for the same sector and face until
        // another interval occupies the same column. A shared sector may
        // therefore still require many records across a series of steps.
        // Walk the nearest portals in depth order. Rows outside the current
        // opening are hidden. The middle third of a 90 degree view covers
        // 2*atan(1/3) degrees. Sweep that width around the whole circle.
        internal sealed class Scanner {
            const int MaxLayers=64,MaxKeys=2*MaxLayers;
            struct Edge {public int X,Y,DX,DY,Far,Index;}
            readonly Map map;
            readonly int budget;
            NativeCompiler.SceneProbe scene;
            NativeCompiler.SceneProbe Scene {get{return scene??(scene=new NativeCompiler.SceneProbe(map,budget));}}
            internal PwadViewPoint Probe(int x,int y,int bearing,int mode,HashSet<int> visible=null,bool[] openings=null){
                if(mode<2)return Sample(x,y,bearing,visible,mode==1);
                return Scene.Sample(x,y,Standing(x,y),bearing,mode,visible,openings);
            }
            readonly Sector[] sectors;
            readonly HashSet<int> doors;
            readonly Edge[][] edges;
            readonly Dictionary<int,Face> faces;
            readonly int rays,width,keys;
            readonly int[] values,counts,visits,repeated,active,depths;
            readonly double[] dx,dy;
            int serial;
            internal readonly int Left,Right,Top,Bottom;
            public Scanner(Map m,int directions=360,int renderBudget=NativeBuildInfo.RenderCapacity){
                budget=renderBudget;
                map=m;sectors=m.Sectors.ToArray();
                doors=new HashSet<int>(NativeCompiler.DoorSectors(m));
                faces=m.Faces.ToDictionary(f=>f.Offset);
                Left=m.Vertices.Min(p=>p.X);Right=m.Vertices.Max(p=>p.X);
                Bottom=m.Vertices.Min(p=>p.Y);Top=m.Vertices.Max(p=>p.Y);
                var lists=sectors.Select(s=>new List<Edge>()).ToArray();
                for(int i=0;i<map.Walls.Count;i++){
                    var w=m.Walls[i];var f=faces[w.Face];if(f.Far==f.Near)continue;
                    var a=m.Vertices[w.Start];var z=m.Vertices[w.End];
                    var e=new Edge{X=a.X,Y=a.Y,DX=z.X-a.X,DY=z.Y-a.Y,Index=i,Far=f.Far};
                    lists[f.Near].Add(e);
                    if(f.Far>=0){e.Far=f.Near;lists[f.Far].Add(e);}
                }
                edges=lists.Select(l=>l.ToArray()).ToArray();
                rays=directions;width=(int)Math.Round(Math.Atan(1.0/3)*rays/Math.PI);
                keys=2*sectors.Length;
                visits=new int[keys];repeated=new int[keys];active=new int[MaxLayers*keys];
                values=new int[rays*MaxKeys];counts=new int[rays];depths=new int[rays];
                dx=new double[rays];dy=new double[rays];
                for(int i=0;i<rays;i++){
                    double a=(i+.23)*Math.PI*2/rays; // Avoid sampling exactly along a grid line.
                    dx[i]=Math.Cos(a);dy[i]=Math.Sin(a);
                }
            }
            int Standing(int x,int y){
                if(x<Left||x>Right||y<Bottom||y>Top)return -1;
                var point=new Point(x,y);int s=GeometryTools.SectorAt(map,point,faces);
                if(s<0||sectors[s].Ceiling-sectors[s].Floor<56)return -1;
                foreach(var e in edges[s]){
                    if(e.Far>=0&&Math.Min(sectors[s].Ceiling,sectors[e.Far].Ceiling)-
                        Math.Max(sectors[s].Floor,sectors[e.Far].Floor)>=56&&(map.Walls[e.Index].Flags&1)==0)continue;
                    if(PwadGeometryFit.Dist(map.Vertices[map.Walls[e.Index].Start],map.Vertices[map.Walls[e.Index].End],point)<16)return -1;
                }
                return s;
            }
            void Record(int key,int index){
                if(visits[key]!=serial){visits[key]=serial;repeated[key]=0;}
                values[index]=key+keys*repeated[key]++;
            }
            int Trace(int x,int y,int start,int d,HashSet<int> visible=null){
                ++serial;
                double rx=dx[d],ry=dy[d],last=.00001;
                int top=-72,bottom=71,sector=start,eye=sectors[start].Floor+42;
                int index=d*MaxKeys,layers=0;
                for(;layers<MaxLayers&&top<=bottom;){
                    double depth=double.MaxValue;
                    int wall=-1,far=-1;
                    foreach(var line in edges[sector]){
                        double den=line.DX*ry-line.DY*rx;
                        if(Math.Abs(den)<1e-8)continue;
                        double ax=line.X-x,ay=line.Y-y;
                        double u=(ay*rx-ax*ry)/den;
                        if(u<0||u>=1)continue;
                        double t=(line.DX*ay-line.DY*ax)/den;
                        if(t<=last||t>=depth)continue;
                        depth=t;far=line.Far;wall=line.Index;
                    }
                    if(wall<0)break;
                    layers++;last=depth+.00001;
                    if(visible!=null)visible.Add(wall);
                    var near=sectors[sector];
                    var next=far>=0?sectors[far]:null;
                    double scale=128.0/depth;
                    bool sky=next!=null&&near.CeilingTexture==255&&next.CeilingTexture==255;
                    int high=(int)Math.Floor((eye-near.Ceiling)*scale);
                    int low=(int)Math.Ceiling((eye-near.Floor)*scale);
                    if(!sky&&near.Ceiling>=eye&&high>=top)Record(sector*2+1,index++);
                    if(near.Floor<eye&&low<=bottom)Record(sector*2,index++);
                    // A low sky clips the bottom only. Keep tracing above
                    // the ledge, respecting ordinary closed doors.
                    if(next==null||(next.Floor>=next.Ceiling&&(!sky||doors.Contains(far))))break;
                    if(!sky)top=Math.Max(top,Math.Max(high,(int)Math.Floor((eye-next.Ceiling)*scale))+1);
                    bottom=Math.Min(bottom,Math.Min(low,(int)Math.Ceiling((eye-next.Floor)*scale))-1);
                    sector=far;
                }
                counts[d]=index-d*MaxKeys;
                return layers;
            }
            int Move(int ray,int delta){
                int tally=0;
                for(int i=ray*MaxKeys,end=i+counts[ray];i<end;i++){
                    int key=values[i];
                    active[key]+=delta;
                    if(active[key]==0||active[key]==delta)tally+=delta;
                }
                return tally;
            }
            // The high-detail renderer measures clipped wall widths before it
            // emits any wall pixels. Visible ray crossings approximate that
            // workload. The exact runtime count also depends on the BSP.
            PwadViewPoint At(int x,int y,int sector,int start,int records,int spans,HashSet<int> visible){
                int max=0;
                for(int i=0;i<width;i++){
                    int d=(start+i)%rays;
                    if(visible!=null)Trace(x,y,sector,d,visible);
                    max=Math.Max(max,depths[d]);
                }
                int angle=(int)Math.Round((start+(width-1)*.5+.23)*360.0/rays)%360;
                int columns=RendererWorkspaceLayout.HighDetailSessionPrototype.ColumnsPerStrip;
                return new PwadViewPoint{X=x,Y=y,Sector=sector,Angle=angle,Records=records,Layers=max,
                    Crossings=(spans*columns+width/2)/width};
            }
            public PwadViewPoint Sample(int x,int y,int bearing=-1,HashSet<int> visible=null,bool wallMode=false){
                PwadViewPoint wall;
                var floor=Sweep(x,y,bearing,visible,wallMode,out wall);
                return wallMode?wall:floor;
            }
            PwadViewPoint Sweep(int x,int y,int bearing,HashSet<int> visible,bool wallMode,out PwadViewPoint wall){
                wall=null;
                int start=Standing(x,y);if(start<0)return null;
                int first=0,best=-1,peak=0,current=0,steps=rays;
                int spans=0,maxSpans=-1,wallPeak=0,wallRecords=0,floorSpans=0;
                if(bearing>=0){
                    first=((int)Math.Round(bearing*rays/360.0)+rays-width/2)%rays;
                    steps=1;
                }
                for(int i=0;i<steps+width-1;i++){
                    int d=(first+i)%rays;
                    if(i<rays)depths[d]=Trace(x,y,start,d);
                    if(i>=width){
                        int old=(d+rays-width)%rays;
                        current+=Move(old,-1);spans-=depths[old];
                    }
                    current+=Move(d,1);spans+=depths[d];
                    if(i<width-1)continue;
                    if(current>best){
                        best=current;peak=(d+rays-width+1)%rays;floorSpans=spans;
                    }
                    if(spans>maxSpans){
                        maxSpans=spans;wallPeak=(d+rays-width+1)%rays;wallRecords=current;
                    }
                }
                for(int i=0;i<width;i++)Move((first+steps-1+i)%rays,-1);
                wall=At(x,y,start,wallPeak,wallRecords,maxSpans,wallMode?visible:null);
                return At(x,y,start,peak,best,floorSpans,wallMode?null:visible);
            }
            IEnumerable<Point> Candidates(bool detailed){
                foreach(var t in map.Things.Where(t=>t.Type==0||t.Type==5))yield return new Point(t.X,t.Y);
                double area=(double)(Right-Left)*(Top-Bottom);
                int step=Math.Max(detailed?112:224,(int)Math.Ceiling(Math.Sqrt(area/(detailed?16000:4000))));
                for(int y=Bottom+step/2;y<Top;y+=step)
                    for(int x=Left+step/2;x<Right;x+=step)yield return new Point(x,y);
                foreach(var t in map.Things)yield return new Point(t.X,t.Y);
                foreach(var w in map.Walls){
                    var a=map.Vertices[w.Start];var b=map.Vertices[w.End];
                    int dx=b.X-a.X,dy=b.Y-a.Y;
                    double length=Math.Sqrt((double)dx*dx+(double)dy*dy);
                    if(length<(detailed?96:256))continue;
                    int nx=(int)Math.Round(dy*36/length),ny=(int)Math.Round(-dx*36/length);
                    int n=detailed?1+(int)(length/256):1;
                    for(int i=0;i<n;i++){
                        int x=a.X+dx*(2*i+1)/(2*n),y=a.Y+dy*(2*i+1)/(2*n);
                        yield return new Point(x+nx,y+ny);
                        if(w.BackFace>=0)yield return new Point(x-nx,y-ny);
                    }
                }
            }
            internal static IEnumerable<PwadViewPoint> DistinctPlaces(IEnumerable<PwadViewPoint> picks,int distance,int mode=0){
                var best=new List<PwadViewPoint>();
                foreach(var p in picks.OrderByDescending(v=>v.Value(mode)).ThenByDescending(v=>v.Layers)){
                    if(best.Any(q=>(long)(q.X-p.X)*(q.X-p.X)+(long)(q.Y-p.Y)*(q.Y-p.Y)<distance*distance))continue;
                    best.Add(p);yield return p;
                }
            }
            public PwadViewSurvey Scan(bool detailed,CancellationToken cancel,Action<int> progress=null){
                var samples=new List<PwadViewPoint>();
                var walls=new List<PwadViewPoint>();
                var locations=new HashSet<long>();
                var seen=new HashSet<long>();
                var points=Candidates(detailed).ToList();
                int spacing=detailed?48:96;
                for(int i=0;i<points.Count;i++){
                    if((i&31)==0){
                        cancel.ThrowIfCancellationRequested();
                        if(progress!=null)progress(66*i/points.Count);
                    }
                    int x=points[i].X,y=points[i].Y;
                    long key=((long)((x+32768)/spacing)<<32)|(uint)((y+32768)/spacing);
                    if(seen.Contains(key))continue;
                    PwadViewPoint wall;
                    var sample=Sweep(x,y,-1,null,false,out wall);
                    if(sample==null)continue;
                    seen.Add(key);locations.Add(((long)x<<32)|(uint)y);samples.Add(sample);walls.Add(wall);
                }
                // Refine the busiest independent areas, including the sides
                // of a stair landing that a coarse grid can miss.
                var refine=DistinctPlaces(samples,256).Take(detailed?12:5)
                    .Concat(DistinctPlaces(walls,256,1).Take(detailed?5:2)).ToArray();
                for(int i=0;i<refine.Length;i++){
                    cancel.ThrowIfCancellationRequested();
                    if(progress!=null)progress(66+14*i/refine.Length);
                    var p=refine[i];
                    int step=detailed?32:64;
                    for(int x=-64;x<=64;x+=step)for(int y=-64;y<=64;y+=step){
                        int sx=p.X+x,sy=p.Y+y;
                        if(!locations.Add(((long)sx<<32)|(uint)sy))continue;
                        PwadViewPoint wall;
                        var s=Sweep(sx,sy,-1,null,false,out wall);
                        if(s!=null){samples.Add(s);walls.Add(wall);}
                    }
                }
                var result=new PwadViewSurvey{Positions=samples.Count,Detailed=detailed};
                result.WallViews.AddRange(DistinctPlaces(walls,detailed?192:256,1).Take(detailed?16:8));
                result.Views.AddRange(DistinctPlaces(samples,detailed?192:256).Take(detailed?16:8));
                cancel.ThrowIfCancellationRequested();
                try{Scene.Survey(result,Standing,samples,cancel,progress);}
                catch(InvalidDataException ex){result.SceneError=ex.Message;}
                if(progress!=null)progress(100);
                return result;
            }
        }
        internal static PwadViewSurvey Scan(Map map,CancellationToken cancel,int budget=NativeBuildInfo.RenderCapacity){
            return new Scanner(map,180,budget).Scan(false,cancel);
        }
    }
}
