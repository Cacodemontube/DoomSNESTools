using System;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 // Changing the preview owner's border recreates its HWND. A modal chooser
 // must not be natively owned by that transient HWND: Windows hides/minimizes
 // owned popups when it goes away. Keep a stable, invisible UI-thread owner.
 internal sealed class ThemeDialogHost:NativeWindow,IWin32Window,IDisposable {
  internal ThemeDialogHost(){CreateHandle(new CreateParams{Caption="DoomSNESTools theme modal owner",Style=unchecked((int)0x80000000),ExStyle=0x80|0x08000000,Width=1,Height=1,X=-32000,Y=-32000});}
  public void Dispose(){if(Handle!=IntPtr.Zero)DestroyHandle();}
  internal static DialogResult Show(Form dialog,IWin32Window owner,Form[] windows){
#if TOOLS_UNIX
   // The portable themes never recreate their owner's native frame.
   return owner==null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
#else
   var enabled=windows.Select(f=>f.Enabled).ToArray();Rectangle bounds=owner is Control?((Control)owner).RectangleToScreen(((Control)owner).ClientRectangle):Screen.PrimaryScreen.WorkingArea;var screen=Screen.FromRectangle(bounds).WorkingArea;dialog.StartPosition=FormStartPosition.Manual;dialog.Location=new System.Drawing.Point(Math.Max(screen.Left,Math.Min(screen.Right-dialog.Width,bounds.Left+(bounds.Width-dialog.Width)/2)),Math.Max(screen.Top,Math.Min(screen.Bottom-dialog.Height,bounds.Top+(bounds.Height-dialog.Height)/2)));dialog.ShowInTaskbar=false;
   using(var host=new ThemeDialogHost()){try{for(int i=0;i<windows.Length;i++)if(!windows[i].IsDisposed)windows[i].Enabled=false;return dialog.ShowDialog(host);}finally{for(int i=0;i<windows.Length;i++)if(!windows[i].IsDisposed)windows[i].Enabled=enabled[i];var form=owner as Form;if(form!=null&&!form.IsDisposed&&form.Visible)form.Activate();}}
#endif
  }
 }
}
