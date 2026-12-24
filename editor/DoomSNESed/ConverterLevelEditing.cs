using System;using System.Diagnostics;using System.Drawing;using System.IO;using System.Linq;using System.Threading.Tasks;using System.Windows.Forms;
namespace DoomSNESed {
    public sealed partial class ConverterForm {
        LevelEditSet levelEdits;readonly Button editLevels=Theme.Button("Edit levels...");
        LevelEditSet LevelEditsSnapshot(){
            if(levelEdits==null||levelEdits.Maps.Count==0)return null;
            var copy=LevelEditSet.Clone(levelEdits);copy.Validate(new Rom(romPath.Text,resources),string.IsNullOrWhiteSpace(wadPath.Text)?null:new WadFile(wadPath.Text));return copy;
        }
        void AddLevelEditing(FlowLayoutPanel bottom){
            editLevels.Name="EditLevelsInDoomSNESed";editLevels.Click+=async delegate{await EditLevels();};bottom.Controls.Add(editLevels);
            bottom.Controls.SetChildIndex(editLevels,3);
            tips.SetToolTip(editLevels,"Open the current staged campaign in DoomSNESed. Save with Ctrl+S and close the editor to return level changes for the next build.");
            var discard=Theme.Button("Discard level edits");discard.Name="DiscardEditorLevelEdits";discard.Click+=delegate{
                if(levelEdits==null||levelEdits.Maps.Count==0)return;
                if(MessageBox.Show(this,"Discard the returned level edits from this converter session? Saved editor projects remain on disk.","Level edits",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                levelEdits=null;ResetMapPlan();editLevels.Text="Edit levels...";report.Text="Returned level edits discarded. The next build uses the ROM/PWAD level data.";ShowReport();
            };bottom.Controls.Add(discard);
        }
        async Task EditLevels(){
            if(toolsDocument!=null&&toolsDocument.Native!=null){await EditSharedLevels();return;}
            bool completed=false,progressStarted=false;try{
                FlushText();Bin.Require(File.Exists(romPath.Text),"Choose the base SNES ROM.");
                string executable=GameIntegration.EditorExecutable;Bin.Require(File.Exists(executable),"DoomSNESed is missing from this installation.");
                if(!string.IsNullOrWhiteSpace(wadPath.Text)&&(wad==null||!string.Equals(wad.PathName,Path.GetFullPath(wadPath.Text),StringComparison.OrdinalIgnoreCase)))LoadWad();
                bool custom=!string.IsNullOrWhiteSpace(wadPath.Text);Bin.Require(!custom||wad!=null,"Choose a valid PWAD.");
                string[] selected=custom?levels.CheckedItems.Cast<string>().ToArray():null;Bin.Require(!custom||selected.Length>0&&selected.Length<=27,"Select 1 to 27 levels. Use Compare sizes to check both cartridge sizes.");
                string source=Path.GetFullPath(romPath.Text);WadFile input=custom?wad:null;var edits=LevelEditsSnapshot();var actors=ActorSnapshot();var options=Options();bool substitute=lossy.Checked,expanded=allowExpanded.Checked;
                string directory=Path.Combine(GameIntegration.PatchDirectory,"level-edit-sessions",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
                string staged=Path.Combine(directory,"campaign.sfc"),project=Path.ChangeExtension(staged,".sned");
                Enabled=false;StopAudio();ShowReport();report.Text="Preparing current levels and staged assets for DoomSNESed...";var progress=StartBuildProgress();progressStarted=true;
                await Task.Run(delegate{using(BuildProgress.Listen(progress.Report)){
                    if(custom)ConverterProgram.Convert(source,input,staged,selected,options,substitute,resources,graphicChanges,null,audioChanges,textChanges,engineChanges,actors,edits,expanded);
                    else RetailExport.Build(source,staged,resources,graphicChanges,audioChanges,null,textChanges,expanded,engineChanges,actors,edits);
                }});
                completed=true;FinishBuildProgress(true);progressStarted=false;
                var before=new Rom(source,resources);before.LoadProject(project);
                if(before.Project.RetailAssets){before.Project.RetailAssets=false;before.Project.PackedLevelAssets=true;before.SaveProject(project);}
                int? slot=ChooseEditableLevel(before);if(!slot.HasValue)return;
                // Pin identity before the user spends time in the editor.
                var identity=edits??LevelEditSet.Capture(before,before,input,null);
                report.Text="Editing in DoomSNESed. Save with Ctrl+S, then close DoomSNESed to return here.\r\nProject: "+project;
                using(var process=Process.Start(EditorProcessLaunch.Create(executable,source,project,slot.Value))){
                    Bin.Require(process!=null,"DoomSNESed did not start.");await Task.Run(delegate{process.WaitForExit();});Bin.Require(process.ExitCode==0,"DoomSNESed reported an error. Your saved project remains at "+project);
                }
                var after=new Rom(source,resources);after.LoadProject(project);var returned=LevelEditSet.Capture(before,after,input,identity);
                // Persist the merge before making it active in this converter instance.
                Bin.Atomic(Path.Combine(directory,"returned-level-edits.json"),System.Text.Encoding.UTF8.GetBytes(ProjectJson.Create().Serialize(returned)));
                levelEdits=returned;ResetMapPlan();editLevels.Text=returned.Maps.Count==0?"Edit levels...":"Edit levels ("+returned.Maps.Count+")";
                report.Text="Returned from DoomSNESed. "+returned.Maps.Count+" edited level(s) will be used by Analyze and Build ROM.\r\nEngine, graphics, text and audio settings still come from this converter.\r\nSaved project: "+project;ShowReport();Activate();
            }catch(Exception ex){report.Text="Level editing stopped: "+ex.Message;ShowReport();}
            finally{if(progressStarted)FinishBuildProgress(completed);Enabled=true;}
        }
        int? ChooseEditableLevel(Rom rom){
            var maps=rom.Project.CampaignSlots==null?rom.Project.Maps:rom.Project.CampaignSlots.Select(slot=>rom.Project.Maps.Single(m=>m.Slot==slot)).ToList();
            using(var window=new Form{Text="Edit level in DoomSNESed",Icon=Icon,BackColor=Theme.Panel,ForeColor=Theme.Text,Font=Font,Padding=new Padding(10),StartPosition=FormStartPosition.CenterParent,Size=new Size(500,210),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
                var choices=new ComboBox{Dock=DockStyle.Top,BackColor=Theme.Raised,ForeColor=Theme.Text,DropDownStyle=ComboBoxStyle.DropDownList};foreach(var map in maps)choices.Items.Add(map);choices.SelectedIndex=0;
                var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};var open=Theme.Button("Open editor");open.DialogResult=DialogResult.OK;var cancel=Theme.Button("Cancel");cancel.DialogResult=DialogResult.Cancel;buttons.Controls.Add(open);buttons.Controls.Add(cancel);
                window.Controls.Add(choices);window.Controls.Add(new Label{Dock=DockStyle.Top,Height=48,ForeColor=Theme.Text,Text="Choose the level to open. In DoomSNESed, click Save and return when finished."});window.Controls.Add(buttons);window.AcceptButton=open;window.CancelButton=cancel;ThemePreferences.Style(window);
                return window.ShowDialog(this)==DialogResult.OK?(int?)((Map)choices.SelectedItem).Slot:null;
            }
        }
    }
}
