using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // rlmove.a / rluse.a clamp the first and last cells, then use signed
    // byte MULT for row * (width * 2). A 64-column grid has stride -128.
    // Combine overflow columns into the corresponding edge list instead of
    // scaling the map or allowing the GSU to index unrelated ROM bytes.
    internal sealed class NativeCollisionGrid {
        const int MaxColumns=63,MaxRows=128,MaxLines=63;
        readonly int x,y,width,height;
        readonly List<int>[] cells;
        readonly int[] marks;
        int stamp;
        internal int Peak;
        internal bool Folded;
        static int Clamp(int x,int n){return Math.Max(0,Math.Min(n-1,x));}
        static bool Intersects(Point a,Point b,int x,int y){
            double enter=0,leave=1;
            for(int axis=0;axis<2;axis++){
                int start=axis==0?a.X:a.Y,delta=(axis==0?b.X:b.Y)-start;
                int low=axis==0?x:y;
                if(delta==0){if(start<low||start>low+128)return false;continue;}
                double t1=(low-start)/(double)delta,t2=(low+128-start)/(double)delta;
                enter=Math.Max(enter,Math.Min(t1,t2));leave=Math.Min(leave,Math.Max(t1,t2));
                if(enter>leave)return false;
            }
            return true;
        }
        // Select the sparser edge if the playable map extends beyond the
        // encoded grid. Test every original cell before folding its list.
        static int Margin(List<int>[] src,int nx,int ny,int columns){
            if(nx<=columns)return 0;
            int best=0,cost=int.MaxValue;
            for(int left=0;left<=nx-columns;left++){
                int peak=0;
                for(int yy=0;yy<ny;yy++){
                    var lo=new HashSet<int>();var hi=new HashSet<int>();
                    for(int i=0;i<left+2;i++)lo.UnionWith(src[yy*nx+i]);
                    for(int i=columns+left-2;i<nx;i++)hi.UnionWith(src[yy*nx+i]);
                    peak=Math.Max(peak,Math.Max(lo.Count,hi.Count));
                }
                int score=peak*256+Math.Abs(nx-columns-2*left);
                if(score<cost){best=left;cost=score;}
            }
            return best;
        }
        NativeCollisionGrid(Map m,int originX,int originY){
            int nx=(m.Vertices.Max(p=>p.X)-originX)/128+1,ny=(m.Vertices.Max(p=>p.Y)-originY)/128+1;
            Bin.Require(nx>0&&ny>0&&nx<=255&&ny<=255,"Blockmap dimensions overflow.");
            var raw=Enumerable.Range(0,nx*ny).Select(i=>new List<int>()).ToArray();
            for(int i=0;i<m.Walls.Count;i++){
                Wall line=m.Walls[i];Point a=m.Vertices[line.Start],b=m.Vertices[line.End];
                int x0=Math.Max(0,(Math.Min(a.X,b.X)-originX-1)/128),x1=(Math.Max(a.X,b.X)-originX)/128;
                int y0=Math.Max(0,(Math.Min(a.Y,b.Y)-originY-1)/128),y1=(Math.Max(a.Y,b.Y)-originY)/128;
                for(int cy=y0;cy<=y1;cy++)for(int cx=x0;cx<=x1;cx++)
                    if(Intersects(a,b,originX+cx*128,originY+cy*128))raw[cy*nx+cx].Add(i);
            }
            width=Math.Min(nx,MaxColumns);height=Math.Min(ny,MaxRows);
            int left=Margin(raw,nx,ny,width),bottom=(ny-height)/2;
            x=originX+left*128;y=originY+bottom*128;
            Folded=width!=nx||height!=ny;
            cells=raw;
            if(Folded){
                cells=Enumerable.Range(0,width*height).Select(i=>new List<int>()).ToArray();
                for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
                    var target=cells[Clamp(j-bottom,height)*width+Clamp(i-left,width)];
                    target.AddRange(raw[j*nx+i]);
                }
                for(int i=0;i<cells.Length;i++)if(cells[i].Count>1)cells[i]=cells[i].Distinct().OrderBy(id=>id).ToList();
            }
            marks=new int[m.Walls.Count];
            Peak=MaxInWindow(0,0,width-1,height-1);
        }
        // The native UseLines array holds 63 unique lines and a terminator.
        // Using an object can visit four neighboring cells in one query.
        int MaxInWindow(int x0,int y0,int x1,int y1){
            int max=0;
            for(int j=Math.Max(0,y0);j<=Math.Min(y1,height-1);j++)
                for(int i=Math.Max(0,x0);i<=Math.Min(x1,width-1);i++){
                    stamp++;int n=0;
                    for(int row=j;row<=j+1&&row<height;row++)
                        for(int col=i;col<=i+1&&col<width;col++)
                            foreach(int id in cells[row*width+col])if(marks[id]!=stamp){marks[id]=stamp;n++;}
                    max=Math.Max(max,n);
                }
            return max;
        }
        // Sharing a line list is safe only when every neighboring lookup
        // still fits. Do not charge a separate record for an identical list.
        void ShareLists(int cap=MaxLines){
            for(int ty=0;ty<height;ty+=2)for(int tx=0;tx<width;tx+=2){
                var tile=new List<int>();
                for(int yy=ty;yy<Math.Min(height,ty+2);yy++)for(int xx=tx;xx<Math.Min(width,tx+2);xx++)tile.Add(yy*width+xx);
                var union=tile.SelectMany(i=>cells[i]).Distinct().OrderBy(i=>i).ToList();
                if(union.Count==0||union.Count>MaxLines)continue;
                int old=tile.Select(i=>string.Join(",",cells[i])).Distinct().Sum(key=>key.Length==0?1:key.Split(',').Length+1);
                if(union.Count+1>=old)continue;
                var before=tile.Select(i=>cells[i]).ToArray();
                foreach(int i in tile)cells[i]=union;
                if(MaxInWindow(tx-1,ty-1,tx+1,ty+1)>cap)
                    for(int i=0;i<tile.Count;i++)cells[tile[i]]=before[i];
            }
            Peak=MaxInWindow(0,0,width-1,height-1);
        }
        NativeCollisionGrid(NativeCollisionGrid src,int left,int top,int nx,int ny) {
            width=nx;height=ny;x=src.x+left*128;y=src.y+top*128;
            Folded=true;marks=new int[src.marks.Length];
            cells=new List<int>[nx*ny];
            for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
                int x0=i==0?0:left+i,x1=i==nx-1?src.width-1:left+i;
                int y0=j==0?0:top+j,y1=j==ny-1?src.height-1:top+j;
                if(x0==x1&&y0==y1)cells[j*nx+i]=src.cells[y0*src.width+x0];
                else{
                    var ids=new List<int>();stamp++;
                    for(int yy=y0;yy<=y1;yy++)for(int xx=x0;xx<=x1;xx++)
                        foreach(int id in src.cells[yy*src.width+xx])if(marks[id]!=stamp){marks[id]=stamp;ids.Add(id);}
                    ids.Sort();cells[j*nx+i]=ids;
                }
            }
            Peak=MaxInWindow(0,0,width-1,height-1);
        }
        // Both lookup endpoints are clamped to the grid by rlmove and
        // rluse. Put all lines from each trimmed margin in its new edge.
        // Never move a vertex or discard a collision or use candidate.
        NativeCollisionGrid Trim(int cap){
            int left=0,top=0,right=width-1,bottom=height-1;
            for(int more=1;more!=0;){
                more=0;
                for(int side=0;side<4;side++){
                    bool xdir=side<2,low=(side&1)==0;
                    if(xdir?right-left<=2:bottom-top<=2)continue;
                    int first=xdir?top:left,last=xdir?bottom:right;
                    int from=low?0:(xdir?right:bottom)-2,to=low?(xdir?left:top)+2:(xdir?width:height)-1;
                    bool allowed=true;
                    for(int j=first;j<last&&allowed;j++){
                        int j0=j==first?0:j,j1=j+1==last?(xdir?height:width)-1:j+1;
                        stamp++;int n=0;
                        for(int k=j0;k<=j1&&allowed;k++)for(int p=from;p<=to&&allowed;p++)
                            foreach(int id in cells[xdir?k*width+p:p*width+k])
                                if(marks[id]!=stamp){marks[id]=stamp;if(++n>cap){allowed=false;break;}}
                    }
                    if(!allowed)continue;
                    more++;
                    if(side==0)left++;else if(side==1)right--;else if(side==2)top++;else bottom--;
                }
            }
            return left==0&&top==0&&right==width-1&&bottom==height-1?this:
                new NativeCollisionGrid(this,left,top,right-left+1,bottom-top+1);
        }
