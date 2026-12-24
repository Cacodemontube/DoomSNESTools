using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // Decode the two BG2 pages and cursor from the open ROM. No screenshot,
    // extra artwork, game runtime or animation timer is needed for this view.
    internal sealed class NewGamePreview:Control {
        readonly bool skill;
        readonly int[] tops;
        Bitmap page,skull,frame;
        byte[] source;
        int available,selected;
        internal Action<int> Moved;
        internal NewGamePreview(bool skill){
            this.skill=skill;
            Name=skill?"SkillPreview":"EpisodePreview";
            AccessibleName=skill?"Difficulty menu preview":"Episode menu preview";
            AccessibleDescription="Use the up and down arrows or click to move the skull.";
            AccessibleRole=AccessibleRole.Graphic;
            Dock=DockStyle.Fill;
            TabStop=true;
            Cursor=Cursors.Hand;
            Margin=new Padding(6,5,6,4);
            DoubleBuffered=true;
            ResizeRedraw=true;
            tops=skill?new[]{71,86,101,116,132}:new[]{80,97,114};
        }
        void ClearArt(){
            if(page!=null)page.Dispose();
            if(skull!=null)skull.Dispose();
            if(frame!=null)frame.Dispose();
            page=skull=frame=null;
            source=null;
        }
        protected override void Dispose(bool disposing){
            if(disposing)ClearArt();
            base.Dispose(disposing);
        }
        internal void LoadArt(byte[] bytes){
            if(ReferenceEquals(source,bytes))return;
            ClearArt();
            var map=NativeCompression.Decode(bytes,NewGameChoices.Artwork(bytes,skill,0));
            var art=NativeCompression.Decode(bytes,NewGameChoices.Artwork(bytes,skill,3));
            var cursor=NativeCompression.Decode(bytes,XbandListCode.SkullArt);
            Bin.Require(map.Length==(skill?768:640)&&art.Length%32==0&&cursor.Length==256,
                "This ROM has different New Game artwork.");
            var pixels=HudAssets.Pixels(art,8,art.Length/4);
            var sprites=HudAssets.Pixels(cursor,32,16);
            var colors=Enumerable.Range(0,256).Select(i=>AssetPreview.PaletteBytes(bytes,i)).ToArray();
            page=new Bitmap(256,112);
            skull=new Bitmap(16,16);
            for(int p=0;p<map.Length;p+=2){
                int tile=Bin.U16(map,p),start=(tile&1023)*64;
                Bin.Require(start+64<=pixels.Length,"A New Game tile is outside the menu artwork.");
                for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                    int k=pixels[start+((tile&32768)!=0?7-y:y)*8+((tile&16384)!=0?7-x:x)];
                    if(k!=0)page.SetPixel(20+p/2%32*8+x,7+p/64*8+y,colors[((tile>>10)&7)*16+k]);
                }
            }
            for(int y=0;y<16;y++)for(int x=0;x<16;x++){
                int k=sprites[32*y+x];
                if(k!=0)skull.SetPixel(x,y,colors[128+k]);
            }
            source=bytes;
        }
        internal void ShowChoices(int mask,int row){
            if(frame!=null&&available==mask&&selected==row)return;
            available=mask;selected=row;
            UpdateFrame();
            AccessibleDescription=row<0?"No selectable entries":(skill?NewGameChoices.Skills[row]:NewGameChoices.Episodes[row])
                +". Use the up and down arrows or click to move the skull.";
            Invalidate();
        }
        void UpdateFrame(){
            if(page==null)return;
            if(frame==null)frame=new Bitmap(256,112);
            using(var copy=Graphics.FromImage(frame)){
                copy.Clear(Color.Transparent);
                copy.DrawImageUnscaled(page,0,0);
                copy.CompositingMode=CompositingMode.SourceCopy;
                for(int i=0;i<tops.Length;i++)if((available&(1<<i))==0){
                    int end=i+1<tops.Length?tops[i+1]:151;
                    copy.FillRectangle(Brushes.Transparent,0,tops[i]-48,256,end-tops[i]);
                }
                if(selected>=0)copy.DrawImageUnscaled(skull,skill?44:36,tops[selected]-48);
            }
        }
        protected override bool IsInputKey(Keys key){
            return key==Keys.Up||key==Keys.Down||base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down||e.KeyCode==Keys.Space){
                if(Moved!=null)Moved(e.KeyCode==Keys.Up?-1:1);
                e.Handled=e.SuppressKeyPress=true;
            }else base.OnKeyDown(e);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            Focus();
            if(Moved!=null)Moved(e.Button==MouseButtons.Right?-1:1);
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Color.FromArgb(32,32,36));
            if(frame==null||Width<40||Height<30)return;
            int w=Math.Min(Width-8,(Height-6)*256/112);
            int h=w*112/256;
            var target=new Rectangle((Width-w)/2,(Height-h)/2,w,h);
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(frame,target,0,0,256,112,GraphicsUnit.Pixel);
            if(Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),Color.White,Color.Black);
        }
    }
}
