using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class MapCanvas {
        internal InspectionSession Inspection;
        internal Action InspectionChanged;
        internal bool Inspecting {get{return Inspection!=null&&Inspection.Map==Map;}}
        internal void FitTest(){
            if(!Inspecting||Inspection.Kind==MapCheck.Spawns){Fit();return;}
            var state=Inspection;
            Point a=state.A,b=state.Kind==MapCheck.Blast?a:state.B;
            int extra=state.Kind==MapCheck.Blast&&state.Blast!=null?
                (state.Explosion==1?512:Math.Max(128,state.Blast.MaxRadius+48)):128;
            cx=(a.X+b.X)/2f;cy=(a.Y+b.Y)/2f;
            zoom=Math.Max(.015f,Math.Min(3,Math.Min((Width-30f)/(Math.Abs(a.X-b.X)+2*extra),(Height-110f)/(Math.Abs(a.Y-b.Y)+2*extra))));
            Invalidate();
        }
        internal void FocusResult(InspectionRow row){
            if(row==null||Map==null)return;
            if(row.Line){
                var w=Map.Walls[row.Id];var a=Map.Vertices[w.Start];var b=Map.Vertices[w.End];
                cx=(a.X+b.X)/2f;cy=(a.Y+b.Y)/2f;
            }else{
                var t=Map.Things[row.Id];cx=t.X;cy=t.Y;
            }
            zoom=Math.Max(.52f,zoom);Invalidate();
        }
        bool InspectClick(MouseEventArgs e){
            if(!Inspecting||e.Button==MouseButtons.Middle||spacePan&&e.Button==MouseButtons.Left)return false;
            if(e.Button==MouseButtons.Left||e.Button==MouseButtons.Right){
                var p=World(e.X,e.Y);
                Inspection.Place(e.Button==MouseButtons.Left,p,(ModifierKeys&Keys.Shift)!=0?0:PickRadius);
                if(InspectionChanged!=null)InspectionChanged();
                Invalidate();
            }
            return true;
        }
        static readonly Color CheckBlue=Color.FromArgb(90,196,255),CheckGold=Color.FromArgb(255,195,70),
            CheckRed=Color.FromArgb(255,91,74),CheckGreen=Color.FromArgb(71,238,167),CheckInk=Color.FromArgb(13,23,33);
        void GuideLine(Graphics g,PointF a,PointF b,Color color,float width,bool dashed){
            using(var border=new Pen(Color.FromArgb(200,CheckInk),width+2.6f))
            using(var line=new Pen(color,width)){
                if(dashed)line.DashStyle=DashStyle.Dash;
                g.DrawLine(border,a,b);g.DrawLine(line,a,b);
            }
        }
        void MarkLine(Graphics g,int index,Color color,float size){
            if(index<0||index>=Map.Walls.Count)return;
            Wall w=Map.Walls[index];GuideLine(g,Screen(Map.Vertices[w.Start]),Screen(Map.Vertices[w.End]),color,size,false);
        }
        void Badge(Graphics g,PointF p,Color color,string text){
            float r=String.IsNullOrEmpty(text)?6:10;
            using(var bg=new SolidBrush(CheckInk))g.FillEllipse(bg,p.X-r-1,p.Y-r-1,2*r+2,2*r+2);
            using(var pen=new Pen(color,2))g.DrawEllipse(pen,p.X-r,p.Y-r,2*r,2*r);
            if(!String.IsNullOrEmpty(text))
                TextRenderer.DrawText(g,text,Font,new Rectangle((int)p.X-13,(int)p.Y-11,26,22),color,
                    TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
        }
        void MarkObject(Graphics g,int i,Color color,string text){Badge(g,Screen(Inspection.Data.Position(i)),color,text);}
        void ShowPair(Graphics g,InspectionSession s,Color color){
            var a=Screen(s.A);var b=Screen(s.B);
            GuideLine(g,a,b,color,2.4f,true);Badge(g,a,CheckBlue,"A");Badge(g,b,CheckGold,"B");
        }
        void Tile(Graphics g,int cell,Color color){
            var grid=Inspection.Data.Grid;var pt=Screen(grid.Corner(cell));float width=128*zoom;
            using(var brush=new SolidBrush(color))g.FillRectangle(brush,pt.X,pt.Y-width,width,width);
        }
        void DrawGridCheck(Graphics g,InspectionSession s){
            var grid=s.Data.Grid;var path=s.Path;
            float size=128*zoom;
            using(var pen=new Pen(Color.FromArgb(132,CheckBlue),1)){
                var pt=Screen(new Point(grid.X,grid.Y));
                for(int i=0;i<=grid.Width;i++)g.DrawLine(pen,pt.X+i*size,pt.Y,pt.X+i*size,pt.Y-grid.Height*size);
                for(int i=0;i<=grid.Height;i++)g.DrawLine(pen,pt.X,pt.Y-i*size,pt.X+grid.Width*size,pt.Y-i*size);
            }
            int current=grid.Cell(s.B.X,s.B.Y);
            foreach(int i in path.Cells)Tile(g,i,Color.FromArgb(current==i?97:50,CheckBlue));
            float rad=path.Radius*zoom;
            var a=Screen(s.A);var b=Screen(s.B);
            using(var brush=new Pen(Color.FromArgb(63,CheckGold),Math.Max(1,rad*2))){
                brush.StartCap=brush.EndCap=LineCap.Round;
                g.DrawLine(brush,a,b);
            }
            foreach(int id in path.Lines)
                if(!path.Forward.ContainsKey(id)&&!path.Backward.ContainsKey(id))MarkLine(g,id,CheckBlue,1.3f);
            foreach(int id in path.Backward.Keys)MarkLine(g,id,CheckGold,2.8f);
            foreach(int id in path.Forward.Keys)MarkLine(g,id,CheckRed,3.8f);
            using(var ring=new Pen(CheckGold,1.6f))g.DrawEllipse(ring,b.X-rad,b.Y-rad,2*rad,2*rad);
            ShowPair(g,s,path.Forward.Count!=0?CheckRed:CheckGreen);
        }
        void DrawBlastCheck(Graphics g,InspectionSession s){
            var p=Screen(s.A);var blast=s.Blast;
            if(s.Explosion!=1&&blast.MaxRadius>0){
                float extent=blast.MaxRadius*zoom;
                using(var brush=new SolidBrush(Color.FromArgb(41,CheckGold)))g.FillRectangle(brush,p.X-extent,p.Y-extent,2*extent,2*extent);
                using(var pen=new Pen(CheckGold,1.8f)){
                    g.DrawRectangle(pen,p.X-extent,p.Y-extent,2*extent,2*extent);
                    if(blast.MinRadius!=blast.MaxRadius){
                        extent=blast.MinRadius*zoom;pen.DashStyle=DashStyle.Dash;
                        g.DrawRectangle(pen,p.X-extent,p.Y-extent,2*extent,2*extent);
                    }
                }
            }
            int focus=s.Highlight==null?-1:s.Highlight.Id;
            if(blast.Exposed.Count+blast.Shielded.Count<=16||focus>=0){
                foreach(int i in blast.Exposed.Concat(blast.Shielded))
                    if(focus<0||i==focus)GuideLine(g,p,Screen(s.Data.Position(i)),blast.Cover.ContainsKey(i)?CheckBlue:CheckGold,1.5f,true);
            }
            foreach(int id in blast.Cover.Values.Distinct())MarkLine(g,id,CheckRed,3);
            foreach(int i in blast.Shielded)MarkObject(g,i,CheckBlue,null);
            foreach(int i in blast.Exposed)MarkObject(g,i,CheckGold,"X");
            Badge(g,p,CheckRed,"+");
        }
        void DrawSpawns(Graphics g,InspectionSession s){
            var roster=s.Data.Roster;
            for(int i=0;i<Map.Things.Count;i++){
                var t=Map.Things[i];var point=Screen(s.Data.Position(i));
                if(t.Type==0||t.Type==4)continue;
                if(roster.Status[i]==SpawnStatus.Full)Badge(g,point,CheckRed,"X");
                else if(roster.Status[i]==SpawnStatus.Extra)Badge(g,point,CheckGold,"+");
                else if(roster.Loaded(i)){
                    using(var brush=new SolidBrush((t.Flags&64)!=0?CheckGreen:CheckBlue))
                        g.FillEllipse(brush,point.X-3,point.Y-3,6,6);
                }else using(var faint=new Pen(Color.FromArgb(100,Theme.Muted)))g.DrawEllipse(faint,point.X-2,point.Y-2,4,4);
            }
            foreach(var pair in s.StartNotes)MarkObject(g,pair.Key,pair.Value==null?CheckGold:CheckRed,pair.Value==null?"D":"X");
            for(int i=0;i<Map.Things.Count;i++)if(Map.Things[i].Type==0)MarkObject(g,i,CheckGreen,"P");
        }
        void DrawInspection(Graphics g){
            var s=Inspection;if(!Inspecting||s.Error!=null||s.Data==null)return;
            if(s.Kind==MapCheck.Sight){
                var sight=s.Sight;
                foreach(int sector in new[]{sight.From,sight.To}.Distinct())if(sector>=0)
                    using(var path=SectorPath(sector))using(var brush=new SolidBrush(Color.FromArgb(68,sector==sight.From?CheckBlue:CheckGold)))g.FillPath(brush,path);
                foreach(var hit in sight.Crossings)MarkLine(g,hit.Line,hit.Obstruction==null?CheckGreen:CheckRed,hit.Obstruction==null?2:3.6f);
                ShowPair(g,s,sight.Visible?CheckGreen:CheckRed);
                foreach(var hit in sight.Crossings.Where(x=>x.Obstruction!=null)){
                    var a=Screen(s.A);var b=Screen(s.B);float t=(float)hit.Fraction;
                    Badge(g,new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t),CheckRed,"X");
                }
            }else if(s.Kind==MapCheck.Collision)DrawGridCheck(g,s);
            else if(s.Kind==MapCheck.Blast)DrawBlastCheck(g,s);
            else DrawSpawns(g,s);
            if(s.Highlight!=null){
                if(s.Highlight.Line)MarkLine(g,s.Highlight.Id,Color.White,4);
                else{
                    PointF p=Screen(s.Data.Position(s.Highlight.Id));
                    using(var outer=new Pen(CheckInk,4))g.DrawEllipse(outer,p.X-14,p.Y-14,28,28);
                    using(var ring=new Pen(Color.White,2))g.DrawEllipse(ring,p.X-14,p.Y-14,28,28);
                }
            }
        }
    }
}
