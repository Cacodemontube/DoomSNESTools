using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // All ray work happens on the scanner. Paint only transforms a wireframe,
    // a short list of pins and the boundaries reached at the current bearing.
    internal sealed class ViewRiskMap:Control {
        Map map;
        List<PwadViewPoint> pins;
        int mode;
        internal bool HighDetail=true;
        PwadViewPoint eye;
        HashSet<int> visible;
        internal HashSet<int> SelectedBoundaries;
        float scale,cx,cy;
        bool zoom;
        internal Action<int> Pick;
        internal Action<int,int> Inspect;
        internal Action<int> Aim;
        internal bool Zoomed { get{return zoom;} set{zoom=value;Invalidate();} }

        internal ViewRiskMap(){
            Name="ViewRiskMap";Dock=DockStyle.Fill;Margin=Padding.Empty;
            DoubleBuffered=true;ResizeRedraw=true;Cursor=Cursors.Cross;
            AccessibleName="Map of estimated floor and ceiling use by viewing angle";
        }
        internal static Color Pin(int records,int metric=0,bool highDetail=true){
            if(metric==1)records=PwadViewSurvey.WallLoad(records,highDetail);
            int limit=metric>=2?PwadVisibility.SegmentLimit:metric==1?PwadViewSurvey.WallBudget(highDetail):PwadViewSurvey.Limit;
            // Strip pressure above the 1995 threshold is a warning. A
            // separate full-view estimate can reach the hard segment cap.
            if(records>limit)return metric>=2?Color.FromArgb(255,118,92):Color.FromArgb(255,183,66);
            if(records>=limit*4/5)return metric>=2?Color.FromArgb(255,199,84):Color.FromArgb(121,205,252);
            return Color.FromArgb(117,222,188);
        }
        internal void LayoutMap(Map source,PwadViewSurvey scan,int metric){
            map=source;mode=metric;pins=scan.Ranked(mode);eye=null;visible=null;Invalidate();
        }
        internal void FocusView(PwadViewPoint p,HashSet<int> lines){
            eye=p;visible=lines;Invalidate();
        }
        internal PointF ScreenPoint(int x,int y){
            return new PointF(Width*.5f+(x-cx)*scale,Height*.5f+(cy-y)*scale);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(map==null||scale<=0)return;
            int x=(int)Math.Round(cx+(e.X-Width*.5f)/scale),y=(int)Math.Round(cy-(e.Y-Height*.5f)/scale);
            if(e.Button==MouseButtons.Right&&eye!=null){
                Aim((int)(Math.Round(Math.Atan2(y-eye.Y,x-eye.X)*180/Math.PI)+360)%360);
                return;
            }
            if(e.Button!=MouseButtons.Left)return;
            int hit=-1;float radius=13*13;
            for(int i=0;i<pins.Count;i++){
                var v=pins[i];var p=ScreenPoint(v.X,v.Y);
                float dx=p.X-e.X,dy=p.Y-e.Y,d=dx*dx+dy*dy;
                if(d<radius){hit=i;radius=d;}
            }
            if(hit>=0)Pick(hit);else Inspect(x,y);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(e.Button!=MouseButtons.Right||eye==null||scale<=0||!Capture)return;
            var center=ScreenPoint(eye.X,eye.Y);
            int bearing=(int)(Math.Round(Math.Atan2(center.Y-e.Y,e.X-center.X)*180/Math.PI)+360)%360;
            if(bearing!=eye.Angle)Aim(bearing);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var bg=Color.FromArgb(10,22,28);
            g.Clear(bg);scale=0;
            if(map==null||Width<64||Height<64)return;
            float x0=map.Vertices.Min(p=>p.X),x1=map.Vertices.Max(p=>p.X);
            float y0=map.Vertices.Min(p=>p.Y),y1=map.Vertices.Max(p=>p.Y);
            scale=Math.Min((Width-44)/Math.Max(1f,x1-x0),(Height-44)/Math.Max(1f,y1-y0));
            cx=.5f*(x0+x1);cy=.5f*(y0+y1);
            if(zoom&&eye!=null){
                cx=eye.X;cy=eye.Y;
                scale=Math.Max(scale*2.5f,Math.Min(Width,Height)/1216f);
            }
            var pts=map.Vertices.Select(p=>ScreenPoint(p.X,p.Y)).ToArray();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var grid=new Pen(Color.FromArgb(23,39,47))){
                float step=scale*128;while(step<36)step*=2;
                var origin=ScreenPoint(0,0);
                for(float x=origin.X%step;x<Width;x+=step)g.DrawLine(grid,x,0,x,Height);
                for(float y=origin.Y%step;y<Height;y+=step)g.DrawLine(grid,0,y,Width,y);
            }
            var center=eye==null?PointF.Empty:ScreenPoint(eye.X,eye.Y);
            var tint=Pin(eye==null?0:eye.Value(mode),mode,HighDetail);
            float radius=Math.Min(Width,Height)*.47f;
            if(eye!=null){
                using(var fan=new GraphicsPath()){
                    float span=mode>=2?90f:36.87f;
                    fan.AddPie(center.X-radius,center.Y-radius,radius*2,radius*2,-eye.Angle-span/2,span);
                    using(var fill=new SolidBrush(Color.FromArgb(56,tint)))g.FillPath(fill,fan);
                    using(var line=new Pen(Color.FromArgb(175,tint),1.25f))g.DrawPath(line,fan);
                }
            }
            using(var solid=new Pen(Color.FromArgb(194,215,221),1.3f))
            using(var portal=new Pen(Color.FromArgb(70,102,113)))
            using(var hot=new Pen(Color.FromArgb(255,225,129),2.3f)){
                for(int pass=0;pass<2;pass++){
                    for(int i=0;i<map.Walls.Count;i++){
                        if((visible!=null&&visible.Contains(i))!=(pass==1))continue;
                        var w=map.Walls[i];
                        g.DrawLine(pass==1?hot:w.BackFace>=0?portal:solid,pts[w.Start],pts[w.End]);
                    }
                }
            }
            if(SelectedBoundaries!=null){
                using(var focus=new Pen(Color.FromArgb(74,225,249),2.6f)){
                    foreach(int i in SelectedBoundaries){
                        var wall=map.Walls[i];g.DrawLine(focus,pts[wall.Start],pts[wall.End]);
                    }
                }
            }
            if(eye!=null){
                double a=eye.Angle*Math.PI/180;
                using(var line=new Pen(Color.White,2.4f)){
                    line.EndCap=LineCap.ArrowAnchor;
                    g.DrawLine(line,center,new PointF(center.X+(float)Math.Cos(a)*39,center.Y-(float)Math.Sin(a)*39));
                }
            }
            int selected=-1;
            for(int i=pins.Count-1;i>=0;i--){
                var p=pins[i];
                if(eye!=null&&eye.X==p.X&&eye.Y==p.Y){selected=i;continue;}
                DrawPin(g,ScreenPoint(p.X,p.Y),i,Pin(p.Value(mode),mode,HighDetail),false);
            }
            if(eye!=null)DrawPin(g,center,selected,tint,true);
            TextRenderer.DrawText(g,"N \u2191",Font,new Rectangle(5,5,45,20),Color.LightSteelBlue,Color.FromArgb(10,22,28),
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        void DrawPin(Graphics g,PointF p,int i,Color color,bool chosen){
            int x=(int)Math.Round(p.X),y=(int)Math.Round(p.Y),r=chosen?12:10;
            if(x< -r||x>Width+r||y< -r||y>Height+r)return;
            using(var fill=new SolidBrush(color))
            using(var edge=new Pen(chosen?Color.White:Color.FromArgb(7,22,30),chosen?2:1)){
                g.FillEllipse(fill,x-r,y-r,2*r,2*r);g.DrawEllipse(edge,x-r,y-r,2*r,2*r);
            }
            TextRenderer.DrawText(g,i<0?"+":(i+1).ToString(),Font,new Rectangle(x-r,y-r,2*r+1,2*r+1),Color.FromArgb(10,20,28),
                TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
}
