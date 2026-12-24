using System;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 // Owned, nonactivating and hit-test transparent so OLE drop targets continue
 // receiving mouse events underneath the translucent duplicate.
 internal sealed class WeaponDragGhost:Form {
  readonly Bitmap image;readonly System.Drawing.Point anchor;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x20;return p;}}
  internal WeaponDragGhost(Control tile,System.Drawing.Point anchor){this.anchor=anchor;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;Opacity=.62;Size=tile.Size;image=new Bitmap(tile.Width,tile.Height);tile.DrawToBitmap(image,new Rectangle(System.Drawing.Point.Empty,tile.Size));BackgroundImage=image;BackgroundImageLayout=ImageLayout.None;FollowPointer();}
  internal void FollowPointer(){if(IsDisposed)return;var p=Cursor.Position;Location=new System.Drawing.Point(p.X-anchor.X,p.Y-anchor.Y);}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
  protected override void Dispose(bool disposing){if(disposing){BackgroundImage=null;image.Dispose();}base.Dispose(disposing);}
 }
}
