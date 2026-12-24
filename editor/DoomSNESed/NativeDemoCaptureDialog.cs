using System;using System.Linq;using System.IO;using System.Drawing;using System.Diagnostics;using System.Threading.Tasks;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class NativeDemoCaptureDialog:Form {
  readonly Func<Task<Rom>> createSource;
  readonly string inputScript;readonly bool audible;readonly NativeDemoLevel level;
  public int RecordedSlot{get;private set;}
  public string StopReason{get;private set;}
  readonly Label status=new Label{Dock=DockStyle.Fill,Padding=new Padding(14),Text="Preparing the current campaign..."};
  readonly ThemedProgressBar progress=new ThemedProgressBar{Dock=DockStyle.Bottom,Height=22};
  readonly Button stop=Theme.Button("Stop and import");
  readonly Timer poll=new Timer{Interval=200};
  Process process;string directory,recording;bool preparing=true,finishing,stopRequested;
  public byte[] Recording{get;private set;}
  public NativeDemoCaptureDialog(Func<Task<Rom>> factory):this(factory,"wait 54000\nquit\n",true){}
  internal NativeDemoCaptureDialog(Func<Task<Rom>> factory,NativeDemoLevel choice):this(factory,"wait 54000\nquit\n",true,choice){}
  internal NativeDemoCaptureDialog(Func<Task<Rom>> factory,string script,bool audio,NativeDemoLevel choice=null){
   level=choice;RecordedSlot=-1;
   createSource=factory;inputScript=script;audible=audio;Text="Record native gameplay demo";Name="NativeDemoCaptureDialog";Size=new Size(650,270);StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;MaximizeBox=false;
   var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(8)};stop.Name="StopDemoCapture";stop.Enabled=false;actions.Controls.Add(stop);Controls.Add(status);Controls.Add(progress);Controls.Add(actions);
   stop.Click+=delegate{Stop();};poll.Tick+=delegate{if(process!=null){if(process.HasExited)Finish();else if(stopRequested){process.Refresh();if(process.MainWindowHandle!=IntPtr.Zero)process.CloseMainWindow();}}};
   Shown+=async delegate{await StartCapture();};ThemePreferences.Style(this);
  }
  async Task StartCapture(){try{
   Bin.Require(createSource!=null,"Recording is not connected to the current campaign.");
   string runtime=GameIntegration.Preview;Bin.Require(File.Exists(runtime),"The bundled PreviewEngine is missing.");
   var source=await createSource();
   RecordedSlot=level==null?XbandRoulette.Slots(source).First():NativeDemoLevel.Resolve(source,new NativeDemoEntry{Slot=level.Slot,Marker=level.Marker},0);
   string label=level==null?NativeDemoLevel.MapId(RecordedSlot):level.Label;
   Text="Record demo - "+label;
   var reporter=new Progress<BuildStep>(value=>{if(!IsDisposed){status.Text=value.Stage+"\r\n"+value.Detail;progress.Value=Math.Max(0,Math.Min(100,value.Percent));}});
   byte[] image=await Task.Run(delegate{using(BuildProgress.Listen(((IProgress<BuildStep>)reporter).Report))return NativeDemoCaptureImage.Build(source,RecordedSlot);});
   directory=Path.Combine(Path.GetTempPath(),"DoomSNESTools","demo-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
   string rom=Path.Combine(directory,"recording.sfc"),script=Path.Combine(directory,"recording.txt"),config=Path.Combine(directory,"runtime.ini");recording=Path.Combine(directory,"recording.demo");
   Bin.Atomic(rom,image);File.WriteAllText(script,inputScript);File.WriteAllText(config,"[Sound]\nEnableAudio = "+(audible?1:0)+"\n");
   var launch=ConverterPlayback.Prepare(runtime,rom,rom,source.Resources,true);launch.WorkingDirectory=directory;launch.Arguments+=" --script "+ConverterPlayback.Quote(script)+" --config "+ConverterPlayback.Quote(config);
   launch.EnvironmentVariables["DOOM_TOOLS_RECORD_DEMO"]=recording;process=Process.Start(launch);preparing=false;stop.Enabled=true;poll.Start();
   progress.Value=100;status.Text="Recording "+label+" in PreviewEngine. Play with the keyboard or controller.\r\n\r\nClose the preview or choose Stop and import when finished. Start/Select, death, a level change or the 4 KB limit ends capture. The preview closes automatically after 15 minutes.\r\n\r\nThe recording uses native input polls. Re-record after changing the level layout or movement rules.";
  }catch(Exception e){preparing=false;status.Text=e.Message;stop.Text="Close";stop.Enabled=true;finishing=true;}}
  void Stop(){if(finishing){Close();return;}if(process==null||process.HasExited){Finish();return;}stopRequested=true;status.Text="Closing the owned preview and saving its native input recording...";stop.Enabled=false;process.CloseMainWindow();}
  void Finish(){if(finishing)return;finishing=true;poll.Stop();try{process.WaitForExit();Bin.Require(process.ExitCode==0,"PreviewEngine did not exit normally; no recording was imported.");Bin.Require(File.Exists(recording),File.Exists(recording+".txt")?File.ReadAllText(recording+".txt"):"No controller gameplay was recorded. Start gameplay and close the preview normally.");var details=File.ReadAllLines(recording+".txt");
   Bin.Require(details.Contains("Map="+RecordedSlot),"The preview reported a different level. The recording was not imported.");
   var data=NativeDemoRecording.Read(File.ReadAllBytes(recording),"Recorded gameplay");
   Bin.Require(details.Contains("Polls="+data.TotalPolls)&&details.Contains("Bytes="+data.Bytes.Length),"The recorded controller stream is incomplete.");
   StopReason=(details.FirstOrDefault(line=>line.StartsWith("Stop="))??"Stop=Finished").Substring(5);
   Recording=data.Bytes;DialogResult=DialogResult.OK;Close();}catch(Exception e){status.Text=e.Message;stop.Text="Close";stop.Enabled=true;}}
  protected override void OnFormClosing(FormClosingEventArgs e){if(preparing){e.Cancel=true;return;}if(process!=null&&!process.HasExited){e.Cancel=true;Stop();return;}base.OnFormClosing(e);}
  protected override void Dispose(bool disposing){if(disposing){poll.Dispose();if(process!=null)process.Dispose();if(Recording!=null&&directory!=null){string path=Path.GetFullPath(directory),root=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"DoomSNESTools"))+Path.DirectorySeparatorChar;Guid id;if(path.StartsWith(root,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(path).StartsWith("demo-",StringComparison.Ordinal)&&Guid.TryParseExact(Path.GetFileName(path).Substring(5),"N",out id)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0){foreach(string name in new[]{"recording.sfc","recording.txt","recording.demo","recording.demo.txt","runtime.ini","last_run_report.json"})try{File.Delete(Path.Combine(path,name));}catch(IOException){}catch(UnauthorizedAccessException){}try{Directory.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}}}}base.Dispose(disposing);}
 }
}
