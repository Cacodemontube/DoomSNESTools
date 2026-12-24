// Native Reality Engine map compiler. Platform formats and classifications
// follow Randal Linden's GPL-3.0 DoomFX ripdoom3.asm and rle.i.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DoomSNESed {
    public sealed class NativeBuildInfo {
        // rlbsp.a writes an rlas header/terminator for every visited area
        // and one rlu record per segment. They share the 64 KiB SRAM bank
        // from $9AC0 onward. A long sight line can visit every single leaf.
        public const int RenderCapacity=0x10000-RendererBspCode.AreaBase;
        // High-detail rendering saves two 512-byte contexts and uses
        // wider strips. Its BSP list starts farther into the same bank.
        public int RenderBudget=RenderCapacity;
        public static int Capacity(Rom rom){
            int high;
            var settings=rom.Project.Engine;
            bool enabled=settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(RendererSettings.Key,out high)
                ? high!=0 : rom.IsModified&&RendererSettings.Get(settings,rom.Bytes);
            return enabled?0x10000-RendererWorkspaceLayout.HighDetailSessionPrototype.AreaList:RenderCapacity;
        }
        internal NativeBuildInfo WithGeometryBytes(int length){
            var info=(NativeBuildInfo)MemberwiseClone();info.GeometryBytes=length;return info;
        }
        public int RenderBytes { get{return 6*Areas+14*Segments;} }
        public string RenderLimit { get{return "BSP display list needs "+RenderBytes+" / "+RenderBudget+" SRAM bytes for the widest view. Reduce segments or subsectors."+(RenderBudget<RenderCapacity?" High detail has a smaller map buffer. Try standard resolution.":"");} }
        public int BlockColumns,BlockRows,BlockPeak;
        public bool FoldedBlocks;
        public int TreeDepth;public bool Balanced,Compacted;public int Vertices,Lines,Segments,Areas,Nodes,GeometryBytes,GeometryCapacity,DataBytes,DataCapacity,Doors,Lifts,Floors,Stairs,Ceilings;}
    public static partial class NativeCompiler {
        // A solid face has no far sector. Its clipping must use the segment's
        // permanent solid bit, not the door's mutable line flag (rlsegs4.a).
        // Original retail door tracks never combine rlgfSolid with rlgfDoor.
        public static int RepairSolidDoorSegments(byte[] target) {
            Bin.Require(target!=null&&target.Length>=0x200000,"Choose a complete native ROM.");
            if(RomLayout.SourceBuilt(target))return 0;
            int repaired=0;
            for(int slot=0;slot<27;slot++) {
                int count=Bin.U16(target,Rom.TableBank+0x34c4+slot*2);if(count==0)continue;
                Bin.Require(count<=2438,"Invalid native segment count while validating door clipping.");
                int p=Rom.TableBank+0x32a8+slot*4,bank=ExpandedLevelSpace.Bank(target[p+2]);
                int start=(bank|Bin.U16(target,Rom.TableBank+0x3458+slot*2))+11;
                Bin.Require(start>=0&&start<=target.Length-count*11,"Native segment table lies outside the ROM.");
                for(int i=0;i<count;i++){int flag=start+i*11+4;if((target[flag]&5)==5){target[flag]=(byte)(target[flag]&~4);repaired++;}}
            }
            return repaired;
        }
        sealed class Seg {public Point A,B;public int Line,Face,Sector,Offset;public double Epsilon;}
        sealed class Child {public int Ref;public List<Seg> Segs;}
        sealed class Node {public Point A,B;public Child Left,Right;}
        sealed class Tree {
            public bool Balanced,Compacted,PreferBalance,Storage,Corners;
            public int Depth;
            // The same convex decomposition can be reached from several
            // candidate split orders. Retain the winning divider, never the
            // encoded offsets, so each replay emits its own area indices.
            sealed class BranchComparer:IEqualityComparer<List<Seg>> {
                public bool Equals(List<Seg> a,List<Seg> b) {
                    if(a.Count!=b.Count)return false;
                    for(int i=0;i<a.Count;i++){
                        Seg u=a[i],v=b[i];
                        if(u.Sector!=v.Sector||!GeometryTools.Same(u.A,v.A)||!GeometryTools.Same(u.B,v.B))return false;
                    }
                    return true;
                }
                public int GetHashCode(List<Seg> items){
                    unchecked{
                        int h=items.Count;
                        foreach(var p in items)h=((h*31+p.Sector)*31+p.A.X)*31+p.B.Y;
                        return h;
                    }
                }
            }
            struct Winner {public int Index,SearchLevels;public Seg Divider;}
            // A BSP node stores a point and a direction, independently of
            // the level's actual linedefs. For a small, stubborn subtree
            // also test lines joining existing corners. A new divider is
            // eligible only if it cuts no seg and relies on no rounding.
            // Never emit it as a wall, portal, collision or action.
            static IEnumerable<Seg> CornerDividers(List<Seg> segs){
                foreach(var s in segs)yield return s;
                var ends=segs.SelectMany(s=>new[]{s.A,s.B})
                    .GroupBy(p=>new{p.X,p.Y}).Select(g=>g.First()).ToList();
                for(int i=0;i<ends.Count;i++){
                    for(int j=i+1;j<ends.Count;j++){
                        var a=ends[i];var b=ends[j];
                        int dx=b.X-a.X,dy=b.Y-a.Y;
                        if(dx<short.MinValue||dx>short.MaxValue||dy<short.MinValue||dy>short.MaxValue)continue;
                        var cut=new Seg{A=a,B=b,Line=-1};
                        bool valid=true;
                        foreach(var s in segs){
                            long first=GeometryTools.Cross(a,b,s.A),last=GeometryTools.Cross(a,b,s.B);
                            if(first>0&&last<0||first<0&&last>0||
                               first!=0&&Side(cut,s.A)==0||last!=0&&Side(cut,s.B)==0){
                                valid=false;break;
                            }
                        }
                        if(valid)yield return cut;
                    }
                }
            }
            Dictionary<List<Seg>,Winner> winners;
            // Bound speculative work even on pathological layouts.
            int Cutoff { get{return extended?192:144;} }
            bool extended;
            int Width { get{return extended?10:6;} }
            int MaxSearchNodes { get{return extended?240000:400000;} }
            int levelBudget=2,work;
            public int Budget=NativeBuildInfo.RenderCapacity;
            // The same CPU-intensive partition can be needed to compare
            // sizes, scan a view, preview a map, compile and save a project.
            // Retain a bounded set of immutable results. Compare every
            // splitter input, including coordinates and the display budget.
            // Faces, materials, movement, collision and objects are always
            // encoded again. Workers share results only after Compute ends.
            const int MaxCached=72,MaxPieces=112000;
            static readonly LinkedList<Tree> recent=new LinkedList<Tree>();
            static int cachedPieces;
            List<Seg> snapshot;
            Child cachedRoot;
            bool SameInput(List<Seg> source){
                if(snapshot.Count!=source.Count)return false;
                for(int i=0;i<source.Count;i++){
                    var a=source[i];var b=snapshot[i];
                    if(a.Line!=b.Line||a.Sector!=b.Sector||a.Face!=b.Face||a.Offset!=b.Offset||
                       !GeometryTools.Same(a.A,b.A)||!GeometryTools.Same(a.B,b.B))return false;
                }
                return true;
            }
            public Child Partition(List<Seg> source){
                if(source.Count<700)return Compute(source);
                lock(recent){
                    for(var item=recent.First;item!=null;item=item.Next){
                        var t=item.Value;
                        if(t.Budget!=Budget||t.PreferBalance!=PreferBalance||t.Storage!=Storage||t.Corners!=Corners||!t.SameInput(source))continue;
                        recent.Remove(item);recent.AddFirst(item);
                        Nodes.AddRange(t.Nodes);Leaves.AddRange(t.Leaves);
                        Compacted=t.Compacted;Balanced=t.Balanced;Depth=t.Depth;
                        return t.cachedRoot;
                    }
                }
                var watch=System.Diagnostics.Stopwatch.StartNew();
                snapshot=source.Select(s=>new Seg{A=new Point(s.A.X,s.A.Y),B=new Point(s.B.X,s.B.Y),
                    Line=s.Line,Face=s.Face,Sector=s.Sector,Offset=s.Offset}).ToList();
                cachedRoot=Compute(snapshot);
                // Do not let cheap variants evict costly compact trees.
                if(snapshot.Count<=MaxPieces&&(watch.ElapsedMilliseconds>=60||Compacted||source.Count>=1250)){
                    lock(recent){
                        recent.AddFirst(this);cachedPieces+=snapshot.Count;
                        while(recent.Count>MaxCached||cachedPieces>MaxPieces){
                            cachedPieces-=recent.Last.Value.snapshot.Count;recent.RemoveLast();
                        }
                    }
                }
                return cachedRoot;
            }
            Child Compute(List<Seg> source){
                // The batch planner can request the fast all-divider pass
                // for a map that would otherwise consume a second bank.
                if(Storage||Corners){Compacted=true;extended=true;return Start(source);}
                if(PreferBalance){Balanced=true;return Build(source,0);}
                Child root=Start(source);
                int initial=ListBytes();
                if(initial<=Budget||initial>Budget*1.05)return root;
                // The first pass is normally enough. For a small overflow,
                // look for a better tree before asking for less geometry.
                // Wider search uses all candidate dividers and reuses the
                // best small subtrees. Stop at the first fitting
                // tree to avoid spending time on a marginal improvement.
                for(int attempt=0;attempt<2&&initial>Budget;attempt++){
                    var retry=new Tree{Compacted=true,Budget=Budget,extended=attempt!=0};
                    try{
                        Child better=retry.Start(source);
                        int bytes=retry.ListBytes();
                        if(bytes>=initial)continue;
                        Nodes.Clear();Leaves.Clear();
                        Nodes.AddRange(retry.Nodes);Leaves.AddRange(retry.Leaves);
                        Compacted=true;Balanced=retry.Balanced||retry.extended;Depth=retry.Depth;
                        root=better;initial=bytes;
                    }catch(InvalidDataException){ /* keep the earlier tree */ }
                }
                return root;
            }
            int ListBytes(){return Leaves.Count*6+Leaves.Sum(leaf=>leaf.Count)*14;}
            Child Start(List<Seg> source){
                if(extended)winners=new Dictionary<List<Seg>,Winner>(new BranchComparer());
                try{return Build(source,0);}
                catch(InvalidDataException){
                    // Large rings of stairs can make the low-split heuristic
                    // peel off a single step at every node. Restart with all
                    // partition candidates and favor balance in deep branches.
                    Balanced=true;Depth=0;Nodes.Clear();Leaves.Clear();
                    return Build(source,0);
                }
            }
            public readonly List<Node> Nodes=new List<Node>();public readonly List<List<Seg>> Leaves=new List<List<Seg>>();
            static double Side(Seg divider,Point p) {long cross=GeometryTools.Cross(divider.A,divider.B,p);if(divider.Epsilon==0)divider.Epsilon=(divider.B.Vec-divider.A.Vec).GetLength()*0.75;return Math.Abs(cross)<=divider.Epsilon?0:cross;}
            static bool RightOn(Seg divider,Seg s) {return (long)(divider.B.X-divider.A.X)*(s.B.X-s.A.X)+(long)(divider.B.Y-divider.A.Y)*(s.B.Y-s.A.Y)>=0;}
            public Child Build(List<Seg> segs,int depth) {
                Depth=Math.Max(Depth,depth);
                Bin.Require(segs.Count>0 && depth<64,"The BSP is too complex. Simplify intersecting or very small geometry.");
                bool convex=segs.All(s=>s.Sector==segs[0].Sector);
                if(convex)foreach(Seg s in segs)if(segs.Any(t=>Side(s,t.A)>0 || Side(s,t.B)>0)){convex=false;break;}
                // rle.i: MaxRLAreas=512 is commented out. Leaf references use bit 15
                // as the area flag and the remaining bits as a four-byte ROM offset.
                if(convex&&depth>0) {Bin.Require(segs.Count<=255,"A subsector has "+segs.Count+" segments; the native limit is 255.");Bin.Require(Leaves.Count<0x8000/4,"BSP area offsets exceed the native 15-bit range.");int index=Leaves.Count;Leaves.Add(segs);return new Child {Ref=0x8000+index*4,Segs=segs};}
                bool search=Compacted&&!convex&&segs.Count<=Cutoff&&segs.Count>3&&depth<=43&&levelBudget>0&&work<MaxSearchNodes;
                Winner saved;
                if(winners!=null&&segs.Count<=Cutoff&&segs.Count>3&&depth<=40&&
                   winners.TryGetValue(segs,out saved)&&saved.SearchLevels>=levelBudget)
                    return Split(saved.Index<0?saved.Divider:segs[saved.Index],segs,depth);
                var choices=search?new List<Tuple<double,Seg>>():null;
                work++;
                Seg best=null;double bestScore=double.MaxValue;
                // The game enters the root as a NODE without checking its leaf
                // bit. Even a convex room therefore needs a real root partition.
                if(convex){int min=segs.Min(s=>Math.Min(s.A.X,s.B.X)),max=segs.Max(s=>Math.Max(s.A.X,s.B.X));int mid=min+(max-min)/2;Bin.Require(mid>min&&mid<max,"Sector is too narrow for a native root partition.");best=new Seg{A=new Point(mid,0),B=new Point(mid,1)};bestScore=-1;}
                int penalty=extended?(depth>=40?3:64):Balanced?(depth>=24?3:64):256;
                var candidates=Corners&&search&&segs.Count<=64?CornerDividers(segs):
                    segs.Take(Balanced||extended?segs.Count:512);
                foreach(Seg candidate in candidates) {
                    int left=0,right=0,splits=0;
                    foreach(Seg s in segs) {double a=Side(candidate,s.A),b=Side(candidate,s.B);
                        if(a==0&&b==0) {if(RightOn(candidate,s))right++;else left++;}
                        else if(a>=0&&b>=0)left++;else if(a<=0&&b<=0)right++;else {
                            left++;right++;splits++;
                            // Split cost never decreases. A candidate that
                            // cannot win needs no more classification work.
                            if(!search&&splits*penalty>=bestScore)break;
                        }
                    }
                    if(left==0||right==0)continue;
                    double score=splits*penalty+Math.Abs(left-right);
                    if(search)choices.Add(Tuple.Create(score,candidate));
                    if(score<bestScore){best=candidate;bestScore=score;}
                }
                Bin.Require(best!=null,"Cannot build a valid BSP. Check overlapping sectors and line directions.");
                if(!search)return Split(best,segs,depth);
                // Revisit small subtrees where a cheap local split can cut
                // many more walls later. Rank complete alternatives by SRAM
                // cost, not by the number of segments at the first split.
                int startNodes=Nodes.Count,startLeaves=Leaves.Count,startDepth=Depth;
                List<Node> chosenNodes=null;
                List<List<Seg>> chosenLeaves=null;
                int scoreLimit=int.MaxValue,chosenDepth=Depth;
                Child chosen=null;
                var tested=new List<Seg>();
                bool used=false;
                try{
                    foreach(var entry in choices.OrderBy(q=>q.Item1)){
                        // Beyond two extra splits the resulting fragment
                        // cost rarely pays back the additional search.
                        if(extended&&entry.Item1>bestScore+128)break;
                        var partition=entry.Item2;
                        if(tested.Any(p=>Side(p,partition.A)==0&&Side(p,partition.B)==0))continue;
                        if(!used&&tested.Count!=0){levelBudget--;used=true;}
                        tested.Add(partition);
                        try{
                            var child=Split(partition,segs,depth);
                            // A new leaf costs 4 area bytes and usually
                            // one 28-byte BSP node on the cartridge. For
                            // the regular renderer search it costs 6 SRAM bytes.
                            int bytes=(Leaves.Count-startLeaves)*(Storage?32:6);
                            for(int i=startLeaves;i<Leaves.Count;i++)bytes+=Leaves[i].Count*14;
                            if(bytes<scoreLimit||bytes==scoreLimit&&Depth<chosenDepth){
                                chosen=child;best=partition;
                                scoreLimit=bytes;chosenDepth=Depth;
                                chosenNodes=Nodes.GetRange(startNodes,Nodes.Count-startNodes);
                                chosenLeaves=Leaves.GetRange(startLeaves,Leaves.Count-startLeaves);
                            }
                        }catch(InvalidDataException){ /* invalid split, try the next direction */ }
                        Nodes.RemoveRange(startNodes,Nodes.Count-startNodes);
                        Leaves.RemoveRange(startLeaves,Leaves.Count-startLeaves);
                        Depth=startDepth;
                        if(tested.Count>=Width||work>=MaxSearchNodes)break;
                    }
                }finally{if(used)levelBudget++;}
                Bin.Require(chosen!=null,"No valid compact partition is available.");
                if(winners!=null&&winners.Count<20000)
                    winners[segs]=new Winner{Index=segs.IndexOf(best),SearchLevels=levelBudget,Divider=best.Line<0?best:null};
                Depth=chosenDepth;
                Nodes.AddRange(chosenNodes);
                Leaves.AddRange(chosenLeaves);
                return chosen;
            }
            Child Split(Seg best,List<Seg> segs,int depth){
                var l=new List<Seg>();var r=new List<Seg>();
                foreach(Seg s in segs) {double a=Side(best,s.A),b=Side(best,s.B);
                    if(a==0&&b==0){(RightOn(best,s)?r:l).Add(s);}
                    else if(a>=0&&b>=0)l.Add(s);else if(a<=0&&b<=0)r.Add(s);
                    else {double f=a/(a-b);Point p=new Point((int)Math.Round(s.A.X+(s.B.X-s.A.X)*f),(int)Math.Round(s.A.Y+(s.B.Y-s.A.Y)*f));
                        Bin.Require(!GeometryTools.Same(p,s.A)&&!GeometryTools.Same(p,s.B),"A BSP split is smaller than one unit. Move this vertex to the grid.");
                        var first=new Seg {A=s.A,B=p,Line=s.Line,Face=s.Face,Sector=s.Sector,Offset=s.Offset};var second=new Seg {A=p,B=s.B,Line=s.Line,Face=s.Face,Sector=s.Sector,Offset=s.Offset+(int)Math.Round((p.Vec-s.A.Vec).GetLength())};
                        if(a>0){l.Add(first);r.Add(second);}else{r.Add(first);l.Add(second);}
                    }
                }
                Child lc=Build(l,depth+1),rc=Build(r,depth+1);int n=Nodes.Count;Bin.Require(n*28<32768,"BSP node offsets exceed the native range.");Nodes.Add(new Node {A=best.A,B=best.B,Left=lc,Right=rc});return new Child {Ref=n*28,Segs=segs};
            }
        }
        static byte[] Bytes(Action<BinaryWriter> write) {using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream)){write(w);w.Flush();return stream.ToArray();}}
        static void W(BinaryWriter w,int value){w.Write((short)value);}
        static void Bounds(BinaryWriter w,Child c) {W(w,c.Segs.Max(s=>Math.Max(s.A.Y,s.B.Y)));W(w,c.Segs.Min(s=>Math.Min(s.A.Y,s.B.Y)));W(w,c.Segs.Min(s=>Math.Min(s.A.X,s.B.X)));W(w,c.Segs.Max(s=>Math.Max(s.A.X,s.B.X)));W(w,c.Ref);}
        static void Table(byte[] b,int table,int slot,int value) {if(b!=null)Bin.W16(b,RomLayout.At(b,Rom.TableBank+table)+slot*2,value);}
        static List<int> Neighbors(Map m,int sector){return GeometryTools.Neighbors(m,sector);}
        internal static int[] DoorSectors(Map m) {
            var ids=new HashSet<int>(Enumerable.Range(0,m.Sectors.Count).Where(s=>m.Sectors[s].Motion==SectorMotion.Door));
            foreach(Wall w in m.Walls) {int type=EngineActions.Doors[EngineActions.Index(w)];if(type==1 && GeometryTools.Far(m,w)>=0)ids.Add(GeometryTools.Far(m,w));if(type==2&&w.Tag>0)foreach(int s in Enumerable.Range(0,m.Sectors.Count).Where(s=>m.Sectors[s].Tag==w.Tag))ids.Add(s);}
            return ids.OrderBy(s=>s).ToArray();
        }
        static int[] LineFlags(Map m,int[] doors) {
            return m.Walls.Select(w=> {Face f=GeometryTools.Front(m,w);int flags=(f.Solid?1:0)|(w.Flags&0x2c)|(EngineActions.TriggerFlags(w)<<8);
                if(doors.Contains(f.Near)||doors.Contains(f.Far))flags|=16;
                if(!f.Solid){if(m.Sectors[f.Near].Floor!=m.Sectors[f.Far].Floor)flags|=0x100;if(m.Sectors[f.Near].Ceiling!=m.Sectors[f.Far].Ceiling)flags|=0x200;}
                return flags;
            }).ToArray();
        }
        static List<Seg> SceneSource(Map map){
            var source=new List<Seg>();
            var faces=map.Faces.ToDictionary(f=>f.Offset);
            for(int i=0;i<map.Walls.Count;i++){
                var w=map.Walls[i];var front=faces[w.Face];var a=map.Vertices[w.Start];var b=map.Vertices[w.End];
                source.Add(new Seg{A=a,B=b,Line=i,Face=front.Offset,Sector=front.Near});
                if(w.BackFace>=0){
                    var back=faces[w.BackFace];
                    source.Add(new Seg{A=b,B=a,Line=i,Face=back.Offset,Sector=back.Near});
                }
            }
            return source;
        }
        internal static int[] SceneSegmentCounts(Map map){
            var tree=new Tree{PreferBalance=map.PreferBalancedBsp,Storage=map.PreferStorageBsp,Corners=map.PreferCornerBsp};
            tree.Partition(SceneSource(map));
            var counts=new int[map.Walls.Count];
            foreach(var seg in tree.Leaves.SelectMany(l=>l))counts[seg.Line]++;
            return counts;
        }
        // Use the same BSP, segmentation, face and collision packing for
        // measuring and writing. No partially compiled ROM during planning.
        internal static NativeBuildInfo Measure(Rom rom,Map map){
            return Encode(rom,null,map);
        }
        public static NativeBuildInfo Build(Rom rom,byte[] target,Map map) {
            Bin.Require(target!=null,"Missing output ROM.");
            return Encode(rom,target,map);
        }
        static NativeBuildInfo Encode(Rom rom,byte[] target,Map map) {
            GeometryTools.Validate(map);int[] doors=DoorSectors(map),flags=LineFlags(map,doors);var tree=new Tree{Budget=NativeBuildInfo.Capacity(rom),PreferBalance=map.PreferBalancedBsp,Storage=map.PreferStorageBsp,Corners=map.PreferCornerBsp};
            Child root=tree.Partition(SceneSource(map));var vertices=map.Vertices.Select(p=>new Point(p.X,p.Y)).ToList();
            Func<Point,int> vertex=p=>{int index=vertices.FindIndex(v=>GeometryTools.Same(v,p));if(index<0){index=vertices.Count;vertices.Add(p);}return Rom.VertexRam+index*4;};
            var faceOffsets=new Dictionary<int,int>();var faceCache=new Dictionary<string,int>();byte[] faces=Bytes(w=>{foreach(Face f in map.Faces){byte[] data=f.Solid?new[]{(byte)f.Near,(byte)f.Upper}:new[]{(byte)f.Near,(byte)f.Far,(byte)f.Upper,(byte)f.Lower};string key=Convert.ToBase64String(data);int offset;if(!faceCache.TryGetValue(key,out offset)){offset=(int)w.BaseStream.Position;w.Write(data);faceCache.Add(key,offset);}faceOffsets[f.Offset]=offset;}});
            byte[] segments=Bytes(w=>{foreach(var leaf in tree.Leaves)foreach(Seg s in leaf){Wall line=map.Walls[s.Line];Face f=GeometryTools.ByOffset(map,s.Face);int sf=f.Solid?0x41:0;
                if(mSky(map,f))sf|=2;if(!f.Solid&&(flags[s.Line]&16)!=0)sf|=4;
                W(w,vertex(s.A));W(w,vertex(s.B));w.Write((byte)sf);w.Write((byte)(line.OffsetX+s.Offset));w.Write((byte)line.OffsetY);W(w,faceOffsets[s.Face]);W(w,s.Line);
            }});
            if(target!=null)Bin.Require(vertices.Count<=1056 && segments.Length/11<=2438,"The compiled map exceeds the Reality Engine vertex/segment limit ("+vertices.Count+" / 1056 vertices and "+segments.Length/11+" / 2438 segments).");
            byte[] nodes=Bytes(w=>{foreach(Node n in tree.Nodes){W(w,n.A.Y);W(w,n.B.X-n.A.X);W(w,n.A.X);W(w,n.B.Y-n.A.Y);Bounds(w,n.Left);Bounds(w,n.Right);}});
            byte[] areas=Bytes(w=>{int offset=0;foreach(var leaf in tree.Leaves){w.Write((byte)leaf.Count);W(w,offset);w.Write((byte)leaf[0].Sector);offset+=leaf.Count*11;}});
            byte[] vertexData=Bytes(w=>{foreach(Point p in vertices){W(w,p.X);W(w,p.Y);}});
            byte[] lines=Bytes(w=>{for(int i=0;i<map.Walls.Count;i++){Wall line=map.Walls[i];Point a=map.Vertices[line.Start],b=map.Vertices[line.End];int angle=((int)(Math.Atan2(b.Y-a.Y,b.X-a.X)*65536/(Math.PI*2))+32)&0xffc0;
                W(w,Rom.VertexRam+line.Start*4);W(w,Rom.VertexRam+line.End*4);W(w,flags[i]);W(w,angle);W(w,faceOffsets[line.Face]);w.Write((byte)line.Type);w.Write((byte)line.Tag);
            }});
            Section aSection=CampaignDataSpace.Geometry(rom,map,target),bSection=CampaignDataSpace.Destination(rom,map,target);int pos=aSection.Start;
            Action<byte[]> put=data=>{if(target==null){pos+=data.Length;return;}Bin.Require(pos+data.Length<=aSection.Start+aSection.Size,"Geometry needs "+(pos+data.Length-aSection.Start)+" bytes; this slot has "+aSection.Size+". Simplify the map or choose a larger slot.");Buffer.BlockCopy(data,0,target,pos,data.Length);pos+=data.Length;};
            Table(target,0x3314,map.Slot,root.Ref);put(nodes);Table(target,0x334a,map.Slot,pos-0x8000);put(areas);Table(target,0x3380,map.Slot,pos-Rom.VertexRam);Table(target,0x33b6,map.Slot,vertices.Count);put(vertexData);
            Table(target,0x33ec,map.Slot,pos);Table(target,0x3422,map.Slot,map.Walls.Count);put(lines);Table(target,0x3458,map.Slot,pos-11);Table(target,0x348e,map.Slot,pos-1);Table(target,0x34c4,map.Slot,segments.Length/11);put(segments);
            Table(target,0x34fa,map.Slot,pos);put(map.GroupSight||PwadSectorGroups.Installed(rom.Bytes)?
                PwadSectorGroups.Groups(map,map.OptimizeReject):map.OptimizeReject?Reject(map):new byte[(map.Sectors.Count*map.Sectors.Count+7)/8]);Table(target,0x3530,map.Slot,pos);put(faces);
            var info=new NativeBuildInfo {RenderBudget=tree.Budget,TreeDepth=tree.Depth,Balanced=tree.Balanced,Compacted=tree.Compacted,Vertices=vertices.Count,Lines=map.Walls.Count,Segments=segments.Length/11,Nodes=tree.Nodes.Count,Areas=tree.Leaves.Count,GeometryBytes=pos-aSection.Start,GeometryCapacity=aSection.Size,DataCapacity=bSection.Size,Doors=doors.Length};
            if(target!=null)Bin.Require(info.RenderBytes<=info.RenderBudget,info.RenderLimit);
            pos=bSection.Start;
            Action<byte[]> dataPut=data=>{if(target==null){pos+=data.Length;return;}Bin.Require(pos+data.Length<=bSection.Start+bSection.Size,"Objects/collision/platforms need "+(pos+data.Length-bSection.Start)+" bytes; this slot has "+bSection.Size+". Reduce the map or choose a larger slot.");Buffer.BlockCopy(data,0,target,pos,data.Length);pos+=data.Length;};
            dataPut(Bytes(w=>{for(int i=0;i<map.Sectors.Count;i++){byte[] sector=new byte[10];Rom.WriteSector(sector,0,map.Sectors[i]);w.Write(sector);}W(w,0x524c);}));Table(target,0x35d2,map.Slot,map.Sectors.Count);
            Table(target,0x3608,map.Slot,pos);dataPut(Rom.ObjectBytes(map.Things));
            if(target!=null&&(map.ExpandedGroups&ExpandedLevelSpace.Data)!=0)dataPut(new byte[ExpandedLevelSpace.ObjectsReserve]);
            if(target!=null&&PwadBankLayout.Uses(rom.Project))dataPut(new byte[PwadBankLayout.ObjectsReserve]);
            Table(target,0x363e,map.Slot,pos);dataPut(NativeCollisionGrid.Encode(map,info));
            Table(target,0x3674,map.Slot,pos);dataPut(DoorData(map,doors));Table(target,0x36aa,map.Slot,pos);dataPut(FloorData(map,info));Table(target,0x36e0,map.Slot,pos);dataPut(CeilingData(map,info));Table(target,0x3716,map.Slot,pos);dataPut(StairData(map,info));Table(target,0x374c,map.Slot,pos);dataPut(LiftData(map,info));info.DataBytes=pos-bSection.Start;return info;
        }
        // DoomFX rlenemies.a: bit (enemySector * sectorCount + targetSector).
        // Only disconnected portal components are rejected. Doors remain edges
        // even when closed, so opening a door never exposes a false rejection.
        public static byte[] Reject(Map map){int count=map.Sectors.Count;var parent=Enumerable.Range(0,count).ToArray();Func<int,int> root=null;root=i=>parent[i]==i?i:(parent[i]=root(parent[i]));foreach(Wall w in map.Walls){Face f=GeometryTools.Front(map,w);if(f!=null&&f.Near>=0&&f.Far>=0)parent[root(f.Far)]=root(f.Near);}var table=new byte[(count*count+7)/8];for(int a=0;a<count;a++)for(int b=0;b<count;b++)if(root(a)!=root(b)){int bit=a*count+b;table[bit/8]|=(byte)(1<<(bit&7));}return table;}
        static bool mSky(Map m,Face f){return m.Sectors[f.Near].CeilingTexture==255 && (f.Solid || m.Sectors[f.Far].CeilingTexture==255);}
        internal static byte[] Blockmap(Map map){return NativeCollisionGrid.Encode(map,null);}
        static byte[] DoorData(Map m,int[] doors) {return Bytes(w=>{foreach(int s in doors){var adjacent=Neighbors(m,s);Bin.Require(adjacent.Count>0,"Door sector "+s+" must touch another sector.");var lines=GeometryTools.Boundary(m,s);Bin.Require(lines.Count<=255,"Too many door boundary lines.");Point origin=GeometryTools.Center(m,s);w.Write((byte)s);W(w,adjacent.Min(n=>m.Sectors[n].Ceiling)-4);W(w,origin.X);W(w,origin.Y);w.Write((byte)lines.Count);foreach(int line in lines)W(w,line);}w.Write((byte)255);});}
        static IEnumerable<Wall> Groups(Map m,string[] table){return m.Walls.Where(w=>table[EngineActions.Index(w)]!="0" && w.Tag!=0).GroupBy(w=>w.Tag+":"+w.Type).Select(g=>g.First());}
        static List<int> Tagged(Map m,int tag) {var ids=Enumerable.Range(0,m.Sectors.Count).Where(s=>m.Sectors[s].Tag==tag).ToList();Bin.Require(ids.Count>0,"Line tag "+tag+" does not target a sector.");return ids;}
        internal static int RehearsalFloorTarget(Map m,int s,string code,out int model){return Height(m,s,code,out model);}
        static int Height(Map m,int s,string code,out int model) {
            Sector sector=m.Sectors[s];var ns=Neighbors(m,s);model=s;
            if(code=="GetSectorF24")return sector.Floor+24;if(code=="GetSectorF32")return sector.Floor+32;if(code=="GetSectorF64")return sector.Floor+64;
            if(code=="GetSectorDonut"){
                int ring=PwadCompatibility.DonutRing(m,s);
                Bin.Require(ring>=0,"Donut sector numbering is invalid.");
                return Height(m,ring,"GetSectorNHEF",out model);
            }
            Bin.Require(ns.Count>0,"Moving floor sector "+s+" needs an adjacent sector.");
            IEnumerable<int> candidates=ns;
            if(code=="GetSectorNHEF") {
                candidates=ns.Where(n=>m.Sectors[n].Floor>sector.Floor);
                // A tagged platform may consist of several contiguous sectors
                // whose interior pieces only touch the other pieces. Resolve
                // those against the platform's outer rim. Never search across
                // an unrelated tag, a height change or an isolated island.
                if(!candidates.Any()&&sector.Tag!=0){
                    var seen=new HashSet<int>{s};
                    var queue=new Queue<int>();queue.Enqueue(s);
                    var rim=new List<int>();
                    while(queue.Count!=0)foreach(int n in Neighbors(m,queue.Dequeue())){
                        if(!seen.Add(n))continue;
                        var other=m.Sectors[n];
                        if(other.Floor>sector.Floor)rim.Add(n);
                        else if(other.Floor==sector.Floor&&other.Tag==sector.Tag)queue.Enqueue(n);
                    }
                    candidates=rim;
                }
                Bin.Require(candidates.Any(),"Floor sector "+s+" has no higher neighbor.");
            }
            if(code=="GetSectorLIC" || code=="GetSectorLIC8") {model=ns.OrderBy(n=>m.Sectors[n].Ceiling).First();return Math.Min(sector.Ceiling,m.Sectors[model].Ceiling)-(code.EndsWith("8")?8:0);}
            if(code=="GetSectorHEF" || code=="GetSectorHEF8") {model=ns.OrderByDescending(n=>m.Sectors[n].Floor).First();return m.Sectors[model].Floor+(code.EndsWith("8")?8:0);}
            model=candidates.OrderBy(n=>m.Sectors[n].Floor).First();return m.Sectors[model].Floor;
        }
        static byte[] FloorData(Map m,NativeBuildInfo info) {
            PwadCompatibility.ValidateFloorSwitches(m);
            return Bytes(w=>{foreach(Wall line in Groups(m,EngineActions.Floors)){var targets=Tagged(m,line.Tag);if(line.Type==9){int extra=PwadCompatibility.DonutRing(m,targets[0]);Bin.Require(extra>=0,"Donut sector numbering is invalid.");if(!targets.Contains(extra))targets.Add(extra);}w.Write((byte)line.Tag);w.Write((byte)line.Type);w.Write((byte)targets.Count);foreach(int s in targets){int model,height=Height(m,line.Type==9&&s==targets[targets.Count-1]?targets[0]:s,PwadCompatibility.FloorMethod(line),out model);Point p=GeometryTools.Center(m,line.Type==9&&s==targets[targets.Count-1]?targets[0]:s);w.Write((byte)s);W(w,height);W(w,p.X);W(w,p.Y);w.Write((byte)model);}info.Floors++;}W(w,-1);});}
        static byte[] LiftData(Map m,NativeBuildInfo info) {return Bytes(w=>{foreach(Wall line in Groups(m,EngineActions.Lifts)){var targets=Tagged(m,line.Tag);w.Write((byte)line.Tag);w.Write((byte)line.Type);w.Write((byte)targets.Count);foreach(int s in targets){var ns=Neighbors(m,s);Bin.Require(ns.Count>0,"Lift sector "+s+" needs an adjacent lower sector.");int low=Math.Min(m.Sectors[s].Floor,ns.Min(n=>m.Sectors[n].Floor)),high=EngineActions.Lifts[line.Type]=="GetMovingFloorHeights"?Math.Max(m.Sectors[s].Floor,ns.Max(n=>m.Sectors[n].Floor)):m.Sectors[s].Floor;Point p=GeometryTools.Center(m,s);w.Write((byte)s);W(w,low);W(w,high);W(w,p.X);W(w,p.Y);}info.Lifts++;}W(w,-1);});}
        static byte[] CeilingData(Map m,NativeBuildInfo info) {return Bytes(w=>{foreach(Wall line in Groups(m,EngineActions.Ceilings)){var targets=Tagged(m,line.Tag);w.Write((byte)line.Tag);w.Write((byte)line.Type);w.Write((byte)targets.Count);foreach(int s in targets){Point p=GeometryTools.Center(m,s);var lines=GeometryTools.Boundary(m,s);Bin.Require(lines.Count<=255,"Too many crusher boundary lines.");w.Write((byte)s);W(w,m.Sectors[s].Ceiling);W(w,p.X);W(w,p.Y);w.Write((byte)lines.Count);foreach(int i in lines)W(w,i);}info.Ceilings++;}W(w,-1);});}
        static byte[] StairData(Map m,NativeBuildInfo info) {return Bytes(w=>{foreach(Wall trigger in m.Walls.Where(l=>(l.Type==7||l.Type==8)&&l.Tag>0).GroupBy(l=>l.Tag).Select(g=>g.First())){int start=Tagged(m,trigger.Tag)[0],current=start;var chain=new List<int>();while(!chain.Contains(current)){chain.Add(current);Wall next=m.Walls.FirstOrDefault(l=>GeometryTools.Near(m,l)==current&&GeometryTools.Far(m,l)>=0&&!chain.Contains(GeometryTools.Far(m,l))&&m.Sectors[GeometryTools.Far(m,l)].FloorTexture==m.Sectors[start].FloorTexture);if(next==null)break;current=GeometryTools.Far(m,next);}Point p=GeometryTools.Center(m,start);w.Write((byte)trigger.Tag);W(w,p.X);W(w,p.Y);W(w,m.Sectors[start].Floor);w.Write((byte)chain.Count);foreach(int s in chain)w.Write((byte)s);info.Stairs++;}W(w,-1);});}
    }
}



