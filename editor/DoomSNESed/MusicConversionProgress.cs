using System;using System.Threading.Tasks;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class MusicConversionProgress:UserControl {
  readonly ThemedProgressBar bar=new ThemedProgressBar{Dock=DockStyle.Bottom,Name="MusicConversionProgressBar"};
  readonly Label status=new ProgressStatusLabel{Dock=DockStyle.Fill,Name="MusicConversionStatus",AutoEllipsis=true,Padding=new Padding(8,3,8,3)};int percent;
  public int Percent{get{return percent;}}public string Status{get{return status.Text;}}
  public MusicConversionProgress(){Name="MusicConversionProgress";Dock=DockStyle.Bottom;Height=70;Visible=false;BackColor=Theme.Panel;status.ForeColor=Theme.Text;Controls.Add(status);Controls.Add(bar);}
  public void Begin(){percent=0;Visible=true;Report(new BuildStep(1,"Preparing music conversion","Reading score and selected conversion settings"));}
  public void Report(BuildStep step){if(IsDisposed)return;percent=Math.Max(percent,Math.Min(98,step.Percent));bar.Value=percent;status.Text=percent+"% | "+step.Stage+"\n"+step.Detail;}
  public void Finish(bool success){if(IsDisposed)return;if(success){percent=100;bar.Value=100;}status.Text=success?"100% | Music conversion completed":"Stopped | See the track report for the error";}
 }
 public sealed partial class ConverterForm {
  readonly MusicConversionProgress musicConversionProgress=new MusicConversionProgress();int musicWorkGeneration;
  async Task<T> RunMusicConversion<T>(Func<T> work){int generation=++musicWorkGeneration;musicConversionProgress.Begin();IProgress<BuildStep> progress=new Progress<BuildStep>(step=>{if(!IsDisposed&&generation==musicWorkGeneration)musicConversionProgress.Report(step);});bool success=false;try{T result=await Task.Run(()=>{using(BuildProgress.Listen(step=>progress.Report(step)))return work();});success=true;return result;}finally{if(generation==musicWorkGeneration){musicWorkGeneration++;musicConversionProgress.Finish(success);}}}
 }
}
