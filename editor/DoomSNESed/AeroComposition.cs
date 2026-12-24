using System;using System.Linq;using System.Diagnostics;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace DoomSNESed {
 // Vista/7 use native DWM glass; supported Win11 uses desktop acrylic.
 // Whole-window accent blur breaks ordinary GDI text alpha and is not used.
 internal sealed class AeroComposition:IDisposable {
  [StructLayout(LayoutKind.Sequential)]struct Margins{internal int Left,Right,Top,Bottom;}
  [StructLayout(LayoutKind.Sequential)]struct Blur{internal uint Flags;[MarshalAs(UnmanagedType.Bool)]internal bool Enabled;internal IntPtr Region;[MarshalAs(UnmanagedType.Bool)]internal bool Transition;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct OsVersion{internal uint Size,Major,Minor,Build,Platform;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]internal string ServicePack;}
  [StructLayout(LayoutKind.Sequential)]struct Rect{internal int Left,Top,Right,Bottom;internal Rect(Rectangle r){Left=r.Left;Top=r.Top;Right=r.Right;Bottom=r.Bottom;}}
  [StructLayout(LayoutKind.Sequential)]struct TextOptions{internal int Size,Flags,TextColor,BorderColor,ShadowColor,ShadowType;internal System.Drawing.Point ShadowOffset;internal int BorderSize,FontProperty,ColorProperty,State;[MarshalAs(UnmanagedType.Bool)]internal bool Overlay;internal int Glow;internal IntPtr Callback,Parameter;}
  [DllImport("ntdll.dll",CharSet=CharSet.Unicode)]static extern int RtlGetVersion(ref OsVersion v);
  [DllImport("dwmapi.dll")]static extern int DwmIsCompositionEnabled([MarshalAs(UnmanagedType.Bool)]out bool value);
  [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr h,ref Margins margins);
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
  [DllImport("dwmapi.dll")]static extern int DwmEnableBlurBehindWindow(IntPtr h,ref Blur blur);
  [DllImport("uxtheme.dll")]static extern int BufferedPaintInit();
  [DllImport("uxtheme.dll")]static extern int BufferedPaintUnInit();
  [DllImport("uxtheme.dll")]static extern IntPtr BeginBufferedPaint(IntPtr target,ref Rect rect,int format,IntPtr parameters,out IntPtr dc);
  [DllImport("uxtheme.dll")]static extern int GetBufferedPaintBits(IntPtr buffer,out IntPtr bits,out int rowPixels);
  [DllImport("uxtheme.dll")]static extern int BufferedPaintClear(IntPtr buffer,IntPtr rect);
  [DllImport("uxtheme.dll")]static extern int EndBufferedPaint(IntPtr buffer,[MarshalAs(UnmanagedType.Bool)]bool update);
  [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern IntPtr OpenThemeData(IntPtr h,string classes);
  [DllImport("uxtheme.dll")]static extern int CloseThemeData(IntPtr h);
  [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int DrawThemeTextEx(IntPtr theme,IntPtr dc,int part,int state,string text,int count,int flags,ref Rect rect,ref TextOptions options);
  [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern IntPtr GetStyle64(IntPtr h,int index);
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle32(IntPtr h,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]static extern IntPtr SetStyle64(IntPtr h,int index,IntPtr value);
  [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle32(IntPtr h,int index,int value);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
  static long Style(IntPtr h){return IntPtr.Size==8?GetStyle64(h,-16).ToInt64():(uint)GetStyle32(h,-16);}
  static void Style(IntPtr h,long value){if(IntPtr.Size==8)SetStyle64(h,-16,new IntPtr(value));else SetStyle32(h,-16,unchecked((int)value));}
  sealed class FrameHook:NativeWindow {
   readonly AeroComposition owner;internal FrameHook(AeroComposition value){owner=value;}
   internal void Attach(){if(Handle!=IntPtr.Zero)ReleaseHandle();AssignHandle(owner.owner.Handle);}
   protected override void WndProc(ref Message m){
    // WM_PRINT's nonclient flag asks USER32 to repaint a stock caption even
    // though NCCALCSIZE has made this whole window client-owned. Keep the
    // custom caption in captures; this does not capture DWM's desktop blur.
    if((m.Msg==0x317||m.Msg==0x318)&&owner.Enabled){if(m.Msg==0x317)m.LParam=new IntPtr(m.LParam.ToInt64()&~2L);owner.printing=true;try{base.WndProc(ref m);if(owner.isolated!=null&&m.WParam!=IntPtr.Zero){var caption=owner.owner.Controls.OfType<ClassicCaption>().FirstOrDefault();if(caption!=null)using(var artwork=caption.RenderIsolatedFrame())using(var target=Graphics.FromHdc(m.WParam))target.DrawImageUnscaled(artwork,0,0);}}finally{owner.printing=false;}return;}
    if(m.Msg==0x31e){base.WndProc(ref m);owner.Refresh(owner.requested,owner.topMargin,owner.edgeMargin);owner.owner.Invalidate(true);return;}if(m.Msg==0x83&&m.WParam!=IntPtr.Zero&&owner.Enabled){m.Result=IntPtr.Zero;return;}base.WndProc(ref m);}
  }
  readonly Timer tintTimer=new Timer{Interval=16};readonly Stopwatch tintClock=new Stopwatch();float tintFrom,tintTo;internal int ActivationFrames{get;private set;}internal bool NativeTransitionsRequested{get;private set;}
  float TintBlend{get{float t=Math.Min(1f,(float)tintClock.Elapsed.TotalMilliseconds/140f);t=t*t*(3-2*t);return tintFrom+(tintTo-tintFrom)*t;}}
  internal float FrameActivation(bool active){return tintTimer.Enabled?TintBlend:active?1f:0f;}
  void ActivationChanged(object sender,EventArgs e){if(disposed||!Enabled||!owner.Visible)return;float current=tintTimer.Enabled?TintBlend:tintTo;tintFrom=current;tintTo=Form.ActiveForm==owner||owner.ContainsFocus?1f:0f;if(Math.Abs(tintTo-current)<.005f)return;tintClock.Restart();tintTimer.Start();}
  void VisibilityChanged(object sender,EventArgs e){if(!owner.Visible)tintTimer.Stop();}
  void TintTick(object sender,EventArgs e){if(disposed||!Enabled||!owner.Visible){tintTimer.Stop();return;}ActivationFrames++;owner.Invalidate();foreach(Control child in owner.Controls)if(child.Name=="ClassicCaption")child.Invalidate(true);if(tintClock.ElapsedMilliseconds>=140)tintTimer.Stop();}
  readonly bool resize;readonly FrameHook frame;long originalStyle;bool styled;bool requested;int topMargin,edgeMargin;
  void Recreated(object sender,EventArgs e){isolatedFailed=false;DropHost();styled=false;frame.Attach();Refresh(requested,topMargin,edgeMargin);}
  // Only frame bits belong to this component. WS_VISIBLE, WS_DISABLED and
  // minimized/maximized state must come from the live HWND, never from the
  // pre-Show snapshot: replaying that snapshot hides the taskbar window.
  const long OwnedFrameBits=0xc00000L|0x40000L|0x80000L|0x10000L|0x20000L;
  void SetNativeStyle(){long current=Style(owner.Handle);if(!styled){originalStyle=current;styled=true;}long next=(current&~OwnedFrameBits)|(resize?0x40000L:0)|(owner.ControlBox?0x80000L:0)|(owner.MaximizeBox?0x10000L:0)|(owner.MinimizeBox?0x20000L:0);if(next!=current){Style(owner.Handle,next);SetWindowPos(owner.Handle,IntPtr.Zero,0,0,0,0,0x37);}}
  // WinForms' opaque BufferedGraphics blit destroys the DIB alpha emitted by
  // BufferedPaint. Glass must be painted directly to the redirected HWND.
  static readonly System.Reflection.PropertyInfo Buffering=typeof(Control).GetProperty("DoubleBuffered",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  bool savedBuffering,bufferingChanged,printing;AeroHostBackdrop host;AeroIsolatedFrame isolated;AeroFrameInput isolatedInput;bool isolatedFailed;internal string LastIsolatedFailure{get;private set;}internal AeroIsolatedFrame IsolatedFrame{get{return isolated;}}internal AeroHostBackdrop Host{get{return host;}}
  void DirectGlassPainting(){if(bufferingChanged)return;savedBuffering=(bool)Buffering.GetValue(owner,null);Buffering.SetValue(owner,false,null);bufferingChanged=true;}
  void RestoreBuffering(){if(!bufferingChanged)return;if(!owner.IsDisposed)Buffering.SetValue(owner,savedBuffering,null);bufferingChanged=false;}
  readonly AeroCaptionText captionText=new AeroCaptionText();readonly Form owner;bool initialized,disposed;internal bool Enabled{get;private set;}internal string Backend{get;private set;}internal int PaintedFrames{get;private set;}internal int NativeTitleFrames{get;private set;}internal int FallbackTitleFrames{get;private set;}internal int LastTitleResult{get;private set;}internal int TitleCacheBuilds{get{return captionText.Builds;}}internal int LastSurfaceAlpha{get;private set;}internal bool OpaqueMaximized{get{return ThemePreferences.Mode==5&&owner.WindowState==FormWindowState.Maximized;}}
  internal AeroComposition(Form form,bool canResize){owner=form;resize=canResize;frame=new FrameHook(this);if(owner.IsHandleCreated)frame.Attach();owner.HandleCreated+=Recreated;owner.Activated+=ActivationChanged;owner.Deactivate+=ActivationChanged;owner.VisibleChanged+=VisibilityChanged;tintTimer.Tick+=TintTick;try{initialized=BufferedPaintInit()>=0;}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
  internal void Refresh(bool requestedValue,int top,int edge){
   requested=requestedValue;topMargin=top;edgeMargin=edge;if(disposed||owner.IsDisposed||!owner.IsHandleCreated)return;
   if(!requested){Reset();return;}
   try{bool composing;if(!initialized||DwmIsCompositionEnabled(out composing)<0||!composing){Reset();return;}var version=new OsVersion{Size=(uint)Marshal.SizeOf(typeof(OsVersion))};if(RtlGetVersion(ref version)<0){Reset();return;}
    bool legacy=version.Major==6&&version.Minor<=1;bool modern=version.Build>=22621;
    if(!legacy&&!modern){Reset();return;}
    if(modern){bool separate=!isolatedFailed&&ThemePreferences.ClearAeroGlass&&Environment.GetEnvironmentVariable("DOOMSNESTOOLS_AERO_ISOLATED_FRAME")!="0";if(separate){DropHost();separate=TryIsolated(top,edge);}else DropIsolated();if(!separate){if(host!=null&&(!AeroHostBackdrop.Requested||host.Window!=owner.Handle))DropHost();if(host==null)host=AeroHostBackdrop.Create(owner.Handle,owner.ClientSize,top,edge);else if(!host.Resize(owner.ClientSize,top,edge))DropHost();}int backdrop=isolated!=null?1:host==null?3:1;if(DwmSetWindowAttribute(owner.Handle,38,ref backdrop,4)<0){Reset();return;}}
    else{var blur=new Blur{Flags=1,Enabled=true};if(DwmEnableBlurBehindWindow(owner.Handle,ref blur)<0){Reset();return;}}
    int transitions=0;NativeTransitionsRequested=DwmSetWindowAttribute(owner.Handle,3,ref transitions,4)>=0;int rendering=0;DwmSetWindowAttribute(owner.Handle,2,ref rendering,4);if(modern){int corners=2;DwmSetWindowAttribute(owner.Handle,33,ref corners,4);}var margins=isolated!=null?new Margins():new Margins{Left=edge,Right=edge,Top=top,Bottom=edge};if(DwmExtendFrameIntoClientArea(owner.Handle,ref margins)<0){Reset();return;}Enabled=true;DirectGlassPainting();SetNativeStyle();Backend=legacy?"DWM Aero glass":isolated!=null?"Isolated composition frame":host==null?"DWM desktop acrylic":"Composition host backdrop";
   }catch(DllNotFoundException){Reset();}catch(EntryPointNotFoundException){Reset();}
  }
  internal void ResizeGlass(int top,int edge){if(!Enabled||disposed||owner.IsDisposed||!owner.IsHandleCreated)return;bool restoring=edgeMargin==0&&edge>0&&owner.WindowState==FormWindowState.Normal;topMargin=top;edgeMargin=edge;if(restoring&&isolated==null&&!isolatedFailed&&ThemePreferences.ClearAeroGlass&&Backend=="Composition host backdrop"){Refresh(requested,top,edge);return;}if(isolated!=null){isolated.ResizeFrame(top,edge);return;}if(host!=null&&!host.Resize(owner.ClientSize,top,edge))DropHost();var margins=new Margins{Top=top,Left=edge,Right=edge,Bottom=edge};DwmExtendFrameIntoClientArea(owner.Handle,ref margins);}
  bool TryIsolated(int top,int edge){try{if(isolated!=null){isolated.ResizeFrame(top,edge);return true;}var caption=owner.Controls.OfType<ClassicCaption>().FirstOrDefault();if(caption==null)return false;var separate=new AeroIsolatedFrame(owner,top,edge,caption.RenderIsolatedFrame);isolated=separate;separate.Failure=IsolatedFailure;isolatedInput=new AeroFrameInput(owner,()=>separate.Window,()=>caption.Height,()=>owner.Padding.Left,caption.IsolatedCanResize,caption.IsolatedButtonAt,caption.IsolatedButtonState,caption.IsolatedMenu);separate.Pointer=isolatedInput.Process;separate.CursorForPoint=isolatedInput.CursorForPoint;LastIsolatedFailure=null;return true;}catch(InvalidOperationException error){LastIsolatedFailure=error.Message;DropIsolated();return false;}catch(System.IO.InvalidDataException error){LastIsolatedFailure=error.Message;DropIsolated();return false;}catch(ExternalException error){LastIsolatedFailure=error.Message;DropIsolated();return false;}}
  void IsolatedFailure(Exception error){if(disposed||owner.IsDisposed)return;LastIsolatedFailure=error.Message;isolatedFailed=true;DropIsolated();Refresh(requested,topMargin,edgeMargin);owner.Invalidate(true);}
  void DropIsolated(){var input=isolatedInput;var separate=isolated;isolatedInput=null;isolated=null;if(input!=null)input.Dispose();if(separate!=null){separate.Pointer=null;separate.CursorForPoint=null;separate.Failure=null;separate.Dispose();}}
  void DropHost(){if(host==null)return;host.Dispose();host=null;}
  void Reset(){DropIsolated();DropHost();tintTimer.Stop();RestoreBuffering();NativeTransitionsRequested=false;Enabled=false;if(styled&&owner.IsHandleCreated&&!owner.IsDisposed){Style(owner.Handle,(Style(owner.Handle)&~OwnedFrameBits)|(originalStyle&OwnedFrameBits));styled=false;SetWindowPos(owner.Handle,IntPtr.Zero,0,0,0,0,0x37);}if(owner.IsHandleCreated&&!owner.IsDisposed)try{var margins=new Margins();DwmExtendFrameIntoClientArea(owner.Handle,ref margins);int rendering=0;DwmSetWindowAttribute(owner.Handle,2,ref rendering,4);int corners=0;DwmSetWindowAttribute(owner.Handle,33,ref corners,4);int automatic=1;DwmSetWindowAttribute(owner.Handle,38,ref automatic,4);var blur=new Blur{Flags=1,Enabled=false};DwmEnableBlurBehindWindow(owner.Handle,ref blur);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}Enabled=false;Backend="Opaque fallback";}
  // Windows 7 default aero.theme uses sky RGB 74B8FC (Microsoft theme format
  // reference). This is an overlay over the compositor, not its ARGB opacity.
  // BPBF_TOPDOWNDIB preserves alpha in glass regions. Opaque gradient fills
  // would hide the desktop backdrop even when DWM accepted the request.
  internal bool PaintButton(Graphics target,Rectangle bounds,CaptionButton kind,bool down,bool hot,bool active,bool enabled){return PaintButtonFrame(target,bounds,kind,down,hot?1f:0f,active,enabled);}
  internal bool PaintButtonFrame(Graphics target,Rectangle bounds,CaptionButton kind,bool down,float hover,bool active,bool enabled){
   if(!Enabled||bounds.Width<2||bounds.Height<2)return false;IntPtr dc=IntPtr.Zero,paint=IntPtr.Zero,buffer=IntPtr.Zero;bool complete=false;
   try{dc=target.GetHdc();var rect=new Rect(bounds);buffer=BeginBufferedPaint(dc,ref rect,2,IntPtr.Zero,out paint);if(buffer==IntPtr.Zero)return false;BufferedPaintClear(buffer,IntPtr.Zero);IntPtr bits;int row;if(GetBufferedPaintBits(buffer,out bits,out row)<0)return false;using(var bitmap=new Bitmap(bounds.Width,bounds.Height,row*4,PixelFormat.Format32bppPArgb,bits))using(var g=Graphics.FromImage(bitmap))RetroDrawing.AeroCaptionButtonBlend(g,new Rectangle(0,0,bounds.Width-1,bounds.Height-1),kind,down,hover,active,enabled,true);complete=true;return true;}finally{if(buffer!=IntPtr.Zero)EndBufferedPaint(buffer,complete);if(dc!=IntPtr.Zero)target.ReleaseHdc(dc);}
  }
  internal bool Paint(Graphics target,Rectangle bounds,bool active,string title,Icon icon,int reserved){
   if(!Enabled||bounds.Width<2||bounds.Height<2)return false;if(isolated!=null&&!printing){PaintedFrames++;return true;}bool opaque=OpaqueMaximized;float blend=FrameActivation(active);IntPtr dc=IntPtr.Zero,paint=IntPtr.Zero,buffer=IntPtr.Zero;bool complete=false;
   try{dc=target.GetHdc();var rect=new Rect(bounds);buffer=BeginBufferedPaint(dc,ref rect,2,IntPtr.Zero,out paint);if(buffer==IntPtr.Zero)return false;BufferedPaintClear(buffer,IntPtr.Zero);
    IntPtr bits;int row;if(GetBufferedPaintBits(buffer,out bits,out row)<0)return false;using(var bitmap=new Bitmap(bounds.Width,bounds.Height,row*4,PixelFormat.Format32bppPArgb,bits))using(var g=Graphics.FromImage(bitmap)){g.CompositingMode=CompositingMode.SourceOver;bool vista=ThemePreferences.Mode==5;Color tint=opaque||vista?Color.Black:Color.FromArgb(116,184,252);using(var wash=new SolidBrush(Color.FromArgb(opaque?255:(int)(20+blend*12),tint)))g.FillRectangle(wash,new Rectangle(0,0,bounds.Width,bounds.Height));using(var line=new Pen(Color.FromArgb(opaque?0:active?95:45,Color.White)))g.DrawLine(line,0,0,bounds.Width,0);if(!opaque){var saved=g.Save();try{if(title!=null)g.TranslateTransform(-owner.Padding.Left,-owner.Padding.Top);RetroDrawing.AeroGlassOverlay(g,new Rectangle(System.Drawing.Point.Empty,owner.ClientSize),blend,vista,owner.WindowState==FormWindowState.Maximized);}finally{g.Restore(saved);}}if(title!=null)foreach(Control child in owner.Controls){var caption=child as ClassicCaption;if(caption!=null)caption.PaintCaptionGlows(g);}}
    if(title!=null){bool drawn=false;IntPtr theme=OpenThemeData(owner.Handle,"CompositedWindow::Window");try{using(var font=new Font("Segoe UI",9)){IntPtr selected=IntPtr.Zero,hfont=font.ToHfont();try{selected=SelectObject(paint,hfont);var textRect=new Rect(new Rectangle(bounds.Left+24,bounds.Top+1,Math.Max(1,bounds.Width-reserved-28),bounds.Height-2));var options=new TextOptions{Size=Marshal.SizeOf(typeof(TextOptions)),Flags=0x2000|0x800|1,TextColor=opaque?0xffffff:0,Glow=opaque?0:10};if(theme!=IntPtr.Zero&&Backend=="DWM Aero glass"){LastTitleResult=DrawThemeTextEx(theme,paint,0,0,title,-1,0x24|0x800,ref textRect,ref options);drawn=LastTitleResult>=0;if(drawn)NativeTitleFrames++;}if(!drawn)FallbackTitleFrames++;}finally{if(selected!=IntPtr.Zero)SelectObject(paint,selected);DeleteObject(hfont);}}}finally{if(theme!=IntPtr.Zero)CloseThemeData(theme);}if(!drawn)using(var bitmap=new Bitmap(bounds.Width,bounds.Height,row*4,PixelFormat.Format32bppPArgb,bits))using(var g=Graphics.FromImage(bitmap)){captionText.Draw(g,new Rectangle(24,1,Math.Max(1,bounds.Width-reserved-28),bounds.Height-2),title,opaque);}if(icon!=null)using(var g=Graphics.FromHdc(paint))g.DrawIcon(icon,new Rectangle(bounds.Left+4,bounds.Top+(bounds.Height-16)/2,16,16));}
    LastSurfaceAlpha=Marshal.ReadByte(bits,((bounds.Height-1)*row)*4+3);PaintedFrames++;if(host!=null&&!printing){if(host.Upload(bounds,bits,row*4)){complete=false;return true;}DropHost();int acrylic=3;DwmSetWindowAttribute(owner.Handle,38,ref acrylic,4);Backend="DWM desktop acrylic";}complete=true;return true;
   }finally{if(buffer!=IntPtr.Zero)EndBufferedPaint(buffer,complete);if(dc!=IntPtr.Zero)target.ReleaseHdc(dc);}
  }
  public void Dispose(){if(disposed)return;Reset();captionText.Dispose();disposed=true;owner.HandleCreated-=Recreated;owner.Activated-=ActivationChanged;owner.Deactivate-=ActivationChanged;owner.VisibleChanged-=VisibilityChanged;tintTimer.Dispose();frame.ReleaseHandle();if(initialized){BufferedPaintUnInit();initialized=false;}}
 }
}


