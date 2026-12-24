using System;using System.Diagnostics;using System.Drawing;using System.IO;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace DoomSNESed {
 // Hosts only a process created by this control; no unrelated windows are
 // searched or modified. The input script gives every session a finite end.
 public sealed class MovementRuntimeHost:Panel {
  [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetParent(IntPtr child,IntPtr parent);
  [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr window);
  [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint flags);
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr window,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetWindowLong(IntPtr window,int index,int value);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
  [DllImport("user32.dll")]static extern bool PostMessage(IntPtr window,uint message,IntPtr wparam,IntPtr lparam);
  readonly Timer poll=new Timer{Interval=80};Process process;IntPtr child;DateTime started;string directory;public Action<string> Status;public bool Running{get{return process!=null&&!process.HasExited;}}
  public MovementRuntimeHost(){Dock=DockStyle.Fill;Name="MovementRuntimeHost";BackColor=Color.Black;poll.Tick+=delegate{Poll();};Resize+=delegate{Fit();};}
  public void Start(string image,string script,string sessionDirectory){Stop();string executable=GameIntegration.Preview;Bin.Require(File.Exists(executable),"Keep PreviewEngine in its preview-runtime folder.");directory=sessionDirectory;var info=new ProcessStartInfo(executable,"--modified-rom --rom "+ConverterPlayback.Quote(image)+" --no-launcher --script "+ConverterPlayback.Quote(script)+" --config "+ConverterPlayback.Quote(Path.Combine(directory,"runtime.ini"))){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=directory,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardError=true,RedirectStandardOutput=true};info.EnvironmentVariables["SDL_AUDIODRIVER"]="dummy";process=new Process{StartInfo=info};string log=Path.Combine(directory,"runtime.log");var gate=new object();DataReceivedEventHandler write=delegate(object sender,DataReceivedEventArgs e){if(e.Data==null)return;lock(gate)try{File.AppendAllText(log,e.Data+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}};process.OutputDataReceived+=write;process.ErrorDataReceived+=write;try{process.Start();}catch{process.Dispose();process=null;throw;}File.WriteAllText(Path.Combine(directory,"runtime.pid"),process.Id.ToString());process.BeginOutputReadLine();process.BeginErrorReadLine();started=DateTime.UtcNow;child=IntPtr.Zero;poll.Start();if(Status!=null)Status("Starting PreviewEngine and entering the E2M1 reference...");}
  void Poll(){if(process==null)return;if(process.HasExited){int code=process.ExitCode;process.WaitForExit();process.Dispose();if(code==0)MovementRuntimeScene.Cleanup(directory);process=null;child=IntPtr.Zero;poll.Stop();if(Status!=null)Status(code==0?"Preview complete. Replay starts a fresh native session.":"PreviewEngine stopped with exit code "+code+". See the session log.");return;}
#if TOOLS_UNIX
   if(Status!=null)Status("PreviewEngine is running in its own window.");
#else
   if(child==IntPtr.Zero){process.Refresh();IntPtr window=process.MainWindowHandle;uint id;if(window!=IntPtr.Zero&&GetWindowThreadProcessId(window,out id)!=0&&id==(uint)process.Id){int style=GetWindowLong(window,-16);SetParent(window,Handle);int error=Marshal.GetLastWin32Error();if(GetAncestor(window,1)!=Handle){if(Status!=null)Status("PreviewEngine is running separately; this Windows session did not embed its window (error "+error+").");return;}child=window;SetWindowLong(child,-16,(style&~unchecked((int)0x80cf0000))|0x50000000);Fit();if(Status!=null)Status("Live PreviewEngine / original E2M1 geometry with staged graphics and movement. Finite 12-second action.");}else if((DateTime.UtcNow-started).TotalSeconds>30&&Status!=null)Status("Waiting for PreviewEngine's game window...");}
#endif
  }
  void Fit(){if(child!=IntPtr.Zero&&process!=null&&!process.HasExited)SetWindowPos(child,IntPtr.Zero,0,0,Math.Max(1,ClientSize.Width),Math.Max(1,ClientSize.Height),0x74);}
  public void Stop(){poll.Stop();if(process==null)return;if(!process.HasExited){if(child!=IntPtr.Zero){uint id;if(GetWindowThreadProcessId(child,out id)!=0&&id==(uint)process.Id)PostMessage(child,0x10,IntPtr.Zero,IntPtr.Zero);}else process.CloseMainWindow();}var closing=process;string closingDirectory=directory;process=null;child=IntPtr.Zero;System.Threading.Tasks.Task.Run(delegate{try{if(closing.WaitForExit(30000)){closing.WaitForExit();MovementRuntimeScene.Cleanup(closingDirectory);}}catch(InvalidOperationException){}finally{closing.Dispose();}});}
  protected override void Dispose(bool disposing){if(disposing){Stop();poll.Dispose();}base.Dispose(disposing);}
 }
}
