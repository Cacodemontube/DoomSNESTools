using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace DoomSNESed {
    public static class Theme {
        public static Color Background=Color.FromArgb(9,19,16),Panel=Color.FromArgb(16,32,27),Raised=Color.FromArgb(24,46,37),Border=Color.FromArgb(46,78,61),Accent=Color.FromArgb(154,218,109),Mint=Color.FromArgb(132,224,174),Text=Color.FromArgb(223,236,225),Muted=Color.FromArgb(146,173,154);
        public static Color Blend(Color a,Color b,float amount){return Color.FromArgb((int)(a.R+(b.R-a.R)*amount),(int)(a.G+(b.G-a.G)*amount),(int)(a.B+(b.B-a.B)*amount));}
        public static Color Selected{get{return ClassicAppearance.Aero?(ThemePreferences.Mode==5?Color.FromArgb(207,227,246):Color.FromArgb(204,232,255)):ClassicAppearance.WorkbenchOne?Color.FromArgb(255,136,0):ClassicAppearance.Enabled?Theme.Accent:Blend(Panel,Accent,ThemePreferences.Mode==1?.17f:.22f);}}
        public static Color ErrorText=Color.Salmon;
        public static Color SelectionText{get{
            Color ink=ClassicAppearance.Aero?Color.Black:ClassicAppearance.WorkbenchOne?Text:ClassicAppearance.Enabled?Color.White:Text;
            return AeroClientStyle.Readable(ink,Selected);
        }}
        public static Color Grid{get{return Blend(Background,Border,.45f);}}
        // WinForms uses the desktop's disabled text colours even on dark
        // panels. Keep the system checkbox glyph and use this theme's ink.
        internal static void DisabledCaption(object sender,PaintEventArgs e){
            var box=(CheckBox)sender;
            if(box.Enabled||ClassicAppearance.Enabled)return;
            var state=System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled;
            int x=CheckBoxRenderer.GetGlyphSize(e.Graphics,state).Width+2;
            if(x>=box.ClientSize.Width)return;
            var rect=new Rectangle(x,0,box.ClientSize.Width-x,box.ClientSize.Height);
            Color back=box.BackColor.A==255?box.BackColor:box.Parent==null?Theme.Panel:box.Parent.BackColor;
            using(var brush=new SolidBrush(back))e.Graphics.FillRectangle(brush,rect);
            TextRenderer.DrawText(e.Graphics,box.Text,box.Font,rect,AeroClientStyle.Readable(Theme.Muted,back),
                TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
        public static Button Button(string text){return new WorkspaceButton {Text=text,FlatStyle=FlatStyle.Flat,ForeColor=Text,BackColor=Raised,Height=34,AutoSize=true,Margin=new Padding(4),Padding=new Padding(12,0,12,0),Cursor=Cursors.Hand};}
    }
    public sealed class WorkspaceButton:Button {
        public bool Emphasized {get;set;}
        bool hot;
        public WorkspaceButton(){FlatAppearance.BorderSize=0;SetStyle(ControlStyles.OptimizedDoubleBuffer,true);}
        protected override void OnMouseEnter(System.EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(System.EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
        void PaintParentSurface(Graphics graphics){if(Parent==null){graphics.Clear(Theme.Panel);return;}var state=graphics.Save();try{graphics.TranslateTransform(-Left,-Top);var args=new PaintEventArgs(graphics,Bounds);InvokePaintBackground(Parent,args);InvokePaint(Parent,args);}finally{graphics.Restore(state);}}
        protected override void OnPaint(PaintEventArgs e){if(Width<2||Height<2)return;var rect=new Rectangle(0,0,Width-1,Height-1);if(VisualizerAppearance.Enabled){e.Graphics.Clear(Parent==null?Theme.Panel:Parent.BackColor);VisualizerAppearance.Button(e.Graphics,rect,MouseButtons==MouseButtons.Left&&hot,hot&&Enabled,Focused&&ShowFocusCues,Enabled);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;}if(MacAppearance.Enabled){if(MacAppearance.Aqua){PaintParentSurface(e.Graphics);rect=new Rectangle(1,1,System.Math.Max(1,Width-3),System.Math.Max(1,Height-3));}else e.Graphics.Clear(Theme.Panel);MacAppearance.Button(e.Graphics,rect,MouseButtons==MouseButtons.Left&&hot,hot,Focused&&ShowFocusCues,Enabled);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;}if(ClassicAppearance.Aero){RetroDrawing.AeroButton(e.Graphics,rect,MouseButtons==MouseButtons.Left&&hot,hot&&Enabled,Focused&&ShowFocusCues,false,false);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Color.Black:Color.Gray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;}if(ClassicAppearance.Luna){RetroDrawing.Button(e.Graphics,rect,MouseButtons==MouseButtons.Left&&hot,hot&&Enabled,Focused&&ShowFocusCues,false);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Color.Black:Color.Gray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);return;}if(ClassicAppearance.Enabled){e.Graphics.Clear(Theme.Panel);ClassicAppearance.Bevel(e.Graphics,rect,MouseButtons==MouseButtons.Left&&hot);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(rect,-4,-4));return;}
            if(Emphasized&&Enabled){
                var surface=hot?Theme.Blend(Theme.Accent,Theme.Text,MouseButtons==MouseButtons.Left?.28f:.12f):Theme.Accent;
                var ink=AeroClientStyle.Readable(Color.FromArgb(8,24,16),surface);
                using(var brush=new SolidBrush(surface))e.Graphics.FillRectangle(brush,ClientRectangle);
                TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-4,-3),ink,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
                if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(rect,-4,-4),ink,surface);
                return;
            }
            Color top=hot&&Enabled?Theme.Selected:Theme.Raised;using(var fill=new LinearGradientBrush(rect,top,Theme.Panel,90f))e.Graphics.FillRectangle(fill,rect);using(var pen=new Pen(hot&&Enabled?Theme.Accent:Theme.Border))e.Graphics.DrawRectangle(pen,rect);TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(rect,-7,-3),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(rect,-4,-4),Theme.Accent,top);}
    }
    public sealed class EditorBanner:Control {
        public string Title="DoomSNESed",Subtitle="The definitive Reality Engine map editor!";
        string detail="Draw. Build. Explore.";
        public string Detail{get{return detail;}set{if(detail==value)return;detail=value;OnTextChanged(System.EventArgs.Empty);Invalidate();}}
        public Icon BrandIcon;public Image BrandImage;
        protected override void Dispose(bool disposing){if(disposing&&BrandImage!=null){BrandImage.Dispose();BrandImage=null;}base.Dispose(disposing);}
        public EditorBanner(){DoubleBuffered=true;Dock=DockStyle.Top;Height=52;}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);int offset=System.Math.Max(0,(Height-52)/2);using(var fill=new LinearGradientBrush(ClientRectangle,ClassicAppearance.Enabled?Theme.Accent:ThemePreferences.Mode==0?Color.FromArgb(34,70,42):Theme.Raised,ClassicAppearance.Enabled?Color.FromArgb(16,132,208):ThemePreferences.Mode==0?Color.FromArgb(12,30,24):Theme.Panel,0f))e.Graphics.FillRectangle(fill,ClientRectangle);
            if(ClassicAppearance.Workbench||MacAppearance.Enabled)e.Graphics.Clear(Theme.Panel);if(VisualizerAppearance.Enabled)VisualizerAppearance.Background(e.Graphics,this);if(MacAppearance.Aqua)MacAppearance.Stripes(e.Graphics,ClientRectangle);if(ClassicAppearance.Aero)using(var bar=new LinearGradientBrush(ClientRectangle,Color.FromArgb(251,252,253),Color.FromArgb(229,236,243),90f))e.Graphics.FillRectangle(bar,ClientRectangle);DrawContent(e.Graphics,offset,false);
            }
        internal void PaintVisualizerContent(Graphics g){DrawContent(g,System.Math.Max(0,(Height-52)/2),true);}
        void DrawContent(Graphics g,int offset,bool onLayer){
            if(BrandImage!=null){double scale=System.Math.Min(32.0/BrandImage.Width,32.0/BrandImage.Height);int w=(int)(BrandImage.Width*scale),h=(int)(BrandImage.Height*scale);g.DrawImage(BrandImage,new Rectangle(16+(32-w)/2,10+offset+(32-h)/2,w,h));}else if(BrandIcon!=null)g.DrawIcon(BrandIcon,new Rectangle(16,10+offset,32,32));
            using(var title=ClassicAppearance.Enabled?new Font(ClassicAppearance.Font.FontFamily,12,FontStyle.Bold):new Font("Segoe UI Semibold",15))using(var brush=new SolidBrush(ClassicAppearance.Workbench||MacAppearance.Enabled?Theme.Text:ClassicAppearance.Aero?Color.Black:ClassicAppearance.Enabled?Color.White:Theme.Text))g.DrawString(Title,title,brush,60,4+offset);
            using(var font=ClassicAppearance.Enabled?new Font("Microsoft Sans Serif",8.25f):new Font("Segoe UI",8.5f)){
                string description=string.IsNullOrEmpty(Detail)?Subtitle:Subtitle+"   /   "+Detail;
                var area=new Rectangle(62,31+offset,System.Math.Max(1,Width-80),18);
                if(onLayer){
                    using(var ink=new SolidBrush(Theme.Mint))
                    using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
                        g.DrawString(description,font,ink,area,format);
                }else TextRenderer.DrawText(g,description,font,area,ClassicAppearance.Workbench||MacAppearance.Enabled?Theme.Text:ClassicAppearance.Aero?Color.Black:ClassicAppearance.Enabled?Color.White:Theme.Mint,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
            using(var pen=new Pen(Theme.Border))g.DrawLine(pen,0,Height-1,Width,Height-1);
        }
    }
    public sealed class EditorMenuRenderer:ToolStripProfessionalRenderer {
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var pen=new Pen(Theme.Border))e.Graphics.DrawLine(pen,0,e.ToolStrip.Height-1,e.ToolStrip.Width,e.ToolStrip.Height-1);}
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Theme.Panel);}
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){using(var brush=new SolidBrush(e.Item.Selected?(ClassicAppearance.Aero?Theme.Selected:ClassicAppearance.Enabled?Theme.Accent:Theme.Raised):Theme.Panel))e.Graphics.FillRectangle(brush,new Rectangle(System.Drawing.Point.Empty,e.Item.Size));}
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            var menu=e.Item is ToolStripMenuItem;
            var button=e.Item as ToolStripButton;
            Color back=Theme.Panel;
            if(menu&&e.Item.Selected)back=ClassicAppearance.Aero?Theme.Selected:ClassicAppearance.Enabled?Theme.Accent:Theme.Raised;
            if(button!=null&&!ClassicAppearance.Enabled)back=button.Checked?Theme.Selected:button.Selected?Theme.Raised:Theme.Panel;
            var ink=e.Item.Enabled?(menu&&e.Item.Selected&&ClassicAppearance.Enabled&&!ClassicAppearance.Aero?Color.White:Theme.Text):Theme.Muted;
            e.TextColor=AeroClientStyle.Readable(ink,back);
            // The standard renderer substitutes system gray for all disabled items.
            if(!e.Item.Enabled&&e.TextDirection==ToolStripTextDirection.Horizontal)
                TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,e.TextRectangle,e.TextColor,e.TextFormat);
            else base.OnRenderItemText(e);
        }
        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e){var b=e.Item as ToolStripButton;bool active=b!=null&&b.Checked;var rect=new Rectangle(0,0,e.Item.Width-1,e.Item.Height-1);using(var brush=new SolidBrush(active?Theme.Selected:e.Item.Selected?(ClassicAppearance.Enabled?Theme.Accent:Theme.Raised):Theme.Panel))e.Graphics.FillRectangle(brush,rect);if(ClassicAppearance.Enabled){using(var fill=new SolidBrush(Theme.Panel))e.Graphics.FillRectangle(fill,rect);if(active||e.Item.Selected)ClassicAppearance.Bevel(e.Graphics,rect,active);return;}if(active)using(var pen=new Pen(Theme.Accent,2))e.Graphics.DrawLine(pen,4,rect.Bottom-1,rect.Right-4,rect.Bottom-1);}
    }
}



