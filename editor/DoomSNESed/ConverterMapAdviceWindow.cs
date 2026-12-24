using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        void ShowMapAdvice(){
            if(!CurrentWad||NativeCampaign||wadLoading||fittingLevels!=null||levels.Items.Count==0)return;
            try{
                Bin.Require(File.Exists(romPath.Text),"Choose a valid Doom SNES ROM.");
                var setup=CaptureSetup();
                setup.Rom=Path.GetFullPath(setup.Rom);
                var focus=levels.SelectedItem as string??setup.Maps.FirstOrDefault()??(string)levels.Items[0];
                using(var dialog=new MapAdviceWindow(this,setup,wad,focus))dialog.ShowDialog(this);
            }catch(Exception ex){
                MessageBox.Show(this,ex.Message,"Map advice",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }

        sealed class MapAdviceWindow:Form {
            readonly ConverterForm owner;
            readonly ConverterSetup setup;
            readonly WadFile input;
            readonly ComboBox marker=new ComboBox();
            readonly Button one=Theme.Button("Analyze map"),selection=Theme.Button(""),all=Theme.Button(""),
                stop=Theme.Button("Cancel"),view=Theme.Button("View risks..."),save=Theme.Button("Save report..."),
                copy=Theme.Button("Copy report"),previous=Theme.Button("Previous report"),close=Theme.Button("Close");
            readonly ThemedProgressBar progress=new ThemedProgressBar();
            readonly Label status=PwadViewRiskForm.Note(""),title=PwadViewRiskForm.Note(""),
                subtitle=PwadViewRiskForm.Note("Compare Simple and Enhanced at 2 MiB and 4 MiB. No settings are applied and no ROM is written.");
            readonly ListBox pages=new ListBox();
            readonly TextBox details=new TextBox();
            readonly Font strong;
            CancellationTokenSource running;
            bool closing;
            MapAdviceResult result,prior;
            readonly TableLayoutPanel body=PwadViewRiskForm.Row(0,-100);

            internal MapAdviceWindow(ConverterForm parent,ConverterSetup snapshot,WadFile source,string focus){
                owner=parent;setup=snapshot;input=source;
                Name="MapAdviceWindow";Text="Map advice   /   "+Path.GetFileName(input.PathName);Icon=parent.Icon;
                BackColor=Theme.Panel;ForeColor=Theme.Text;
                StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
                AutoScaleMode=AutoScaleMode.Dpi;Font=SystemFonts.MessageBoxFont;strong=new Font(Font,FontStyle.Bold);
                MinimumSize=new Size(822,493);ClientSize=new Size(952,580);
                var grid=PwadViewRiskForm.Stack(30,45,33,26,-100,50);
                grid.Padding=new Padding(17,8,17,12);Controls.Add(grid);
                subtitle.Font=strong;grid.Controls.Add(subtitle,0,0);
                var actions=PwadViewRiskForm.Row(116,155,-50,-50,116);
                grid.Controls.Add(actions,0,1);
                marker.Dock=DockStyle.Fill;marker.DropDownStyle=ComboBoxStyle.DropDownList;
                marker.Name="AdviceMap";marker.AccessibleName="Map to analyze by itself";
                marker.Items.AddRange(input.Levels.ToArray());marker.SelectedItem=focus;
                marker.Margin=new Padding(0,11,7,0);
                actions.Controls.Add(marker,0,0);
                selection.Text="Analyze checked ("+setup.Maps.Length+")";
                all.Text="Whole PWAD ("+input.Levels.Count()+")";
                one.Name="AdviceOne";selection.Name="AdviceChecked";all.Name="AdviceAll";stop.Name="AdviceCancel";
                view.Name="AdviceViews";copy.Name="AdviceCopy";save.Name="AdviceSave";close.Name="AdviceClose";
                foreach(var button in new[]{one,selection,all,stop,view,copy,save,previous,close}){
                    SetActionStyle(button);button.Margin=new Padding(0,4,7,4);
                }
                stop.Margin=new Padding(0,4,0,4);close.Margin=new Padding(0,4,0,4);
                ((WorkspaceButton)one).Emphasized=true;
                actions.Controls.Add(one,1,0);actions.Controls.Add(selection,2,0);
                actions.Controls.Add(all,3,0);actions.Controls.Add(stop,4,0);
                status.AutoEllipsis=true;status.Name="AdviceStatus";
                progress.Name="AdviceProgress";progress.Dock=DockStyle.Fill;progress.Margin=new Padding(0,0,0,8);
                grid.Controls.Add(status,0,2);grid.Controls.Add(progress,0,3);
                body.ColumnStyles[0].Width=0;
                grid.Controls.Add(body,0,4);
                pages.Name="AdvicePages";pages.Dock=DockStyle.Fill;pages.Margin=new Padding(0,0,12,0);
                pages.AccessibleName="Campaign and map recommendations";
                pages.IntegralHeight=false;pages.BorderStyle=BorderStyle.None;
                pages.BackColor=Theme.Background;pages.ForeColor=Theme.Text;
                pages.DrawMode=DrawMode.OwnerDrawFixed;pages.ItemHeight=Math.Max(26,Font.Height+10);
                pages.DrawItem+=DrawPage;pages.SelectedIndexChanged+=delegate{ShowPage();};
                body.Controls.Add(pages,0,0);
                var pane=PwadViewRiskForm.Stack(34,-100);
                pane.Padding=new Padding(10,1,8,8);pane.BackColor=Theme.Background;
                title.Name="AdviceTitle";title.Font=strong;title.AutoEllipsis=true;title.BackColor=Theme.Background;
                title.Text="What should I use?";
                details.Name="AdviceNotes";details.Dock=DockStyle.Fill;details.Margin=Padding.Empty;
                details.BackColor=Theme.Background;details.ForeColor=Theme.Text;
                details.Multiline=true;details.WordWrap=true;details.ScrollBars=ScrollBars.Vertical;
                details.BorderStyle=BorderStyle.None;details.ReadOnly=true;details.AccessibleName="Analysis and next steps";
                details.Text="Choose a map above, use your checked selection or test the entire PWAD.\r\n\r\n"+
                    "A single map gets a detailed view scan. Campaigns get a faster scan of each map and a check of the total space, including staged assets.\r\n\r\n"+
                    "Simple keeps the base renderer. Enhanced adds drawing protection to the output ROM. Both may simplify maps. Inspect the results before choosing.";
                pane.Controls.Add(title,0,0);pane.Controls.Add(details,0,1);body.Controls.Add(pane,1,0);
                var footer=PwadViewRiskForm.Row(149,148,-100,138,150,108);
                previous.Name="AdvicePrevious";previous.Visible=false;
                previous.Click+=delegate{if(running==null&&prior!=null)Display(prior);};
                footer.Padding=new Padding(0,6,0,0);
                footer.Controls.Add(view,0,0);footer.Controls.Add(previous,1,0);footer.Controls.Add(copy,3,0);
                footer.Controls.Add(save,4,0);footer.Controls.Add(close,5,0);
                grid.Controls.Add(footer,0,5);
                one.Click+=async delegate{await Analyze(new[]{(string)marker.SelectedItem});};
                selection.Click+=async delegate{await Analyze(setup.Maps);};
                all.Click+=async delegate{await Analyze(input.Levels.ToArray());};
                stop.Click+=delegate{CancelScan();};
                view.Click+=delegate{Inspect();};save.Click+=delegate{SaveReport();};
                copy.Click+=delegate{
                    if(result==null)return;
                    try{Clipboard.SetText(result.Report);status.Text="Full report copied to the clipboard.";}
                    catch(Exception ex){status.Text="Could not copy the report. "+ex.Message;}
                };
                close.Click+=delegate{Close();};CancelButton=close;
                status.Text="Choose what to check. The map list in your project will stay as it is.";
                ControlsForScan();
                if(marker.Items.Count==1)Shown+=async delegate{await Analyze(new[]{focus});};
                ThemePreferences.Style(this);
            }

            void DrawPage(object sender,DrawItemEventArgs e){
                if(e.Index<0||e.Index>=pages.Items.Count)return;
                bool selected=(e.State&DrawItemState.Selected)!=0;
                Color back=selected?Theme.Selected:pages.BackColor;
                Color ink=selected?Theme.SelectionText:AeroClientStyle.Readable(Theme.Text,back);
                using(var brush=new SolidBrush(back))e.Graphics.FillRectangle(brush,e.Bounds);
                var rect=Rectangle.Inflate(e.Bounds,-8,0);
                var page=(MapAdvicePage)pages.Items[e.Index];
                const TextFormatFlags flags=TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|
                    TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(e.Graphics,page.Name??page.ToString(),strong,rect,ink,flags);
                if(page.Name!=null)TextRenderer.DrawText(e.Graphics,page.Method,Font,rect,ink,flags|TextFormatFlags.Right);
                if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
            }
            void ControlsForScan(){
                bool idle=running==null;
                marker.Enabled=one.Enabled=pages.Enabled=idle;
                all.Enabled=idle&&marker.Items.Count>1;
                selection.Enabled=idle&&setup.Maps.Length!=0&&marker.Items.Count!=1;
                stop.Enabled=!idle;copy.Enabled=save.Enabled=idle&&result!=null;
                previous.Visible=prior!=null;previous.Enabled=idle;
                var page=pages.SelectedItem as MapAdvicePage;
                view.Enabled=idle&&page!=null&&page.Review!=null;
            }
            void Display(MapAdviceResult complete){
                prior=result;result=complete;
                body.ColumnStyles[0].Width=Math.Max(188,TextRenderer.MeasureText("Campaign summary",strong).Width+38);
                bool single=result.Pages.Count==2;
                pages.BeginUpdate();
                try{
                    pages.Items.Clear();pages.Items.AddRange(result.Pages.ToArray());
                    pages.SelectedIndex=single?1:0;
                }finally{pages.EndUpdate();}
                progress.Value=100;
                status.Text=(single?result.Pages[1].Name+"   /   Detailed scan":(result.Pages.Count-1)+" maps   /   Quick scan")+
                    "   /   Four fits checked. Select a result below. Playtest before release.";
            }
            void ShowPage(){
                var page=pages.SelectedItem as MapAdvicePage;
                if(page==null)return;
                if(page.Name!=null)marker.SelectedItem=page.Name;
                title.Text=page.Title;details.Text=page.Text;details.Select(0,0);details.ScrollToCaret();
                ControlsForScan();
            }
            void CancelScan(){
                if(running==null)return;
                stop.Enabled=false;status.Text="Stopping at the next safe point...";
                running.Cancel();
            }
            async Task Analyze(string[] names){
                if(running!=null||closing||names.Length==0)return;
                using(var job=running=new CancellationTokenSource()){
                    ControlsForScan();
                    progress.Value=1;
                    status.Text="Checking "+(names.Length==1?names[0]:names.Length+" maps")+"...";
                    var oldTitle=title.Text;var oldText=details.Text;
                    title.Text="Checking "+(names.Length==1?names[0]:names.Length+" maps")+"   /   Current assets and Engine settings";
                    details.Text="Results will appear after each fit. Large campaigns can take several minutes.\r\n"+
                        "The recommendation will use all four results.\r\n\r\n";
                    IProgress<string> partial=new Progress<string>(message=>{
                        if(IsDisposed||running!=job||job.IsCancellationRequested)return;
                        details.AppendText(message+"\r\n\r\n");
                    });
                    IProgress<BuildStep> updates=new Progress<BuildStep>(s=>{
                        if(IsDisposed||running!=job||job.IsCancellationRequested)return;
                        progress.Value=Math.Max(progress.Value,s.Percent);
                        status.Text=s.Stage+"   /   "+s.Detail;
                    });
                    try{
                        var report=await Task.Run(()=>MapAdviceResult.Analyze(setup,input,owner.resources,
                            names,job.Token,updates.Report,partial.Report),job.Token);
                        job.Token.ThrowIfCancellationRequested();
                        if(IsDisposed)return;
                        Display(report);
                    }catch(OperationCanceledException){
                        if(!IsDisposed){title.Text=oldTitle;details.Text=oldText;progress.Value=0;status.Text="Analysis canceled. No settings changed."+
                            (result!=null?" Previous results are still shown.":"");}
                    }catch(Exception ex){
                        if(!IsDisposed){
                            progress.Value=0;status.Text="Analysis stopped. No settings changed.";
                            if(result!=null)prior=result;
                            result=null;pages.Items.Clear();body.ColumnStyles[0].Width=0;title.Text="Check the inputs";details.Text=ex.Message;
                        }
                    }finally{
                        running=null;
                        if(!IsDisposed){
                            ControlsForScan();
                            if(closing)Close();
                        }
                    }
                }
            }
            void Inspect(){
                var page=pages.SelectedItem as MapAdvicePage;
                if(page==null||page.Review==null||running!=null)return;
                using(var window=new PwadViewRiskForm(page.Review.Result,page.Name,
                    page.Trial.Budget.ViewStorageReport,false,false,renderBudget:page.Review.Info.RenderBudget,highDetail:page.Trial.HighDetail){Icon=Icon})
                    window.ShowDialog(this);
            }
            void SaveReport(){
                if(result==null)return;
                using(var file=new SaveFileDialog{Filter="Text report|*.txt",DefaultExt="txt",
                    FileName=Path.GetFileNameWithoutExtension(input.PathName)+"-map-advice.txt"}){
                    if(file.ShowDialog(this)!=DialogResult.OK)return;
                    try{
                        owner.ProtectInputFiles(file.FileName);
                        Bin.Require(string.Equals(Path.GetExtension(file.FileName),".txt",StringComparison.OrdinalIgnoreCase),
                            "Choose a .txt filename for this report.");
                        Bin.Atomic(file.FileName,Encoding.UTF8.GetBytes(result.Report));
                        status.Text="Saved "+file.FileName;
                    }catch(Exception ex){MessageBox.Show(this,ex.Message,"Map advice",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                }
            }
            protected override void OnFormClosing(FormClosingEventArgs e){
                if(running!=null){e.Cancel=true;closing=true;CancelScan();}
                base.OnFormClosing(e);
            }
            protected override void Dispose(bool disposing){
                if(disposing){if(running!=null)running.Cancel();strong.Dispose();}
                base.Dispose(disposing);
            }
        }
    }
}