int Size(){
            var used=new HashSet<string>();
            // Count 16-bit cells and unique terminated line lists.
            int cost=cells.Length;
            foreach(var list in cells)if(used.Add(string.Join(",",list)))cost+=list.Count+1;
            return cost;
        }
        internal static byte[] Encode(Map map,NativeBuildInfo info){
            int minX=map.Vertices.Min(p=>p.X),minY=map.Vertices.Min(p=>p.Y);
            var grid=new NativeCollisionGrid(map,minX&~127,minY&~127);
            // Shift cell boundaries before giving up on a dense intersection.
            if(grid.Peak>MaxLines){
                int[] phases={8,40,72,104,24,56,88,120};
                foreach(int phase in phases){
                    var next=new NativeCollisionGrid(map,minX-phase,minY-phase);
                    if(next.Peak<grid.Peak)grid=next;
                    if(grid.Peak<=MaxLines)break;
                }
            }
            Bin.Require(grid.Peak<=MaxLines,"Collision lookup needs "+grid.Peak+" / 63 lines across neighboring cells. Simplify the densest junction.");
            grid.ShareLists();
            if(map.CompactGrid){
                int cost=grid.Size(),peak=grid.Peak;
                int maxX=map.Vertices.Max(p=>p.X),maxY=map.Vertices.Max(p=>p.Y);
                foreach(int phase in new[]{1,17,33,49,65,81,97,113}){
                    int x=minX-phase,y=minY-phase;
                    if(x<short.MinValue||y<short.MinValue||maxX-x>=255*128||maxY-y>=255*128)continue;
                    var trial=new NativeCollisionGrid(map,x,y);
                    if(trial.Peak>peak)continue;
                    trial=trial.Trim(Math.Min(peak,48));
                    trial.ShareLists(peak);
                    if(trial.Peak>peak)continue;
                    int bytes=trial.Size();
                    if(bytes<cost){grid=trial;cost=bytes;}
                }
            }
            if(info!=null){
                info.BlockColumns=grid.width;info.BlockRows=grid.height;
                info.BlockPeak=grid.Peak;info.FoldedBlocks=grid.Folded;
            }
            using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream)){
                w.Write((short)grid.x);w.Write((short)grid.y);
                w.Write((byte)grid.width);w.Write((byte)grid.height);
                long entries=stream.Position;w.Write(new byte[grid.cells.Length*2]);
                var lists=new Dictionary<string,int>();
                for(int i=0;i<grid.cells.Length;i++){
                    var ids=grid.cells[i];string key=string.Join(",",ids);int list;
                    if(!lists.TryGetValue(key,out list)){
                        list=(int)stream.Position;lists.Add(key,list);
                        foreach(int id in ids)w.Write((short)id);
                        w.Write((short)-1);
                    }
                    long end=stream.Position,entry=entries+i*2;
                    Bin.Require(list-entry-1<=65535,"Collision data exceeds the native bank offset range.");
                    stream.Position=entry;w.Write((ushort)(list-entry-1));stream.Position=end;
                }
                return stream.ToArray();
            }
        }
    }
}
