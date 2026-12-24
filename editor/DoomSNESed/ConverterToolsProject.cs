using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed partial class ConverterForm {
        ToolsProject toolsDocument;string toolsProjectPath;
        ToolStripMenuItem projectState;
        void LeaveSharedProject(){toolsDocument=null;toolsProjectPath=null;levels.Enabled=true;ResetMapPlan();if(projectState!=null)projectState.Text="Legacy setup - save as a shared project";}
        void AddProjectMenu(){
            var menu=new MenuStrip();var file=new ToolStripMenuItem("Project");menu.Items.Add(file);
            projectState=new ToolStripMenuItem("No shared project open"){Enabled=false,Name="SharedProjectState"};menu.Items.Add(projectState);
            file.DropDownItems.Add(new ToolStripMenuItem("New project...",null,delegate{
                using(var dialog=new OpenFileDialog{Title="Choose the new project's base Doom SNES ROM",Filter="Doom SNES ROM|*.sfc;*.smc"}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    try{var check=new Rom(dialog.FileName,resources);if(MessageBox.Show(this,"Start a new project? Unsaved edits in this converter window will be discarded. Saved project files remain unchanged.","New project",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                        ApplySetup(new ConverterSetup{Rom=check.PathName,Wad="",Maps=new string[0],Options=new ConversionOptions(),Graphics=new System.Collections.Generic.List<GraphicReplacement>(),Audio=new AudioProject()},"New project");toolsDocument=null;toolsProjectPath=null;levels.Enabled=true;projectState.Text="New project - not saved";
                    }catch(Exception ex){MessageBox.Show(this,ex.Message,"New project");}
                }
            }));
            var openProject=new ToolStripMenuItem("Open project...",null,delegate{OpenToolsProject();}){ShortcutKeys=Keys.Control|Keys.O};
            var saveProject=new ToolStripMenuItem("Save project",null,delegate{SaveToolsProject(false);}){ShortcutKeys=Keys.Control|Keys.S};
            var saveAs=new ToolStripMenuItem("Save project as...",null,delegate{SaveToolsProject(true);}){ShortcutKeys=Keys.Control|Keys.Shift|Keys.S};
            file.DropDownItems.AddRange(new ToolStripItem[]{openProject,saveProject,saveAs,new ToolStripSeparator(),new ToolStripMenuItem("Reimport PWAD / reset native map edits...",null,delegate{
                if(toolsDocument==null||toolsDocument.Native==null)return;
                if(MessageBox.Show(this,"Reimport the selected PWAD next time you save or build? Saved native map edits will be replaced; staged assets and engine settings are kept.","Reimport maps",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
                toolsDocument.Native=null;levelEdits=null;levels.Enabled=true;ResetMapPlan();projectState.Text="PWAD reimport pending";report.Text="PWAD reimport enabled. Choose levels and optimizations, then save the project to prepare the new maps.";
            })});
            // Put the menu in the existing layout: a separately docked strip can be
            // covered by the fill panel after the form restores its saved size.
            MainMenuStrip=menu;menu.Renderer=new EditorMenuRenderer();menu.BackColor=Theme.Panel;menu.ForeColor=Theme.Text;
            var layout=Controls.OfType<TableLayoutPanel>().Single(control=>control.RowCount==5);
            var header=layout.GetControlFromPosition(0,0);layout.Controls.Remove(header);
            var top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,Padding=Padding.Empty};
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.RowStyles.Add(new RowStyle(SizeType.Absolute,26));top.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            menu.Dock=DockStyle.Fill;menu.Margin=Padding.Empty;top.Controls.Add(menu,0,0);top.Controls.Add(header,0,1);
            layout.RowStyles[0].Height+=26;layout.Controls.Add(top,0,0);
        }
        Rom PrepareToolsNative(ConverterSetup setup){
            var source=new Rom(setup.Rom,resources);source.Project.Audio=setup.Audio??new AudioProject();
            if(setup.Actors!=null)setup.Actors.ApplyTo(source);
            source.Project.Engine=setup.Engine??new EngineSettings();source.Project.Graphics=setup.Graphics;
            source.Project.Texts=setup.Texts;ConverterProgram.EnableExpansion(source,setup.AllowExpanded);
            if(string.IsNullOrWhiteSpace(setup.Wad)){
                source.Project.RetailAssets=true;source.Project.CompactAssets=true;
                if(setup.LevelEdits!=null)setup.LevelEdits.ApplyRetail(source);
            }else{
                source.Project.Audio=ConverterProgram.SelectedAudio(setup.Audio,setup.Maps??new string[0]);
                ConverterProgram.EnableTitlePacking(source);
                var conversion=new WadConverter(source,resources){AllowLossy=setup.Substitutions,Options=setup.Options,MapEdits=setup.LevelEdits};
                conversion.Prepare(new WadFile(setup.Wad),setup.Maps??new string[0],setup.Options.MergeSectors,true);
                if(source.Project.ActorDraft!=null)source.Project.ActorDraft.ApplySourceMaps(source.Bytes,source.Project.Maps,SoundChoiceCatalog.For(source.Bytes,source.Project.Audio.Added).Count);
            }
            return source;
        }
        Rom CurrentToolsNative(ConverterSetup setup){
            if(toolsDocument==null||toolsDocument.Native==null)return PrepareToolsNative(setup);
            var source=toolsDocument.OpenNative(setup.Rom,resources);
            PwadFixPolicy.EditNative(source,setup.Options);
            source.Project.Audio=setup.Audio??new AudioProject();source.Project.Engine=setup.Engine??new EngineSettings();
            source.Project.Graphics=setup.Graphics;source.Project.Texts=setup.Texts;ConverterProgram.EnableExpansion(source,setup.AllowExpanded);
            if(setup.Actors!=null)setup.Actors.ApplyTo(source);
            if(source.Project.Placement!=null){
                var maps=CampaignStorage.Playable(source.Project).Select(m=>m.SourceMarker).ToArray();
                source.Project.Audio=ConverterProgram.SelectedAudio(setup.Audio,maps);
                ConverterProgram.EnableTitlePacking(source);
            }
            return source;
        }
        void SaveToolsProject(bool saveAs){try{
            var setup=CaptureSetup();Bin.Require(File.Exists(setup.Rom),"Choose the base Doom SNES ROM first.");
            string path=toolsProjectPath;
            if(path==null||saveAs)using(var dialog=new SaveFileDialog{Filter=ToolsProjectDialogs.Filter,FileName=path==null?"My Doom project.sntproj":Path.GetFileName(path)}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;path=dialog.FileName;}
            SaveToolsProjectFile(path,setup);
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Save project");}}
        internal void SaveToolsProjectFile(string path,ConverterSetup setup){
            ProtectInputFiles(path);Bin.Require(ToolsProject.IsPath(path),"Choose a .sntproj project filename.");
            if(toolsDocument!=null)toolsDocument.CheckUnchanged(path);
            var source=CurrentToolsNative(setup);
            var document=new ToolsProject{BaseRomPath=source.PathName,BaseRomSha256=source.SourceHash,Setup=setup,SelectedSlot=toolsDocument==null?0:toolsDocument.SelectedSlot};
            document.EmbedWad(setup.Wad);document.CaptureNative(source);document.Save(path);
            toolsDocument=document;toolsProjectPath=Path.GetFullPath(path);levels.Enabled=false;ResetMapPlan();
            projectState.Text=Path.GetFileName(path)+" - native maps preserved";
            report.Text="Shared project saved. Open this same file in DoomSNESed to edit maps, or DoomSNESconv to continue assets and engine settings.\r\n"+path+"\r\nNative map edits are preserved. Use Project > Reimport PWAD to replace them from the input WAD.";ShowReport();
        }
        void OpenToolsProject(){using(var dialog=new OpenFileDialog{Filter=ToolsProjectDialogs.Filter+"|Legacy converter setup|*.snconv|Legacy map project|*.sned"})if(dialog.ShowDialog(this)==DialogResult.OK)try{
            if(string.Equals(Path.GetExtension(dialog.FileName),".snconv",StringComparison.OrdinalIgnoreCase)){ApplySetup(ProjectJson.Create().Deserialize<ConverterSetup>(File.ReadAllText(dialog.FileName)),dialog.FileName);LeaveSharedProject();return;}
            OpenToolsProjectFile(dialog.FileName);
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Open project");}}
        internal void OpenToolsProjectFile(string path){
            ToolsProject document;
            if(string.Equals(Path.GetExtension(path),".sned",StringComparison.OrdinalIgnoreCase)){
                var native=ProjectJson.Create().Deserialize<Project>(File.ReadAllText(path));Bin.Require(native!=null,"Invalid legacy map project.");
                document=new ToolsProject{BaseRomSha256=native.SourceSha256,Native=native};
            }else document=ToolsProject.Read(path);
            string source=ToolsProjectDialogs.ResolveRom(this,document,path,romPath.Text);if(source==null)return;
            document.BaseRomPath=source;document.Setup=document.Setup??new ConverterSetup{Options=new ConversionOptions()};
            if(document.Native!=null){var native=document.OpenNative(source,resources);document.CaptureNative(native);}
            document.Setup.Rom=source;document.Setup.Wad=document.ResolveWad(Path.Combine(GameIntegration.PatchDirectory,"project-inputs"));
            ApplySetup(document.Setup,path);toolsDocument=document;toolsProjectPath=ToolsProject.IsPath(path)?Path.GetFullPath(path):null;levels.Enabled=document.Native==null;ResetMapPlan();
            projectState.Text=Path.GetFileName(path)+" - native maps preserved";
            report.Text="Shared project opened: "+toolsProjectPath+"\r\nNative map edits are preserved; building does not reimport the PWAD. Save the project after edits to continue in either tool.";ShowReport();
        }
        async Task EditSharedLevels(){try{
            string executable=GameIntegration.EditorExecutable;Bin.Require(File.Exists(executable),"DoomSNESed is missing from this installation.");
            var setup=CaptureSetup();var native=CurrentToolsNative(setup);int? slot=ChooseEditableLevel(native);if(!slot.HasValue)return;
            toolsDocument.SelectedSlot=slot.Value;
            if(toolsProjectPath==null){SaveToolsProject(false);if(toolsProjectPath==null)return;}else SaveToolsProjectFile(toolsProjectPath,setup);
            Enabled=false;StopAudio();ShowReport();report.Text="Editing this shared project in DoomSNESed. Click Save and return when finished.\r\n"+toolsProjectPath;
            using(var process=Process.Start(EditorProcessLaunch.Create(executable,native.PathName,toolsProjectPath,slot.Value))){
                Bin.Require(process!=null,"DoomSNESed did not start.");await Task.Run(delegate{process.WaitForExit();});Bin.Require(process.ExitCode==0,"DoomSNESed reported an error. Your saved shared project remains at "+toolsProjectPath);
            }
            OpenToolsProjectFile(toolsProjectPath);Activate();
        }catch(Exception ex){report.Text="Shared project editing stopped: "+ex.Message;ShowReport();}finally{Enabled=true;}}
        async Task RunShared(bool analysis){StorageSummary summary=null;try{
            var setup=CaptureSetup();var source=CurrentToolsNative(setup);string output=null;
            if(!analysis)using(var dialog=new SaveFileDialog{Filter="SNES ROM|*.sfc",FileName="DoomSNESTools-modded.sfc"}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;output=dialog.FileName;Bin.Require(string.Equals(Path.GetExtension(output),".sfc",StringComparison.OrdinalIgnoreCase),"Choose an .sfc ROM filename.");ProtectInputFiles(output);foreach(string path in new[]{output,Path.ChangeExtension(output,".sned"),Path.ChangeExtension(output,".dse"),Path.ChangeExtension(output,".conversion.txt")})Bin.Require(toolsProjectPath==null||!string.Equals(Path.GetFullPath(path),Path.GetFullPath(toolsProjectPath),StringComparison.OrdinalIgnoreCase),"Choose another ROM filename to protect the shared project.");}
            Enabled=false;StopAudio();ShowReport();var progress=StartBuildProgress();bool completed=false;
            try{
                byte[] image=await Task.Run(delegate{using(BuildProgress.Listen(progress.Report)){try{return source.Compile();}finally{summary=source.Budget;}}});
                report.Text="Shared native project compiled. Editable maps were preserved.\r\n"+CampaignStorage.Report(source.Budget)+(image.Length==0x400000?GameIntegration.MesenPreviewNotice:"")+AudioCli.Report(source);
                if(!analysis){source.SaveProject(Path.ChangeExtension(output,".sned"));if(!RomLayout.SourceBuilt(source.Bytes))source.SavePatch(Path.ChangeExtension(output,".dse"),image);Bin.Atomic(output,image);Bin.Atomic(Path.ChangeExtension(output,".conversion.txt"),Encoding.UTF8.GetBytes(report.Text));campaign=output;play.Enabled=!RomLayout.SourceBuilt(source.Bytes);report.AppendText("\r\nROM: "+output+"\r\nSave the shared project with Ctrl+S to keep your staged changes.");}
                completed=true;
            }finally{FinishBuildProgress(completed);Enabled=true;}
            storageMeter.Summary=summary;storageMeter.Invalidate();
        }catch(Exception ex){report.Text="Shared project build stopped: "+ex.Message;storageMeter.Summary=summary??new StorageSummary();storageMeter.Summary.Error=ex.Message;storageMeter.Invalidate();ShowReport();}}
    }
}
