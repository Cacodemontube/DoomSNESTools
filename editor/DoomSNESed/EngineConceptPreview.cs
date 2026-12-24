using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace DoomSNESed {
    // Illustrative geometry only. This never runs the engine or edits a project.
    public sealed class EngineConceptPreview:UserControl {
        sealed class Diagram:Control {internal Action<Graphics,Rectangle> Draw;internal Diagram(){DoubleBuffered=true;Dock=DockStyle.Fill;}protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Draw!=null)Draw(e.Graphics,ClientRectangle);}}
        readonly Diagram diagram=new Diagram();readonly Label title=new Label(),caption=new Label();
        readonly Button animate=Theme.Button("Animate");readonly CheckBox computer=new CheckBox{Text="Computer map (sample)",AutoSize=true};
        readonly Timer timer=new Timer{Interval=80};readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();double seconds;bool playing;string kind;
        Color background,wall,floor,door,arrow,enemy;bool fills,rotate,overlay,enemies;int nativeSpeed;EnemyBehaviorMode behavior;
        public EngineConceptPreview(){Dock=DockStyle.Fill;MinimumSize=new Size(220,180);BackColor=Theme.Panel;
            title.Dock=DockStyle.Top;title.Height=32;title.Padding=new Padding(10,8,0,0);title.ForeColor=Theme.Accent;
            caption.Dock=DockStyle.Bottom;caption.Height=76;caption.Padding=new Padding(10,5,10,5);caption.ForeColor=Theme.Muted;caption.Font=new Font("Segoe UI",8.5f);
            var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=40,WrapContents=false};animate.AutoSize=false;animate.Width=88;computer.Margin=new Padding(8,10,0,0);actions.Controls.Add(animate);actions.Controls.Add(computer);
            diagram.Draw=Draw;Controls.Add(diagram);Controls.Add(caption);Controls.Add(actions);Controls.Add(title);
            animate.Click+=delegate{playing=!playing;if(playing){seconds=0;clock.Restart();timer.Start();animate.Text="Pause";}else Stop();};computer.CheckedChanged+=delegate{diagram.Invalidate();};
            timer.Tick+=delegate{var form=FindForm();if(!Visible||form==null||form.WindowState==FormWindowState.Minimized){Stop();return;}seconds=clock.Elapsed.TotalSeconds;diagram.Invalidate();if(seconds>=12)Stop();};
            VisibleChanged+=delegate{if(!Visible)Stop();};
        }
        public void Stop(){playing=false;timer.Stop();clock.Stop();animate.Text="Animate";}
        public void SetSubject(object subject){Stop();seconds=0;var map=subject as AutomapProperties;var actor=subject as EnemyProperties;
            if(map!=null){kind="automap";background=map.Color(map.Background);wall=map.Color(map.Wall);floor=map.Color(map.Floor);door=map.Color(map.Ceiling);arrow=map.Color(map.Arrows);enemy=map.Color(map.EnemyColor);fills=map.SectorColors;rotate=map.Rotate;overlay=map.Overlay;enemies=map.ShowEnemies;computer.Visible=true;title.Text="AUTOMAP STYLE SAMPLE";caption.Text="Sample geometry with your staged colors and options. Animate to reveal areas. This is not a map renderer or a performance estimate.";}
            else if(actor!=null){kind="enemy";nativeSpeed=actor.Speed;behavior=actor.Behavior;computer.Visible=false;title.Text="TARGETING & MOVEMENT";caption.Text="Illustration: "+behavior+", native speed "+nativeSpeed+". Dots show targeting intent; collision, attack timing and exact movement require testing in game.";}
            else kind=null;diagram.Invalidate();
        }
        void Draw(Graphics g,Rectangle bounds){g.Clear(Theme.Background);if(bounds.Width<20||bounds.Height<20||kind==null)return;g.SmoothingMode=SmoothingMode.AntiAlias;var saved=g.Save();try{
            float scale=Math.Min((bounds.Width-24)/240f,(bounds.Height-24)/150f);g.TranslateTransform(bounds.Width/2f,bounds.Height/2f);g.ScaleTransform(scale,scale);
            if(kind=="automap")DrawMap(g);else DrawEnemy(g);
        }finally{g.Restore(saved);}}
        void DrawMap(Graphics g){using(var bg=new SolidBrush(background))g.FillRectangle(bg,-120,-75,240,150);
            if(overlay){using(var horizon=new SolidBrush(Theme.Blend(Theme.Background,Theme.Raised,.65f)))g.FillRectangle(horizon,-120,-75,240,70);using(var ground=new SolidBrush(Theme.Blend(Theme.Panel,Theme.Border,.3f)))g.FillRectangle(ground,-120,-5,240,80);}
            if(rotate)g.RotateTransform((float)(Math.Sin(seconds*.65)*16));
            var rooms=new[]{new Rectangle(-96,-43,60,86),new Rectangle(-36,-12,62,24),new Rectangle(26,-43,65,86)};
            int visible=computer.Checked?3:seconds>4?3:seconds>1.5?2:1;
            for(int i=0;i<visible;i++){if(fills)using(var brush=new SolidBrush(i==2?door:floor))g.FillRectangle(brush,rooms[i]);using(var pen=new Pen(i==1?floor:wall,2))g.DrawRectangle(pen,rooms[i]);}
            float x=-68+(float)Math.Min(1,seconds/7)*126;using(var pen=new Pen(arrow,2))g.DrawLines(pen,new[]{new PointF(x+7,-7),new PointF(x-5,0),new PointF(x+7,7),new PointF(x+3,0),new PointF(x+7,-7)});
            if(enemies&&visible==3)using(var pen=new Pen(enemy,2))g.DrawLines(pen,new[]{new PointF(66,-27),new PointF(60,-20),new PointF(66,-13)});
        }
        void DrawEnemy(Graphics g){using(var pen=new Pen(Theme.Grid)){for(int gx=-120;gx<=120;gx+=20)g.DrawLine(pen,gx,-75,gx,75);for(int gy=-75;gy<=75;gy+=20)g.DrawLine(pen,-120,gy,120,gy);}
            float pace=(float)Math.Max(.3,Math.Min(2.5,Math.Log(1+nativeSpeed)/4));float x=-55+(float)Math.Sin(seconds*pace)*24,y=(float)Math.Cos(seconds*pace)*15;
            Color actorColor=behavior==EnemyBehaviorMode.Friendly?Theme.Mint:Theme.Accent;var actor=new PointF(x,y);var player=new PointF(78,30);var rival=new PointF(78,-36);
            if(behavior!=EnemyBehaviorMode.Docile)using(var pen=new Pen(actorColor,1.5f)){pen.DashStyle=DashStyle.Dash;var target=behavior==EnemyBehaviorMode.Friendly?rival:player;g.DrawLine(pen,actor,target);}
            using(var brush=new SolidBrush(actorColor))g.FillEllipse(brush,x-7,y-7,14,14);using(var brush=new SolidBrush(Theme.Mint))g.FillPolygon(brush,new[]{new PointF(player.X,player.Y-8),new PointF(player.X-7,player.Y+6),new PointF(player.X+7,player.Y+6)});using(var brush=new SolidBrush(Color.IndianRed))g.FillEllipse(brush,rival.X-6,rival.Y-6,12,12);
            using(var font=new Font("Segoe UI",8))using(var brush=new SolidBrush(Theme.Text)){g.DrawString("Actor",font,brush,x-17,y+10);g.DrawString("Player",font,brush,54,43);g.DrawString("Enemy",font,brush,54,-58);}
        }
        protected override void Dispose(bool disposing){if(disposing){timer.Stop();timer.Dispose();}base.Dispose(disposing);}
    }
}
