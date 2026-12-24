using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // The preview uses the WAD's own linedefs or the exact fitted map.
    // It doesn't parse PC nodes, build the SNES tree or load a game at paint time.
    internal sealed class ConversionMapPreview:Control {
        sealed class Sketch {
            public struct Line {public int A,B;public bool Portal,Exit;}
            public PointF[] Points;
            public Line[] Walls;
            public PointF? Start;
            public int Sectors,Vertices,Things,Exits;
            public float Left,Right,Top,Bottom;
            public void Finish(){
                Bin.Require(Walls.Length>0,"This level has no linedefs.");
                var used=new HashSet<int>();
                foreach(var line in Walls){
                    Bin.Require(line.A>=0&&line.B>=0&&line.A<Points.Length&&line.B<Points.Length,
                        "A linedef references an invalid vertex.");
                    used.Add(line.A);used.Add(line.B);
                    if(line.Exit)Exits++;
                }
                Vertices=used.Count;
                Left=used.Min(i=>Points[i].X);Right=used.Max(i=>Points[i].X);
                Top=used.Max(i=>Points[i].Y);Bottom=used.Min(i=>Points[i].Y);
            }
            static bool Exit(int type){return type==11||type==52||type==51||type==124;}
            internal static Sketch Read(WadFile source,string name){
                var data=source.Map(name);
                var v=data["VERTEXES"];var l=data["LINEDEFS"];var t=data["THINGS"];
                Bin.Require(v.Length%4==0&&l.Length%14==0&&t.Length%10==0&&data["SECTORS"].Length%26==0,
                    "Incomplete map records. See Report for details.");
                Bin.Require(l.Length/14<=65535,"Map too large for the quick preview.");
                var result=new Sketch{Points=new PointF[Math.Min(65536,v.Length/4)],Walls=new Line[l.Length/14],
                                      Sectors=data["SECTORS"].Length/26,Things=t.Length/10};
                for(int i=0;i<result.Points.Length;i++)
                    result.Points[i]=new PointF(Bin.S16(v,4*i),Bin.S16(v,4*i+2));
                for(int i=0;i<result.Walls.Length;i++){
                    int p=14*i;
                    result.Walls[i]=new Line{A=Bin.U16(l,p),B=Bin.U16(l,p+2),Exit=Exit(Bin.U16(l,p+6)),Portal=Bin.U16(l,p+12)!=65535};
                }
                for(int p=0;p<t.Length;p+=10)if(Bin.U16(t,p+6)==1){
                    result.Start=new PointF(Bin.S16(t,p),Bin.S16(t,p+2));break;
                }
                result.Finish();
                return result;
            }
            internal static Sketch Read(Map map){
                var result=new Sketch{
                    Points=map.Vertices.Select(p=>new PointF(p.X,p.Y)).ToArray(),
                    Walls=map.Walls.Select(w=>new Line{A=w.Start,B=w.End,Portal=w.BackFace>=0,Exit=Exit(w.Type)}).ToArray(),
                    Sectors=map.Sectors.Count,Things=map.Things.Count
                };
                var start=map.Things.FirstOrDefault(t=>t.Type==0);
                if(start!=null)result.Start=new PointF(start.X,start.Y);
                result.Finish();
                return result;
            }
        }

        WadFile source;
        string name,problem,empty;
        LevelRecommendation review;
        Sketch before,after;
        bool original;
        Bitmap drawing;
        int palette;
        public bool Comparing {get{return original;}}
        public bool CanCompare {get{return after!=null;}}
        public ConversionMapPreview(){
            Name="LevelFitPreview";DoubleBuffered=true;ResizeRedraw=true;
            AccessibleRole=AccessibleRole.Graphic;
        }
        void ClearImage(){if(drawing!=null){drawing.Dispose();drawing=null;}}
        protected override void Dispose(bool disposing){if(disposing)ClearImage();base.Dispose(disposing);}
        public void Bind(WadFile file,string level,LevelRecommendation advice,string noData){
            if(source==file&&name==level&&review==advice&&empty==noData)return;
            source=file;name=level;review=advice;empty=noData;
            before=null;after=null;original=false;problem=null;ClearImage();
            if(source!=null&&name!=null){
                try{
                    before=Sketch.Read(source,name);
                    if(review!=null&&review.Result!=null)after=Sketch.Read(review.Result);
                }catch(InvalidDataException ex){problem=ex.Message;}
            }
            Describe();Invalidate();
        }
        internal void RefreshSurvey(){ClearImage();Invalidate();}
        public void Compare(){
            if(!CanCompare)return;
            original=!original;ClearImage();Describe();Invalidate();
        }
        void Describe(){
            var map=original||after==null?before:after;
            AccessibleName=map==null?problem??empty:(map==before?"PWAD ":"SNES ")+name+", "+
                map.Walls.Length+" linedefs, "+map.Sectors+" sectors, "+(map==after?review.Info.Vertices:map.Vertices)+" vertices";
        }
        static readonly TextFormatFlags Line=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
        void Write(Graphics g,string text,Rectangle rect,Color color,bool bold=false,bool right=false){
            var flags=Line|(right?TextFormatFlags.Right:0);
            if(bold){using(var font=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(g,text,font,rect,color,flags);}
            else TextRenderer.DrawText(g,text,Font,rect,color,flags);
        }
        static void Fill(Graphics g,Color color,int x,int y,int width,int height){
            using(var brush=new SolidBrush(color))g.FillRectangle(brush,x,y,width,height);
        }
        static Color Readable(Color color){return AeroClientStyle.Readable(color,Theme.Panel);}
        void Meter(Graphics g,int x,int y,int width,int height,string title,int count,int maximum){
            Color ink=count>maximum?Readable(Theme.ErrorText):Readable(Theme.Accent);
            string number=count.ToString("N0")+" / "+maximum.ToString("N0");
            int len=TextRenderer.MeasureText(g,number,Font,new Size(width,height),Line).Width;
            Write(g,title,new Rectangle(x,y,width-len-4,height-8),Theme.Text);
            Write(g,number,new Rectangle(x,y,width,height-8),count>maximum?ink:Theme.Text,false,true);
            Fill(g,Theme.Blend(Theme.Panel,Theme.Text,.14f),x,y+height-8,width,4);
            Fill(g,ink,x,y+height-8,(int)Math.Round(width*Math.Min(1,count/(double)maximum)),4);
        }
        void DrawLayout(Graphics target,Rectangle bounds,Sketch map){
            int stamp=Theme.Text.ToArgb()^Theme.Accent.ToArgb()^Theme.Background.ToArgb()^Theme.Muted.ToArgb();
            if(drawing==null||drawing.Size!=bounds.Size||palette!=stamp){
                ClearImage();palette=stamp;drawing=new Bitmap(bounds.Width,bounds.Height);
                using(var g=Graphics.FromImage(drawing)){
                    g.Clear(Theme.Background);
                    using(var grid=new Pen(Theme.Blend(Theme.Background,Theme.Text,.06f))){
                        for(int x=bounds.Width/2%24;x<bounds.Width;x+=24)g.DrawLine(grid,x,0,x,bounds.Height);
                        for(int y=bounds.Height/2%24;y<bounds.Height;y+=24)g.DrawLine(grid,0,y,bounds.Width,y);
                    }
                    float scale=Math.Min((bounds.Width-28)/Math.Max(1f,map.Right-map.Left),
                                         (bounds.Height-22)/Math.Max(1f,map.Top-map.Bottom));
                    Func<PointF,PointF> fit=p=>new PointF(
                        bounds.Width*.5f+(p.X-(map.Left+map.Right)*.5f)*scale,
                        bounds.Height*.5f+((map.Top+map.Bottom)*.5f-p.Y)*scale);
                    var pts=map.Points.Select(fit).ToArray();
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    Color exit=AeroClientStyle.Readable(Color.FromArgb(245,165,73),Theme.Background);
                    Color start=AeroClientStyle.Readable(Theme.Accent,Theme.Background);
                    using(var wall=new Pen(Theme.Text,1.05f))
                    using(var portal=new Pen(Theme.Blend(Theme.Background,Theme.Mint,.55f),1f))
                    using(var border=new Pen(Theme.Background,2f))
                    using(var dot=new SolidBrush(start))
                    using(var door=new SolidBrush(exit)){
                        foreach(var w in map.Walls)g.DrawLine(w.Portal?portal:wall,pts[w.A],pts[w.B]);
                        foreach(var w in map.Walls)if(w.Exit){
                            float x=(pts[w.A].X+pts[w.B].X)/2,y=(pts[w.A].Y+pts[w.B].Y)/2;
                            g.DrawRectangle(border,x-3,y-3,6,6);g.FillRectangle(door,x-3,y-3,6,6);
                        }
                        if(map.Start.HasValue){
                            var p=fit(map.Start.Value);
                            g.DrawEllipse(border,p.X-4,p.Y-4,8,8);g.FillEllipse(dot,p.X-4,p.Y-4,8,8);
                        }
                        if(map==after&&review.ViewSurvey!=null&&review.ViewSurvey.Highlight>=0){
                            int metric=review.ViewSurvey.Highlight;
                            int watch=metric>=2?PwadVisibility.SegmentLimit*4/5:PwadViewSurvey.Watch;
                            foreach(var risk in review.ViewSurvey.Ranked(metric).Where(v=>v.Value(metric)>=watch).Take(5).Reverse()){
                                var p=fit(new PointF(risk.X,risk.Y));
                                using(var warn=new SolidBrush(ViewRiskMap.Pin(risk.Value(metric),metric))){
                                    g.DrawEllipse(border,p.X-5,p.Y-5,10,10);
                                    g.FillEllipse(warn,p.X-5,p.Y-5,10,10);
                                }
                            }
                            }
                    }
                }
            }
            target.DrawImageUnscaled(drawing,bounds.Location);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Theme.Panel);
            if(Width<100||Height<100)return;
            using(var border=new Pen(Theme.Border))g.DrawRectangle(border,0,0,Width-1,Height-1);
            if(before==null){
                Write(g,problem==null?"Base ROM campaign":"Preview unavailable",
                      new Rectangle(20,18,Width-40,26),Theme.Text,true);
                TextRenderer.DrawText(g,problem??empty,Font,new Rectangle(20,52,Width-40,Height-70),
                    Readable(Theme.Muted),TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                return;
            }
            bool fitted=after!=null&&!original;
            var map=fitted?after:before;
            int left=Math.Min(Width/2,Width-280),x=left+22,width=Width-x-15;
            int margin=13,lineHeight=Math.Max(22,Font.Height+3);
            Color muted=Readable(Theme.Muted);
            Write(g,name+"   /   "+(fitted?"SNES layout":"Original PWAD"),
                new Rectangle(margin,9,left-margin,lineHeight),Theme.Text,true);
            var view=new Rectangle(margin,lineHeight+15,left-margin,Height-2*lineHeight-29);
            if(view.Width>30&&view.Height>26)DrawLayout(g,view,map);
            int y=Height-lineHeight-9;
            using(var player=new SolidBrush(Readable(Theme.Accent)))
                g.FillEllipse(player,margin+1,y+lineHeight/2-4,8,8);
            Write(g,"Start",new Rectangle(margin+15,y,60,lineHeight),muted);
            Fill(g,Readable(Color.FromArgb(245,165,73)),margin+76,y+lineHeight/2-3,7,7);
            Write(g,map.Exits==1?"Exit":map.Exits+" exits",new Rectangle(margin+90,y,Math.Max(1,left-100),lineHeight),muted);
            if(fitted&&review.ViewSurvey!=null&&review.ViewSurvey.Highlight>=0&&left>236){
                int metric=review.ViewSurvey.Highlight,peak=review.ViewSurvey.Highest(metric);
                Fill(g,ViewRiskMap.Pin(peak,metric),margin+144,y+lineHeight/2-4,8,8);
                Write(g,(metric==3?"Stress ":metric==2?"Doors ":"~")+peak+(metric>=2?"/168":"/40"),new Rectangle(margin+158,y,left-158,lineHeight),Theme.Text,true);
            }
            Write(g,fitted?"SNES use and limits":"Source and SNES limits",new Rectangle(x,9,width,lineHeight),Theme.Text,true);
            int row=Math.Max(25,Math.Min(54,(Height-2*lineHeight-30)/(fitted?4:3)));
            int top=lineHeight+12;
            Meter(g,x,top,width,row,"Linedefs",map.Walls.Length,1118);
            Meter(g,x,top+row,width,row,"Sectors",map.Sectors,205);
            Meter(g,x,top+row*2,width,row,"Vertices",fitted?review.Info.Vertices:map.Vertices,1056);
            if(fitted)Meter(g,x,top+row*3,width,row,"Display RAM",review.Info.RenderBytes,review.Info.RenderBudget);
            string footer=fitted?(width<320?review.Moving+"/84 moving    "+review.Fixed+"/180 fixed":
                "Peak per skill    "+review.Moving+" / 84 moving    "+review.Fixed+" / 180 fixed"):
                map.Things.ToString("N0")+" objects    /    before conversion";
            Write(g,footer,new Rectangle(x,y,width,lineHeight),muted);
        }
    }
}
