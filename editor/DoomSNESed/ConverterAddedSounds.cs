using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  void EditAddedSounds(){try{
   var source=new Rom(romPath.Text,resources);
   var draft=audioChanges.Added==null?AddedSoundProject.Capture(source):audioChanges.Added.Copy();
   draft.ValidateSource(source);if(draft.ReferenceKeys==null)draft.RememberReferences();
   var json=ProjectJson.Create();var localEngine=json.Deserialize<EngineSettings>(json.Serialize(engineChanges));var localActors=actorChanges!=null&&actorChanges.SourceSha256==source.SourceHash?ConverterActorDraft.Clone(actorChanges):ConverterActorDraft.Capture(source);
   using(var cancellation=new CancellationTokenSource())
   using(var window=new Form{Name="AddedSoundDialog",Text="Additional sound effects",Width=800,Height=620,StartPosition=FormStartPosition.CenterParent,BackColor=Theme.Panel,ForeColor=Theme.Text}){
    var list=new ListBox{Name="AddedSoundList",Dock=DockStyle.Fill,BackColor=Theme.Background,ForeColor=Theme.Text};
    var meter=new AudioCapacityBar{Name="AddedSoundSlots",Capacity=13};
    var info=new Label{Dock=DockStyle.Top,Height=85,Padding=new Padding(8),Text="Drop one WAV onto the list to add an independent effect, or use Add WAV. Existing waveforms stay available. Each effect has a 3321-byte streamed sample limit. ROM allocation is checked by Analyze allocations before export. A full base ROM may require freeing map or asset space."};
    var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=205,AutoScroll=true,Padding=new Padding(8)};
    var add=Theme.Button("Add WAV...");var replace=Theme.Button("Replace WAV...");var preview=Theme.Button("Preview (1 second)");var save=Theme.Button("Apply changes");var cancel=Theme.Button("Cancel");
    var fit=new CheckBox{Name="AddedSoundFit",Text="Fit duration (trim tail)",AutoSize=true};var preservePitch=new CheckBox{Name="AddedSoundPreservePitch",Text="Preserve WAV pitch",Checked=true,AutoSize=true};buttons.Controls.Add(fit);buttons.Controls.Add(preservePitch);buttons.Controls.Add(add);buttons.Controls.Add(replace);buttons.Controls.Add(preview);buttons.Controls.Add(save);buttons.Controls.Add(cancel);
    var remove=Theme.Button("Remove sound...");remove.Name="RemoveAddedSound";var up=Theme.Button("Move up");up.Name="MoveAddedSoundUp";var down=Theme.Button("Move down");down.Name="MoveAddedSoundDown";buttons.Controls.Add(remove);buttons.Controls.Add(up);buttons.Controls.Add(down);
    Action refresh=delegate{int selected=list.SelectedIndex;list.Items.Clear();for(int i=0;i<draft.Slots.Count;i++)list.Items.Add((107+i)+" - "+draft.Slots[i].Name+" | "+draft.Slots[i].Data.Length+" / 3321 B");if(list.Items.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(selected,list.Items.Count-1));meter.Used=draft.Slots.Count;meter.Caption=draft.Slots.Count+" / 13 additional effect slots; "+draft.Slots.Sum(s=>s.Data.Length)+" sample bytes (tables and ROM packing checked by Analyze)";meter.Invalidate();add.Enabled=draft.Slots.Count<13;remove.Enabled=list.SelectedIndex>=0;up.Enabled=list.SelectedIndex>0;down.Enabled=list.SelectedIndex>=0&&list.SelectedIndex<draft.Slots.Count-1;};
    var soundName=new TextBox{Name="AddedSoundName",BackColor=Theme.Background,ForeColor=Theme.Text,Width=260,MaxLength=64};var rename=Theme.Button("Rename sound");rename.Name="RenameAddedSound";buttons.Controls.Add(soundName);buttons.Controls.Add(rename);list.SelectedIndexChanged+=delegate{soundName.Text=list.SelectedIndex<0?"":draft.Slots[list.SelectedIndex].Name;rename.Enabled=list.SelectedIndex>=0;remove.Enabled=list.SelectedIndex>=0;up.Enabled=list.SelectedIndex>0;down.Enabled=list.SelectedIndex>=0&&list.SelectedIndex<draft.Slots.Count-1;};rename.Click+=delegate{if(list.SelectedIndex<0)return;try{draft.Rename(draft.Slots[list.SelectedIndex].Key,soundName.Text.Trim());refresh();}catch(Exception ex){MessageBox.Show(window,ex.Message,"Rename sound");}};
    bool importing=false;
    Action<AddedSoundProject,int> layout=(next,selection)=>{var mapped=AddedSoundReferences.Remap(source,localEngine,localActors.Draft,next);next.RememberReferences();localEngine=mapped.Settings;localActors.Draft=mapped.Actors;draft=next;refresh();if(draft.Slots.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(selection,draft.Slots.Count-1));};
    Action<int> move=direction=>{if(importing)return;int index=list.SelectedIndex,destination=index+direction;if(index<0||destination<0||destination>=draft.Slots.Count)return;try{var next=draft.Copy();var row=next.Slots[index];next.Slots.RemoveAt(index);next.Slots.Insert(destination,row);layout(next,destination);}catch(Exception ex){MessageBox.Show(window,ex.Message,"Move sound");}};
    up.Click+=delegate{move(-1);};down.Click+=delegate{move(1);};
    remove.Click+=delegate{if(importing||list.SelectedIndex<0)return;try{int index=list.SelectedIndex;string replacement;if(!ChooseAddedSoundReplacement(window,draft,index,out replacement))return;var next=draft.Copy();string key=next.Slots[index].Key;next.Slots.RemoveAt(index);if(replacement!=null)next.Replacements[key]=replacement;layout(next,index);}catch(Exception ex){MessageBox.Show(window,ex.Message,"Remove sound");}};
    Func<bool,string,Task> import=async (adding,path)=>{
     if(importing||!adding&&list.SelectedIndex<0)return;
     if(path==null)using(var file=new OpenFileDialog{Filter="WAV audio|*.wav"}){if(file.ShowDialog(window)!=DialogResult.OK)return;path=file.FileName;}
     int index=list.SelectedIndex,template=adding?25:draft.Slots[index].TemplateEffect;
     bool shorten=fit.Checked,tune=preservePitch.Checked;
     importing=true;buttons.Enabled=false;list.Enabled=false;window.UseWaitCursor=true;StopAudio();
     info.Text="Converting WAV to native BRR... You can close this window to discard the import.";
     try{
      var token=cancellation.Token;var converted=await Task.Run(()=>AddedSoundAudition.Import(source,path,template,shorten,tune,token),token);
      if(window.IsDisposed||window.Disposing)return;
      if(adding){string stem=Path.GetFileNameWithoutExtension(path).Trim();if(stem.Length>54)stem=stem.Substring(0,54);if(stem.Length==0)stem="Sound";string name=stem;int suffix=2;while(draft.Slots.Any(s=>String.Equals(s.Name,name,StringComparison.OrdinalIgnoreCase)))name=stem+" "+suffix++;draft.Add(name,converted.Data);}else draft.Slots[index].Data=(byte[])converted.Data.Clone();
      refresh();info.Text=converted.Report;
     }catch(OperationCanceledException){}catch(Exception ex){if(!window.IsDisposed&&!window.Disposing){info.Text="Import stopped. Existing sounds were preserved.";MessageBox.Show(window,ex.Message,"Sound import");}}
     finally{importing=false;if(!window.IsDisposed&&!window.Disposing){buttons.Enabled=true;list.Enabled=true;window.UseWaitCursor=false;}}
    };
    preview.Click+=delegate{try{if(list.SelectedIndex<0)return;var entry=draft.Slots[list.SelectedIndex];StopAudio();PlayWave(AddedSoundAudition.Wave(source.Bytes,resources,entry));}catch(Exception ex){MessageBox.Show(window,ex.Message,"Preview sound");}};window.FormClosed+=delegate{cancellation.Cancel();StopAudio();};add.Click+=async delegate{await import(true,null);};replace.Click+=async delegate{await import(false,null);};save.Click+=delegate{try{draft.ValidateSource(source);var mapped=AddedSoundReferences.Remap(source,localEngine,localActors.Draft,draft);draft.RememberReferences();localActors.Draft=mapped.Actors;localActors.Validate(source,draft);engineChanges=mapped.Settings;actorChanges=localActors;audioChanges.Added=draft.Slots.Count==0&&draft.SourceSoundCount==107?null:draft.Copy();AssetsChanged();window.DialogResult=DialogResult.OK;}catch(Exception ex){MessageBox.Show(window,ex.Message,"Apply sound changes");}};cancel.Click+=delegate{window.DialogResult=DialogResult.Cancel;};
    list.AllowDrop=true;
    list.DragEnter+=delegate(object sender,DragEventArgs e){var paths=e.Data.GetData(DataFormats.FileDrop) as string[];e.Effect=!importing&&draft.Slots.Count<13&&paths!=null&&paths.Length==1&&String.Equals(Path.GetExtension(paths[0]),".wav",StringComparison.OrdinalIgnoreCase)?DragDropEffects.Copy:DragDropEffects.None;};
    list.DragDrop+=async delegate(object sender,DragEventArgs e){var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(!importing&&draft.Slots.Count<13&&paths!=null&&paths.Length==1&&String.Equals(Path.GetExtension(paths[0]),".wav",StringComparison.OrdinalIgnoreCase))await import(true,paths[0]);};
    window.Controls.Add(list);window.Controls.Add(meter);window.Controls.Add(info);window.Controls.Add(buttons);window.CancelButton=cancel;refresh();ThemePreferences.Style(window);if(window.ShowDialog(this)==DialogResult.OK){if(soundRefresh!=null)soundRefresh();if(engineRefresh!=null)engineRefresh();}
   }
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Additional sound effects");}}
 }
}
