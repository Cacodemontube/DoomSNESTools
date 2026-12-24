using System;using System.Drawing;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace DoomSNESed {
 // Isolated-frame input adapter. Button actions remain the actual
 // caption buttons' Click handlers; client controls are never reparented.
 internal sealed class AeroFrameInput:IDisposable {
  [StructLayout(LayoutKind.Sequential)]struct MouseTrack{internal uint Size,Flags;internal IntPtr Window;internal uint HoverTime;}
  [DllImport("user32.dll")]static extern IntPtr SetCapture(IntPtr window);
  [DllImport("user32.dll")]static extern IntPtr GetCapture();
  [DllImport("user32.dll")]static extern bool ReleaseCapture();
  [DllImport("user32.dll")]static extern bool TrackMouseEvent(ref MouseTrack value);
  [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr window);
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
  readonly Form owner;readonly Func<IntPtr> window;readonly Func<int> caption,border;readonly bool canResize;readonly Func<System.Drawing.Point,Button> buttonAt;readonly Action<Button,bool,bool> state;readonly Action<System.Drawing.Point> menu;
  Button hover,pressed;bool iconPressed,disposed,cancelling;
  internal AeroFrameInput(Form form,Func<IntPtr> handle,Func<int> top,Func<int> edge,bool resize,Func<System.Drawing.Point,Button> hit,Action<Button,bool,bool> change,Action<System.Drawing.Point> openMenu){owner=form;window=handle;caption=top;border=edge;canResize=resize;buttonAt=hit;state=change;menu=openMenu;owner.EnabledChanged+=OwnerChanged;owner.VisibleChanged+=OwnerChanged;owner.HandleDestroyed+=OwnerLost;owner.FormClosing+=OwnerClosing;}
  void OwnerChanged(object sender,EventArgs e){if(!owner.Enabled||!owner.Visible)Cancel();}void OwnerLost(object sender,EventArgs e){Cancel();}void OwnerClosing(object sender,FormClosingEventArgs e){Cancel();}
  static IntPtr Packed(System.Drawing.Point point){return new IntPtr((ushort)point.X|((long)(ushort)point.Y<<16));}
  void Update(Button button,bool hot,bool down){if(button!=null&&!button.IsDisposed)state(button,hot,down);}
  void SetHover(Button next){if(next!=null&&(!next.Enabled||!next.Visible))next=null;if(hover==next)return;var previous=hover;hover=next;Update(previous,false,false);Update(hover,true,pressed==hover);}
  Button Hit(System.Drawing.Point point){var b=buttonAt(point);return b!=null&&b.Visible?b:null;}
  bool Icon(System.Drawing.Point p){return p.Y>=0&&p.Y<caption()&&p.X>=border()&&p.X<border()+24;}
  internal int ResizeHit(System.Drawing.Point p){if(!canResize||owner.WindowState!=FormWindowState.Normal)return 0;int edge=border();if(edge==0)return 0;var size=owner.ClientSize;bool l=p.X>=0&&p.X<edge,r=p.X>=size.Width-edge&&p.X<size.Width,t=p.Y>=0&&p.Y<edge,b=p.Y>=size.Height-edge&&p.Y<size.Height;return t?(l?13:r?14:12):b?(l?16:r?17:15):l?10:r?11:0;}
  internal Cursor CursorForPoint(System.Drawing.Point p){if(Hit(p)!=null)return Cursors.Default;int hit=ResizeHit(p);return hit==13||hit==17?Cursors.SizeNWSE:hit==14||hit==16?Cursors.SizeNESW:hit==10||hit==11?Cursors.SizeWE:hit==12||hit==15?Cursors.SizeNS:Cursors.Default;}
  void NativeDrag(int hit,System.Drawing.Point p){Cancel();if(owner.IsDisposed)return;owner.Activate();SendMessage(owner.Handle,0xa1,new IntPtr(hit),Packed(owner.PointToScreen(p)));}
  void Command(int value){Cancel();if(!owner.IsDisposed)SendMessage(owner.Handle,0x112,new IntPtr(value),IntPtr.Zero);}
  void OpenMenu(System.Drawing.Point point){Cancel();if(owner.ControlBox&&!owner.IsDisposed&&menu!=null){owner.Activate();menu(owner.PointToScreen(point));}}
  internal void Process(int message,System.Drawing.Point point){if(disposed)return;if(message==0x215){Cancel();return;}if(message==0x2a3){SetHover(null);Update(pressed,false,false);return;}if(!owner.Enabled||!owner.Visible||owner.IsDisposed||!IsWindowEnabled(owner.Handle)){Cancel();return;}
   var hit=Hit(point);
   if(message==0x200){var track=new MouseTrack{Size=(uint)Marshal.SizeOf(typeof(MouseTrack)),Flags=2,Window=window()};if(track.Window!=IntPtr.Zero)TrackMouseEvent(ref track);SetHover(pressed!=null?(hit==pressed?pressed:null):hit);Update(pressed,hit==pressed,hit==pressed);return;}
   if(message==0x201){Cancel();owner.Activate();if(hit!=null){if(!hit.Enabled)return;pressed=hit;SetHover(hit);Update(hit,true,true);if(window()!=IntPtr.Zero)SetCapture(window());return;}int resize=ResizeHit(point);if(resize!=0){NativeDrag(resize,point);return;}if(Icon(point)){iconPressed=true;if(window()!=IntPtr.Zero)SetCapture(window());return;}if(point.Y>=0&&point.Y<caption())NativeDrag(2,point);return;}
   if(message==0x202){var wasPressed=pressed;bool icon=iconPressed;pressed=null;iconPressed=false;if(window()!=IntPtr.Zero&&GetCapture()==window())ReleaseCapture();Update(wasPressed,false,false);SetHover(hit);if(wasPressed!=null&&wasPressed==hit&&wasPressed.Enabled&&wasPressed.Visible&&!wasPressed.IsDisposed){wasPressed.PerformClick();return;}if(icon&&Icon(point))OpenMenu(point);return;}
   if(message==0x203){if(hit!=null)return;if(Icon(point)){if(owner.ControlBox)Command(0xf060);}else if(point.Y>=0&&point.Y<caption()&&owner.MaximizeBox)Command(owner.WindowState==FormWindowState.Maximized?0xf120:0xf030);return;}
   if(message==0x205&&point.Y>=0&&point.Y<caption()&&hit==null)OpenMenu(point);
  }
  internal void Cancel(){if(cancelling)return;cancelling=true;try{var wasPressed=pressed;pressed=null;iconPressed=false;var wasHover=hover;hover=null;if(window()!=IntPtr.Zero&&GetCapture()==window())ReleaseCapture();Update(wasPressed,false,false);if(wasHover!=wasPressed)Update(wasHover,false,false);}finally{cancelling=false;}}
  public void Dispose(){if(disposed)return;Cancel();disposed=true;owner.EnabledChanged-=OwnerChanged;owner.VisibleChanged-=OwnerChanged;owner.HandleDestroyed-=OwnerLost;owner.FormClosing-=OwnerClosing;}
 }
}
