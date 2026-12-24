using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    internal sealed class CollisionPath {
        internal readonly List<int> Cells=new List<int>(),Lines=new List<int>();
        internal readonly List<int> Clearance=new List<int>();
        internal readonly Dictionary<int,string> Forward=new Dictionary<int,string>(),Backward=new Dictionary<int,string>();
        internal bool Outside;
        internal int Radius,Height;
        internal double Narrowest=Double.PositiveInfinity;
    }

    // BLOCKMAP offsets are relative to the HIGH byte of their own entry.
    // Repeated offsets and conservative line lists are intentional.
    internal sealed class MapCollisionGrid {
        internal readonly int X,Y,Width,Height;
        internal readonly int[][] Lines;
        internal readonly string Source;
        int left,right,bottom,top;
        internal int Cell(int x,int y){
            int col=(x-X)>>7,row=(y-Y)>>7;
            // The final rows/columns of broad PWADs hold all lines beyond
            // the signed-stride limit. Match the native clamp inside the map.
            if(col<0&&x>=left)col=0;
            if(col>=Width&&x<=right)col=Width-1;
            if(row<0&&y>=bottom)row=0;
            if(row>=Height&&y<=top)row=Height-1;
            return col<0||row<0||col>=Width||row>=Height?-1:row*Width+col;
        }
        internal Point Corner(int cell){return new Point(X+128*(cell%Width),Y+128*(cell/Width));}
        internal MapCollisionGrid(Rom rom,Map map){
            left=bottom=int.MaxValue;right=top=int.MinValue;
            if(map.NewRoom&&!map.EditGeometry){
                Source="Room compiler";
                X=-map.RoomWidth/2;Y=-map.RoomHeight/2;Width=map.RoomWidth/128+1;Height=map.RoomHeight/128+1;
                Lines=Enumerable.Repeat(Enumerable.Range(0,6).ToArray(),Width*Height).ToArray();
                return;
            }
            byte[] data;
            if(map.EditGeometry||rom==null){
                data=NativeCompiler.Blockmap(map);Source="Edited map";
            }else{
                int start=rom.B(map.Slot,0x363e),end=rom.B(map.Slot,0x3674);
                Bin.Require(end>start&&end<=rom.Bytes.Length,"Invalid ROM BLOCKMAP boundaries.");
                data=Bin.Slice(rom.Bytes,start,end-start);Source="ROM";
            }
            Bin.Require(data.Length>=8,"The BLOCKMAP header is incomplete.");
            X=Bin.S16(data,0);Y=Bin.S16(data,2);Width=data[4];Height=data[5];
            if(Width==63&&map.Vertices.Count>0){
                left=map.Vertices.Min(p=>p.X);right=map.Vertices.Max(p=>p.X);
            }
            if(Height==128&&map.Vertices.Count>0){
                bottom=map.Vertices.Min(p=>p.Y);top=map.Vertices.Max(p=>p.Y);
            }
            int count=Width*Height;
            Bin.Require(count>0&&6+count*2<=data.Length,"The BLOCKMAP dimensions exceed its allocation.");
            Lines=new int[count][];
            var lists=new Dictionary<int,int[]>();
            for(int i=0;i<count;i++){
                int entry=6+i*2,p=entry+1+Bin.U16(data,entry);
                int[] list;
                if(!lists.TryGetValue(p,out list)){
                    Bin.Require(p>=6+count*2,"BLOCKMAP cell "+i+" points inside the index.");
                    var ids=new List<int>();
                    for(int j=p;;j+=2){
                        Bin.Require(j+2<=data.Length,"BLOCKMAP cell "+i+" has no terminator.");
                        int id=Bin.U16(data,j);if(id==65535)break;
                        Bin.Require(id<map.Walls.Count,"BLOCKMAP cell "+i+" references a missing linedef.");
                        ids.Add(id);
                    }
                    lists.Add(p,list=ids.ToArray());
                }
                Lines[i]=list;
            }
        }
        // rlmove.a _RLMoveXYP walks the rectangle between the endpoints
        // padded by (diameter / 2) + 1 and deduplicates all candidate lines.
        internal CollisionPath Trace(Point a,Point b,int radius,int height){
            var result=new CollisionPath{Radius=radius,Height=height};
            int pad=radius+1;
            int x0=(Math.Min(a.X,b.X)-pad-X)>>7,x1=(Math.Max(a.X,b.X)+pad-X)>>7;
            int y0=(Math.Min(a.Y,b.Y)-pad-Y)>>7,y1=(Math.Max(a.Y,b.Y)+pad-Y)>>7;
            result.Outside=Cell(a.X,a.Y)<0||Cell(b.X,b.Y)<0;
            x0=Math.Min(Width-1,Math.Max(0,x0));x1=Math.Min(Width-1,Math.Max(0,x1));
            y0=Math.Min(Height-1,Math.Max(0,y0));y1=Math.Min(Height-1,Math.Max(0,y1));
            int dx=b.X<a.X?-1:1,dy=b.Y<a.Y?-1:1;
            var seen=new HashSet<int>();
            for(int row=dy<0?y1:y0;row>=y0&&row<=y1;row+=dy)
                for(int col=dx<0?x1:x0;col>=x0&&col<=x1;col+=dx){
                    int cell=row*Width+col;result.Cells.Add(cell);
                    foreach(int id in Lines[cell])if(seen.Add(id))result.Lines.Add(id);
                }
            return result;
        }
    }
}
