using System;
using System.Drawing;
using System.Windows.Forms;
namespace DoomSNESed {
    // Native tab semantics and keyboard traversal, with theme-aware headings.
    public sealed class WorkspaceTabs:TabControl {
        public WorkspaceTabs(){DrawMode=TabDrawMode.OwnerDrawFixed;Padding=new System.Drawing.Point(16,7);ItemSize=new Size(100,34);SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
        void FitNavigation(){
            if(Alignment!=TabAlignment.Left||TabCount==0||ClientSize.Height<1)return;
            // A wrapped left tab strip swaps columns as the user selects a page.
            // Trim vertical padding first so the navigation stays in one column.
            int row=Math.Max(Math.Max(18,Font.Height),Math.Min(32,(ClientSize.Height-8)/TabCount));
            if(ItemSize.Width!=row)ItemSize=new Size(row,ItemSize.Height);
        }
        protected override void OnResize(EventArgs e){base.OnResize(e);FitNavigation();}
        protected override void OnControlAdded(ControlEventArgs e){base.OnControlAdded(e);FitNavigation();}
        protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);FitNavigation();}
        protected override void OnDrawItem(DrawItemEventArgs e){if(e.Index<0||e.Index>=TabCount)return;var r=GetTabRect(e.Index);bool selected=e.Index==SelectedIndex;using(var fill=new SolidBrush(ClassicAppearance.Enabled?Theme.Panel:selected?Theme.Selected:Theme.Panel))e.Graphics.FillRectangle(fill,r);if(MacAppearance.Enabled){MacAppearance.Button(e.Graphics,new Rectangle(r.X,r.Y,r.Width-1,r.Height-1),false,false,selected,true);}else if(ClassicAppearance.Aero){RetroDrawing.AeroButton(e.Graphics,new Rectangle(r.X,r.Y,r.Width-1,r.Height-1),false,selected,Focused&&selected,false,false);}else if(ClassicAppearance.Luna){RetroDrawing.Button(e.Graphics,new Rectangle(r.X,r.Y,r.Width-1,r.Height-1),false,false,false,false);if(selected)using(var orange=new Pen(Color.FromArgb(230,139,44),3)){if(Alignment==TabAlignment.Left)e.Graphics.DrawLine(orange,r.Left+1,r.Top+2,r.Left+1,r.Bottom-2);else e.Graphics.DrawLine(orange,r.Left+2,r.Top+1,r.Right-2,r.Top+1);}}else if(ClassicAppearance.Enabled)ClassicAppearance.Bevel(e.Graphics,r,!selected);if(selected&&!ClassicAppearance.Enabled)using(var pen=new Pen(Theme.Accent,3)){if(Alignment==TabAlignment.Left)e.Graphics.DrawLine(pen,r.Left+1,r.Top+5,r.Left+1,r.Bottom-5);else e.Graphics.DrawLine(pen,r.Left+5,r.Bottom-2,r.Right-5,r.Bottom-2);}r.Inflate(-12,-2);TextRenderer.DrawText(e.Graphics,TabPages[e.Index].Text,Font,r,selected?(ClassicAppearance.Enabled?Color.Black:Theme.Text):Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);if(Focused&&selected&&!ClassicAppearance.Aero&&!MacAppearance.Enabled&&Alignment!=TabAlignment.Left)ControlPaint.DrawFocusRectangle(e.Graphics,r,Theme.Accent,Theme.Panel);}
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Theme.Panel);}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);for(int i=0;i<TabCount;i++)OnDrawItem(new DrawItemEventArgs(e.Graphics,Font,GetTabRect(i),i,i==SelectedIndex?DrawItemState.Selected:DrawItemState.None));if(!MacAppearance.Aqua)using(var pen=new Pen(Theme.Border))e.Graphics.DrawRectangle(pen,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));}
        public bool CycleTab(bool backwards){if(TabCount<2)return false;bool focus=ContainsFocus;int direction=backwards?-1:1;for(int step=1;step<=TabCount;step++){int next=(Math.Max(0,SelectedIndex)+TabCount+direction*step)%TabCount;if(!TabPages[next].Enabled)continue;SelectedIndex=next;if(focus)SelectedTab.SelectNextControl(null,true,true,true,false);return true;}return false;}
        protected override bool ProcessCmdKey(ref Message message,Keys keys){if(keys==(Keys.Control|Keys.Tab)||keys==(Keys.Control|Keys.Shift|Keys.Tab)||keys==(Keys.Control|Keys.PageDown)||keys==(Keys.Control|Keys.PageUp))return CycleTab((keys&Keys.Shift)!=0||(keys&Keys.KeyCode)==Keys.PageUp);return base.ProcessCmdKey(ref message,keys);}
    }
    public sealed class WorkspaceTree:TreeView {
        public WorkspaceTree(){DrawMode=TreeViewDrawMode.OwnerDrawText;BorderStyle=BorderStyle.None;HideSelection=false;FullRowSelect=false;ShowLines=false;ItemHeight=28;Indent=18;}
        protected override void OnDrawNode(DrawTreeNodeEventArgs e){if(e.Bounds.Height==0)return;bool selected=e.Node==SelectedNode;var r=new Rectangle(e.Bounds.X-2,e.Bounds.Y,Math.Max(1,ClientSize.Width-e.Bounds.X+2),e.Bounds.Height);using(var fill=new SolidBrush(selected?Theme.Selected:ClassicAppearance.Aero?BackColor:Theme.Background))e.Graphics.FillRectangle(fill,r);TextRenderer.DrawText(e.Graphics,e.Node.Text,Font,Rectangle.Inflate(r,-3,0),selected?Theme.SelectionText:ClassicAppearance.Aero?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(selected&&Focused&&!MacAppearance.Aqua)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(r,-1,-1),Theme.Accent,Theme.Selected);}
    }
}

