using System;using System.Drawing;using System.Drawing.Imaging;using System.Runtime.InteropServices;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace DoomSNESed {
 // A separate alpha-only HWND removes the GDI frame underlay without
 // reparenting controls. AeroComposition binds the caption input adapter.
 internal sealed class AeroIsolatedFrame:IDisposable {
  static readonly ConditionalWeakTable<Form,AeroIsolatedFrame> Owners=new ConditionalWeakTable<Form,AeroIsolatedFrame>();
  [StructLayout(LayoutKind.Sequential)]struct Point2{internal int X,Y;internal Point2(int x,int y){X=x;Y=y;}}
  [StructLayout(LayoutKind.Sequential)]struct Size2{internal int X,Y;internal Size2(int x,int y){X=x;Y=y;}}
  [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{internal byte Operation,Flags,Alpha,Format;}
  [StructLayout(LayoutKind.Sequential)]struct Dib{internal uint Size;internal int Width,Height;internal ushort Planes,Bits;internal uint Compression,ImageSize;internal int XPels,YPels;internal uint Colors,Important;}
  [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dst,ref Point2 position,ref Size2 size,IntPtr source,ref Point2 origin,uint color,ref Blend blend,uint flags);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
  [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr window,int command);
  [DllImport("user32.dll")]static extern bool EnableWindow(IntPtr window,bool enabled);
  [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr window);
  [DllImport("user32.dll")]static extern int SetWindowRgn(IntPtr window,IntPtr region,bool redraw);
  [DllImport("gdi32.dll")]static extern IntPtr CreateRoundRectRgn(int left,int top,int right,int bottom,int ellipseWidth,int ellipseHeight);
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
  [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,uint usage,out IntPtr bits,IntPtr section,uint offset);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
  [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr value);
  sealed class SurfaceWindow:NativeWindow,IDisposable {
   readonly AeroIsolatedFrame frame;
   internal SurfaceWindow(AeroIsolatedFrame value){frame=value;CreateHandle(new CreateParams{Caption="DoomSNESTools isolated frame",Style=unchecked((int)0x80000000),ExStyle=0x80000|0x80|0x08000000,ClassStyle=8,Parent=frame.owner.Handle,X=frame.owner.Left,Y=frame.owner.Top,Width=frame.owner.ClientSize.Width,Height=frame.owner.ClientSize.Height});}
   protected override void WndProc(ref Message m){
    if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
    if(m.Msg==0x20&&m.WParam==Handle&&frame.CursorForPoint!=null){var cursor=frame.CursorForPoint(frame.owner.PointToClient(Cursor.Position));if(cursor!=null){Cursor.Current=cursor;m.Result=new IntPtr(1);return;}}
    if(m.Msg==0x84){long p=m.LParam.ToInt64();var point=frame.owner.PointToClient(new System.Drawing.Point((short)p,(short)(p>>16)));m.Result=new IntPtr(frame.ClientInterior.Contains(point)?-1:1);return;}
    if(((m.Msg>=0x200&&m.Msg<=0x20e)||m.Msg==0x2a3||m.Msg==0x215)&&frame.Pointer!=null){long p=m.LParam.ToInt64();frame.Pointer(m.Msg,new System.Drawing.Point((short)p,(short)(p>>16)));m.Result=IntPtr.Zero;return;}
    base.WndProc(ref m);
   }
   public void Dispose(){if(Handle!=IntPtr.Zero)DestroyHandle();}
  }
  sealed class OwnerWatch:NativeWindow,IDisposable {
   readonly AeroIsolatedFrame frame;internal OwnerWatch(AeroIsolatedFrame value){frame=value;AssignHandle(frame.owner.Handle);}
   protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0xa)frame.NativeEnabled();}
   public void Dispose(){if(Handle!=IntPtr.Zero)ReleaseHandle();}
  }
  readonly Form owner;readonly Func<Bitmap> artwork;readonly Region originalRegion;Region clip;Rectangle clipBounds;SurfaceWindow surface;OwnerWatch watch;AeroHostBackdrop host;int top,edge,width,height,generation,strength=-1;bool disposed,syncing,queued,dirty=true;IntPtr dc,dib,old,bits;
  internal Action<int,System.Drawing.Point> Pointer;
  internal Func<System.Drawing.Point,Cursor> CursorForPoint;
  internal Action<Exception> Failure;
  internal IntPtr Window{get{return surface==null?IntPtr.Zero:surface.Handle;}}
  internal AeroHostBackdrop Host{get{return host;}}
  internal int MaskBuilds{get;private set;}internal int ArtworkUploads{get;private set;}
  internal Rectangle ClientInterior{get{return new Rectangle(edge,top,Math.Max(0,owner.ClientSize.Width-edge*2),Math.Max(0,owner.ClientSize.Height-top-edge));}}
  internal AeroIsolatedFrame(Form form,int caption,int border,Func<Bitmap> render){if(form==null)throw new ArgumentNullException("form");if(render==null)throw new ArgumentNullException("render");owner=form;top=caption;edge=border;artwork=render;AeroIsolatedFrame existing;if(Owners.TryGetValue(owner,out existing))throw new InvalidOperationException("This window already has an isolated Aero frame.");originalRegion=owner.Region==null?null:owner.Region.Clone();Owners.Add(owner,this);
   try{Open();owner.LocationChanged+=Moved;owner.ClientSizeChanged+=Changed;owner.VisibleChanged+=Changed;owner.EnabledChanged+=Changed;owner.RegionChanged+=Changed;owner.HandleCreated+=Created;owner.HandleDestroyed+=Destroyed;owner.FormClosed+=Closed;owner.TextChanged+=Redraw;owner.Activated+=Redraw;owner.Deactivate+=Redraw;owner.Invalidated+=Invalidated;}
   catch{Dispose();throw;}
  }
  void Open(){if(disposed||owner.IsDisposed||!owner.IsHandleCreated)return;watch=new OwnerWatch(this);surface=new SurfaceWindow(this);int none=1;Bin.Require(DwmSetWindowAttribute(surface.Handle,38,ref none,4)>=0,"Could not disable the isolated frame's stock backdrop.");host=AeroHostBackdrop.Create(surface.Handle,owner.ClientSize,top,edge);if(host==null)throw new InvalidOperationException("Isolated Aero composition target could not be created.");Sync();}
  void NativeEnabled(){if(disposed||surface==null||surface.Handle==IntPtr.Zero||!owner.IsHandleCreated)return;bool enabled=IsWindowEnabled(owner.Handle);if(!enabled&&Pointer!=null)Pointer(0x215,System.Drawing.Point.Empty);EnableWindow(surface.Handle,enabled);QueueArtwork();}
  void Run(Action work){try{work();}catch(System.IO.InvalidDataException ex){if(Failure==null)throw;Failure(ex);}catch(InvalidOperationException ex){if(Failure==null)throw;Failure(ex);}catch(ExternalException ex){if(Failure==null)throw;Failure(ex);}}
  void Created(object sender,EventArgs e){Run(Open);}void Destroyed(object sender,EventArgs e){DropSurface();}void Closed(object sender,FormClosedEventArgs e){Dispose();}void Moved(object sender,EventArgs e){Run(Sync);}void Changed(object sender,EventArgs e){dirty=true;Run(Sync);}void Redraw(object sender,EventArgs e){QueueArtwork();}void Invalidated(object sender,InvalidateEventArgs e){QueueArtwork();}
  internal void ResizeFrame(int caption,int border){Bin.Require(caption>=0&&border>=0,"Invalid isolated frame margins.");bool changed=top!=caption||edge!=border;top=caption;edge=border;if(changed){width=height=0;}Run(Sync);}
  internal void Sync(){if(disposed||syncing||surface==null||surface.Handle==IntPtr.Zero||owner.IsDisposed)return;syncing=true;try{
   if(!owner.Visible||owner.WindowState==FormWindowState.Minimized){ShowWindow(surface.Handle,0);return;}
   var size=owner.ClientSize;if(!Usable(size)){ShowWindow(surface.Handle,0);RestoreClip();return;}bool resized=size.Width!=width||size.Height!=height;var position=owner.PointToScreen(System.Drawing.Point.Empty);
   if(strength!=ThemePreferences.AeroFrostStrength){Bin.Require(host.ApplyStrength(ThemePreferences.AeroFrostStrength),"Isolated backdrop strength update failed.");strength=ThemePreferences.AeroFrostStrength;dirty=true;}
   if(resized){BuildMask(size,position);Bin.Require(host.Resize(size,top,edge),"Isolated composition resize failed.");}
   var interior=ClientInterior;if(clip==null||!object.ReferenceEquals(owner.Region,clip)||clipBounds!=interior){var next=new Region(interior);owner.Region=next;if(clip!=null)clip.Dispose();clip=next;clipBounds=interior;}
   EnableWindow(surface.Handle,IsWindowEnabled(owner.Handle));Bin.Require(SetWindowPos(surface.Handle,IntPtr.Zero,position.X,position.Y,size.Width,size.Height,0x10|0x40|0x4),"Isolated frame positioning failed.");if(resized||dirty)RenderArtwork();
  }finally{syncing=false;if(!disposed&&!owner.IsDisposed&&owner.Visible&&Usable(owner.ClientSize)&&(owner.ClientSize.Width!=width||owner.ClientSize.Height!=height))QueueArtwork();}}
  void BuildMask(Size size,System.Drawing.Point position){ReleaseMask();dc=CreateCompatibleDC(IntPtr.Zero);Bin.Require(dc!=IntPtr.Zero,"Isolated frame memory DC failed.");var info=new Dib{Size=(uint)Marshal.SizeOf(typeof(Dib)),Width=size.Width,Height=-size.Height,Planes=1,Bits=32};dib=CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);Bin.Require(dib!=IntPtr.Zero&&bits!=IntPtr.Zero,"Isolated frame mask DIB failed.");old=SelectObject(dc,dib);var pixels=new byte[size.Width*size.Height*4];for(int y=0;y<size.Height;y++)for(int x=0;x<size.Width;x++)if(y<top||x<edge||x>=size.Width-edge||y>=size.Height-edge)pixels[(y*size.Width+x)*4+3]=1;Marshal.Copy(pixels,0,bits,pixels.Length);var point=new Point2(position.X,position.Y);var dimensions=new Size2(size.Width,size.Height);var origin=new Point2(0,0);var blend=new Blend{Alpha=255,Format=1};Bin.Require(UpdateLayeredWindow(surface.Handle,IntPtr.Zero,ref point,ref dimensions,dc,ref origin,0,ref blend,2),"Isolated alpha-mask upload failed: "+Marshal.GetLastWin32Error());Shape(size);width=size.Width;height=size.Height;MaskBuilds++;}
  bool Usable(Size size){return size.Width>edge*2&&size.Height>top+edge&&size.Width<=16384&&size.Height<=16384;}
  void Shape(Size size){if(edge==0||owner.WindowState==FormWindowState.Maximized){Bin.Require(SetWindowRgn(surface.Handle,IntPtr.Zero,false)!=0,"Could not restore rectangular maximized frame.");return;}var region=CreateRoundRectRgn(0,0,size.Width+1,size.Height+1,12,12);Bin.Require(region!=IntPtr.Zero,"Could not create rounded Aero frame region.");if(SetWindowRgn(surface.Handle,region,false)==0){DeleteObject(region);Bin.Require(false,"Could not apply rounded Aero frame region.");}}
  internal void QueueArtwork(){dirty=true;if(disposed||syncing||queued||!owner.IsHandleCreated||!owner.Visible)return;queued=true;int version=generation;try{owner.BeginInvoke((Action)delegate{if(disposed||version!=generation)return;queued=false;if(dirty)Run(delegate{if(owner.ClientSize.Width!=width||owner.ClientSize.Height!=height)Sync();else RenderArtwork();});});}catch(InvalidOperationException){if(version==generation)queued=false;}}
  internal void RenderArtwork(){if(disposed||host==null||!owner.Visible||owner.WindowState==FormWindowState.Minimized||!Usable(owner.ClientSize))return;if(owner.ClientSize.Width!=width||owner.ClientSize.Height!=height){dirty=true;if(!syncing)Run(Sync);return;}using(var image=artwork()){Bin.Require(image!=null&&image.Size==owner.ClientSize,"Isolated frame artwork has the wrong dimensions.");var data=image.LockBits(new Rectangle(System.Drawing.Point.Empty,image.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);try{Bin.Require(host.Upload(new Rectangle(System.Drawing.Point.Empty,image.Size),data.Scan0,data.Stride),"Isolated frame artwork upload failed.");ArtworkUploads++;dirty=false;}finally{image.UnlockBits(data);}}}
  void ReleaseMask(){if(dc!=IntPtr.Zero&&old!=IntPtr.Zero)SelectObject(dc,old);old=IntPtr.Zero;if(dib!=IntPtr.Zero)DeleteObject(dib);dib=bits=IntPtr.Zero;if(dc!=IntPtr.Zero)DeleteDC(dc);dc=IntPtr.Zero;width=height=0;}
  void DropSurface(){generation++;queued=false;dirty=true;if(watch!=null){watch.Dispose();watch=null;}if(host!=null){host.Dispose();host=null;}if(surface!=null){surface.Dispose();surface=null;}ReleaseMask();}
  // Control.Region owns its assigned region and disposes it when replaced.
  // Keep a private snapshot, and transfer a fresh clone on each restoration
  // (tiny-client recovery can restore more than once before disposal).
  void RestoreClip(){if(!owner.IsDisposed&&clip!=null&&object.ReferenceEquals(owner.Region,clip))owner.Region=originalRegion==null?null:originalRegion.Clone();if(clip!=null){clip.Dispose();clip=null;}}
  public void Dispose(){if(disposed)return;disposed=true;Owners.Remove(owner);owner.LocationChanged-=Moved;owner.ClientSizeChanged-=Changed;owner.VisibleChanged-=Changed;owner.EnabledChanged-=Changed;owner.RegionChanged-=Changed;owner.HandleCreated-=Created;owner.HandleDestroyed-=Destroyed;owner.FormClosed-=Closed;owner.TextChanged-=Redraw;owner.Activated-=Redraw;owner.Deactivate-=Redraw;owner.Invalidated-=Invalidated;DropSurface();try{RestoreClip();}finally{if(originalRegion!=null)originalRegion.Dispose();}}
 }
}
