using System;using System.Drawing;using System.Runtime.InteropServices;
namespace DoomSNESed {
 // Optional modern glass backend. The helper owns only this application's
 // window and frame surfaces; ordinary GDI controls remain separate HWNDs.
 internal sealed class AeroHostBackdrop:IDisposable {
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroCreate(IntPtr window,out IntPtr frame);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroResize(IntPtr frame,int width,int height,int caption,int border);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroUpload(IntPtr frame,int x,int y,int width,int height,IntPtr data,int stride);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroDestroy(IntPtr frame);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroInspect(IntPtr frame,[Out]uint[] values,uint count);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern uint DoomAeroApiVersion();
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroSetStrength(IntPtr frame,uint percent);
  [DllImport("DoomSNESAero.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAeroInspectStrength(IntPtr frame,[Out]uint[] values,uint count);
  IntPtr handle;internal readonly IntPtr Window;internal int Uploads{get;private set;}
  internal static bool Requested{get{string preview=Environment.GetEnvironmentVariable("DOOMSNESTOOLS_AERO_HOST_PROTOTYPE");return preview=="1"||preview!="0"&&ThemePreferences.ClearAeroGlass;}}
  AeroHostBackdrop(IntPtr window,IntPtr native){Window=window;handle=native;}
  internal static AeroHostBackdrop Create(IntPtr window,Size size,int top,int edge){if(!Requested)return null;IntPtr native=IntPtr.Zero;try{if(DoomAeroApiVersion()!=2||DoomAeroCreate(window,out native)<0||native==IntPtr.Zero)return null;var result=new AeroHostBackdrop(window,native);if(result.Resize(size,top,edge)){native=IntPtr.Zero;return result;}}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}catch(BadImageFormatException){}finally{if(native!=IntPtr.Zero)DoomAeroDestroy(native);}return null;}
  internal bool Resize(Size size,int top,int edge){return handle!=IntPtr.Zero&&DoomAeroSetStrength(handle,(uint)ThemePreferences.AeroFrostStrength)>=0&&DoomAeroResize(handle,size.Width,size.Height,Math.Min(size.Height,top),Math.Min(edge,Math.Min(size.Width/2,size.Height)))>=0;}
  internal uint[] InspectStrength(){var values=new uint[4];return handle!=IntPtr.Zero&&DoomAeroInspectStrength(handle,values,4)>=0?values:null;}
  internal bool ApplyStrength(int percent){return handle!=IntPtr.Zero&&percent>=5&&percent<=100&&DoomAeroSetStrength(handle,(uint)percent)>=0;}
  internal bool Upload(Rectangle bounds,IntPtr bits,int stride){if(handle==IntPtr.Zero)return false;if(DoomAeroUpload(handle,bounds.X,bounds.Y,bounds.Width,bounds.Height,bits,stride)<0)return false;Uploads++;return true;}
  internal uint[] Inspect(){var values=new uint[8];return handle!=IntPtr.Zero&&DoomAeroInspect(handle,values,8)>=0?values:null;}
  public void Dispose(){if(handle==IntPtr.Zero)return;int result=DoomAeroDestroy(handle);if(result<0)throw new InvalidOperationException("Could not release the application glass surface: "+result.ToString("X8"));handle=IntPtr.Zero;}
 }
}
