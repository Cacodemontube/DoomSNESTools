using System.Drawing;
using System.Drawing.Drawing2D;
namespace DoomSNESed {
    // WinForms drawing adapted from MIT XP.css palette/gradients and 98.css
    // border recipes. See licenses/XP.css.txt and licenses/98.css.txt.
    internal static class RetroDrawing {
        // Optical frame detail layered over DWM's real desktop backdrop. This
        // stays translucent: the opaque AeroGlass renderer is a fallback only.
        // One window-coordinate pattern keeps caption and border reflections
        // aligned instead of restarting the bands in each child HWND.
        internal static void AeroGlassOverlay(Graphics g,Rectangle frame,float activation,bool vista,bool maximized){
            if(frame.Width<2||frame.Height<2)return;
            var state=g.Save();try{
                g.SetClip(frame,CombineMode.Intersect);
                int alpha=(int)(2+activation*(vista?5:7));
                float[] stops={0f,.12f,.18f,.24f,.27f,.34f,.45f,.48f,.57f,.66f,.69f,.82f,1f};
                var colors=new[]{Color.FromArgb(0,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(alpha,Color.White),Color.FromArgb(alpha,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(alpha/2,Color.White),Color.FromArgb(alpha/2,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(0,Color.White),Color.FromArgb(alpha,Color.White),Color.FromArgb(0,Color.White)};
                using(var bands=new LinearGradientBrush(frame,Color.Transparent,Color.Transparent,52f)){bands.InterpolationColors=new ColorBlend{Colors=colors,Positions=stops};g.FillRectangle(bands,frame);}
                var top=new Rectangle(frame.Left,frame.Top,frame.Width,System.Math.Min(30,frame.Height));
                using(var sheen=new LinearGradientBrush(top,Color.FromArgb((int)(3+activation*7),Color.White),Color.FromArgb(0,Color.White),90f))g.FillRectangle(sheen,top);
                if(!maximized){using(var dark=new Pen(Color.FromArgb((int)(65+activation*35),Color.FromArgb(25,40,52))))g.DrawRectangle(dark,frame.X,frame.Y,frame.Width-1,frame.Height-1);if(frame.Width>4&&frame.Height>4)using(var light=new Pen(Color.FromArgb((int)(45+activation*55),Color.White)))g.DrawRectangle(light,frame.X+1,frame.Y+1,frame.Width-3,frame.Height-3);}
            }finally{g.Restore(state);}
        }
        // Aero gradients adapted from MIT 7.css by Khang Nguyen Duy.
        // GDI+ geometry and glyphs are original; no embedded OS bitmap assets.
        internal static void AeroGlass(Graphics g,Rectangle r,bool active){
            if(r.Width<2||r.Height<2)return;bool vista=ThemePreferences.Mode==5;
            var tint=vista?Color.FromArgb(65,85,104):Color.FromArgb(116,184,252);
            if(!active)tint=Theme.Blend(tint,Color.FromArgb(220,228,234),.45f);
            Gradient(g,r,new[]{Theme.Blend(tint,Color.White,.6f),Theme.Blend(tint,Color.White,.25f),tint,Theme.Blend(tint,Color.White,.35f)},new[]{0f,.45f,.5f,1f});
            var state=g.Save();try{
                g.SetClip(r,CombineMode.Intersect);
                // Irregular diagonal reflection bands follow 7.css's glass recipe;
                // avoid the old evenly repeated white stripes.
                float[] stops={0f,.04f,.06f,.08f,.10f,.15f,.16f,.18f,.23f,.24f,.26f,.31f,.33f,.36f,.40f,.415f,.44f,.47f,.49f,.505f,.565f,.57f,.63f,.67f,.69f,.70f,.735f,.74f,.79f,.84f,.86f,.90f,1f};
                var colors=new Color[stops.Length];for(int i=0;i<colors.Length;i++)colors[i]=Color.FromArgb(active?(i%3==0?25:12):7,i%3==0?Color.White:Color.Black);
                using(var bands=new LinearGradientBrush(r,Color.Transparent,Color.Transparent,54f)){bands.InterpolationColors=new ColorBlend{Colors=colors,Positions=stops};g.FillRectangle(bands,r);}
                foreach(int corner in new[]{r.Left,r.Right})using(var path=new GraphicsPath()){
                    path.AddEllipse(corner-110,r.Top-100,220,200);using(var glow=new PathGradientBrush(path)){glow.CenterColor=Color.FromArgb(active?95:45,Color.White);glow.SurroundColors=new[]{Color.FromArgb(0,Color.White)};g.FillPath(glow,path);}
                }
            }finally{g.Restore(state);}
        }
        internal static void AeroButton(Graphics g,Rectangle r,bool down,bool hot,bool focus,bool close,bool caption){if(r.Width<7||r.Height<7)return;var state=g.Save();using(var path=Rounded(r,3)){g.SetClip(path,CombineMode.Intersect);Color[] colors;if(close)colors=down?new[]{Color.FromArgb(164,55,40),Color.FromArgb(180,48,30),Color.FromArgb(220,95,65)}:hot?new[]{Color.FromArgb(255,195,170),Color.FromArgb(240,110,80),Color.FromArgb(235,50,20)}:new[]{Color.FromArgb(224,161,151),Color.FromArgb(207,121,106),Color.FromArgb(213,79,54)};else if(caption)colors=down?new[]{Color.FromArgb(134,167,188),Color.FromArgb(9,39,71),Color.FromArgb(34,130,176)}:hot?new[]{Color.FromArgb(182,217,238),Color.FromArgb(26,108,161),Color.FromArgb(42,206,218)}:new[]{Color.FromArgb(215,230,240),Color.FromArgb(119,158,188),Color.FromArgb(187,212,230)};else colors=down?new[]{Color.FromArgb(229,244,252),Color.FromArgb(152,209,239),Color.FromArgb(181,226,250)}:hot||focus?new[]{Color.FromArgb(234,246,253),Color.FromArgb(190,230,253),Color.FromArgb(167,217,245)}:new[]{Color.White,Color.FromArgb(242,242,242),Color.FromArgb(222,222,222)};Gradient(g,r,new[]{colors[0],colors[0],colors[1],colors[2]},new[]{0f,.45f,.5f,1f});g.Restore(state);using(var pen=new Pen(close?Color.FromArgb(100,50,40):hot||focus?Color.FromArgb(60,127,177):Color.FromArgb(112,112,112)))g.DrawPath(pen,path);var inner=Rectangle.Inflate(r,-1,-1);if(inner.Width>6&&inner.Height>6)using(var pen=new Pen(Color.FromArgb(180,Color.White)))using(var innerPath=Rounded(inner,2))g.DrawPath(pen,innerPath);}}
        // Blend small caption surfaces only. Client controls and title text are
        // never faded, and bitmap resources are disposed on each paint.
        internal static void AeroCaptionButtonBlend(Graphics g,Rectangle r,System.Windows.Forms.CaptionButton kind,bool down,float hover,bool active,bool enabled,bool glass=false){
            hover=enabled?System.Math.Max(0,System.Math.Min(1,hover)):0;
            if(down||hover>=.999f){AeroCaptionButton(g,r,kind,down,hover>0,active,enabled,glass);return;}
            AeroCaptionButton(g,r,kind,false,false,active,enabled,glass);if(hover<=.001f||r.Width<8||r.Height<8)return;
            using(var image=new Bitmap(r.Width+1,r.Height+1,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))using(var layer=Graphics.FromImage(image))using(var attributes=new System.Drawing.Imaging.ImageAttributes()){
                AeroCaptionButton(layer,new Rectangle(0,0,r.Width,r.Height),kind,false,true,active,enabled,glass);
                var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=hover;attributes.SetColorMatrix(matrix);g.DrawImage(image,new Rectangle(r.X,r.Y,image.Width,image.Height),0,0,image.Width,image.Height,GraphicsUnit.Pixel,attributes);
            }
        }
        // Original vector caption artwork following the connected Aero button
        // geometry and inactive-state treatment. Client buttons keep their own style.
        internal static void AeroCaptionButton(Graphics g,Rectangle r,System.Windows.Forms.CaptionButton kind,bool down,bool hot,bool active,bool enabled,bool glass=false){
            if(r.Width<8||r.Height<8)return;hot=hot&&enabled;down=down&&enabled;
            bool close=kind==System.Windows.Forms.CaptionButton.Close,red=close&&(active||hot||down);
            Color top,bottom,gloss;
            if(red){top=down?Color.FromArgb(153,45,28):hot?Color.FromArgb(245,145,111):Color.FromArgb(207,106,84);bottom=down?Color.FromArgb(194,62,34):hot?Color.FromArgb(237,55,18):Color.FromArgb(177,50,27);gloss=Color.FromArgb(245,209,196);}
            else if(hot||down){top=Color.FromArgb(92,173,216);bottom=down?Color.FromArgb(24,92,136):Color.FromArgb(45,180,228);gloss=Color.FromArgb(216,244,255);}
            else{top=active?Color.FromArgb(166,188,203):Color.FromArgb(194,204,211);bottom=active?Color.FromArgb(132,158,179):Color.FromArgb(176,189,200);gloss=active?Color.FromArgb(226,237,244):Color.FromArgb(218,227,233);}
            if(glass&&!red&&!hot&&!down){top=Color.FromArgb(active?55:35,top);bottom=Color.FromArgb(active?55:35,bottom);gloss=Color.FromArgb(active?85:55,gloss);}
            using(var path=new GraphicsPath()){
                int leftRadius=kind==System.Windows.Forms.CaptionButton.Minimize?3:0,rightRadius=close?3:0;path.AddLine(r.Left,r.Top,r.Right,r.Top);path.AddLine(r.Right,r.Top,r.Right,r.Bottom-rightRadius);if(rightRadius>0)path.AddArc(r.Right-rightRadius*2,r.Bottom-rightRadius*2,rightRadius*2,rightRadius*2,0,90);path.AddLine(r.Right-rightRadius,r.Bottom,r.Left+leftRadius,r.Bottom);if(leftRadius>0)path.AddArc(r.Left,r.Bottom-leftRadius*2,leftRadius*2,leftRadius*2,90,90);else path.AddLine(r.Left,r.Bottom,r.Left,r.Top);path.CloseFigure();
                var state=g.Save();try{g.SetClip(path,CombineMode.Intersect);Gradient(g,r,new[]{gloss,top,top,bottom},new[]{0f,.45f,.46f,1f});using(var p=new Pen(Color.FromArgb(175,Color.White)))g.DrawLine(p,r.Left+1,r.Top+1,r.Right-1,r.Top+1);}finally{g.Restore(state);}
                using(var p=new Pen(red?Color.FromArgb(95,42,29):Color.FromArgb(87,110,130)))g.DrawPath(p,path);
            }
            // Caption symbols remain fixed while pressed in Aero. Pixel-aligned
            // white strokes with a one-pixel dark surround avoid the swollen,
            // anti-aliased three-pixel path outlines used by the earlier theme.
            int gx=r.Left+(r.Width-10)/2,gy=r.Top+(r.Height-10)/2;var pixels=new bool[10,10];
            System.Action<int,int> dot=(x,y)=>{if(x>=0&&x<10&&y>=0&&y<10)pixels[x,y]=true;};
            System.Action<int,int,int,int> box=(x,y,w,h)=>{for(int i=0;i<w;i++){dot(x+i,y);dot(x+i,y+1);dot(x+i,y+h-1);}for(int i=0;i<h;i++){dot(x,y+i);dot(x+w-1,y+i);}};
            if(close){for(int i=0;i<9;i++){dot(i,i);dot(i+1,i);dot(8-i,i);dot(9-i,i);}}
            else if(kind==System.Windows.Forms.CaptionButton.Minimize){for(int x=1;x<9;x++){dot(x,7);dot(x,8);}}
            else if(kind==System.Windows.Forms.CaptionButton.Restore){box(3,0,7,7);for(int y=3;y<10;y++)for(int x=0;x<7;x++)pixels[x,y]=false;box(0,3,7,7);}
            else box(0,1,9,8);
            using(var shadow=new SolidBrush(Color.FromArgb(enabled?(active||hot?145:90):55,Color.Black)))for(int y=0;y<10;y++)for(int x=0;x<10;x++)if(pixels[x,y])g.FillRectangle(shadow,gx+x-1,gy+y-1,3,3);
            using(var ink=new SolidBrush(enabled?Color.White:Color.FromArgb(220,225,230)))for(int y=0;y<10;y++)for(int x=0;x<10;x++)if(pixels[x,y])g.FillRectangle(ink,gx+x,gy+y,1,1);
        }
        internal static GraphicsPath Rounded(Rectangle r,int radius){var path=new GraphicsPath();int d=radius*2;path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}
        internal static void Gradient(Graphics g,Rectangle r,Color[] colors,float[] positions){if(r.Width<1||r.Height<1)return;using(var brush=new LinearGradientBrush(r,colors[0],colors[colors.Length-1],90f)){brush.InterpolationColors=new ColorBlend{Colors=colors,Positions=positions};g.FillRectangle(brush,r);}}
        internal static void Button(Graphics g,Rectangle r,bool down,bool hot,bool focus,bool close){
            if(r.Width<8||r.Height<8)return;var state=g.Save();using(var path=Rounded(r,3)){
                g.SetClip(path,CombineMode.Intersect);
                if(close)Gradient(g,r,new[]{Color.FromArgb(244,181,163),Color.FromArgb(220,91,61),Color.FromArgb(188,49,32)},new[]{0f,.3f,1f});
                else if(down)Gradient(g,r,new[]{Color.FromArgb(205,202,195),Color.FromArgb(227,227,219),Color.FromArgb(242,242,241)},new[]{0f,.08f,1f});
                else Gradient(g,r,new[]{Color.White,Color.FromArgb(236,235,229),Color.FromArgb(216,208,196)},new[]{0f,.86f,1f});
                g.Restore(state);using(var pen=new Pen(close?Color.White:Color.FromArgb(0,60,116)))g.DrawPath(pen,path);
            }
            if((hot||focus)&&!close){var inner=r;inner.Inflate(-2,-2);using(var pen=new Pen(hot?Color.FromArgb(251,199,97):Color.FromArgb(152,184,234),2))using(var path=Rounded(inner,2))g.DrawPath(pen,path);}
        }
        internal static void Edge(Graphics g,Rectangle r,Color top,Color bottom){using(var a=new Pen(top))using(var b=new Pen(bottom)){g.DrawLine(a,r.Left,r.Bottom-1,r.Left,r.Top);g.DrawLine(a,r.Left,r.Top,r.Right-1,r.Top);g.DrawLine(b,r.Right-1,r.Top,r.Right-1,r.Bottom-1);g.DrawLine(b,r.Right-1,r.Bottom-1,r.Left,r.Bottom-1);}}
    }
}

