using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class NativeMessageEditor:UserControl {
  sealed class Choice {public string Key,Name;public override string ToString(){return Name;}}
  readonly ListBox targets=new ListBox{Name="MessageTargets",Dock=DockStyle.Fill,BackColor=Theme.Panel,ForeColor=Theme.Text};
  readonly ComboBox messages=new ComboBox{Name="MessageAssignment",Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
  readonly TextBox text=new TextBox{Name="MessageText",Dock=DockStyle.Top,CharacterCasing=CharacterCasing.Upper,MaxLength=27};
  readonly TextBox name=new TextBox{Name="NewMessageName",Width=200};
  readonly NativeTextPreview preview=new NativeTextPreview{Name="RedMessagePreview",Dock=DockStyle.Fill,BackColor=Color.Black};
  readonly Label status=new Label{Name="MessageStatus",Dock=DockStyle.Bottom,Height=54};
  readonly Button add=Theme.Button("Add named message"),remove=Theme.Button("Delete named message"),restore=Theme.Button("Restore target text");
  readonly Dictionary<string,string> invalidDrafts=new Dictionary<string,string>();
  Rom rom;NativeMessageProject project;AdditionalWeaponProject weapons;Func<List<GraphicReplacement>> graphics;Action changed;bool loading;
  public NativeMessageEditor(){
   Dock=DockStyle.Fill;var split=new SplitContainer{Dock=DockStyle.Fill,Width=1000,SplitterDistance=300};Controls.Add(split);split.Panel1.Controls.Add(targets);
   split.Panel1.Controls.Add(new Label{Dock=DockStyle.Top,Height=42,Text="Pickup and locked-door messages",Padding=new Padding(8)});
   var panel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(12)};split.Panel2.Controls.Add(panel);panel.Controls.Add(preview);panel.Controls.Add(status);
   var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=96,AutoScroll=true};actions.Controls.Add(new Label{Text="New message name:",AutoSize=true,Margin=new Padding(3,6,3,3)});actions.Controls.Add(name);actions.Controls.Add(add);actions.Controls.Add(remove);actions.Controls.Add(restore);panel.Controls.Add(actions);
   panel.Controls.Add(text);panel.Controls.Add(new Label{Dock=DockStyle.Top,Height=40,Text="Message text - red native font; refreshes as you type"});panel.Controls.Add(messages);
   panel.Controls.Add(new Label{Dock=DockStyle.Top,Height=48,Text="Assign an existing message or create a named message below.\nOne line, up to 27 uppercase characters."});
   targets.SelectedIndexChanged+=delegate{if(!loading)RefreshAssignment();};messages.SelectedIndexChanged+=delegate{if(loading||project==null||targets.SelectedItem==null)return;var target=(Choice)targets.SelectedItem;var choice=messages.SelectedItem as Choice;if(choice==null)return;project.Assign(target.Key,String.IsNullOrEmpty(choice.Key)?null:choice.Key);if(changed!=null)changed();RefreshText();};
   text.TextChanged+=delegate{if(loading||project==null||messages.SelectedItem==null)return;RefreshPreview();try{var choice=(Choice)messages.SelectedItem;project.SetText(choice.Key,text.Text);invalidDrafts.Remove(choice.Key);status.Text=text.Text.Length+" / 27 characters. Changes staged.";status.ForeColor=Theme.Mint;if(changed!=null)changed();}catch(Exception ex){invalidDrafts[((Choice)messages.SelectedItem).Key]=text.Text;status.Text=ex.Message+" Last valid text remains staged.";status.ForeColor=Theme.ErrorText;}};
   add.Click+=delegate{Run(delegate{var item=project.Add(name.Text,text.Text);project.Assign(((Choice)targets.SelectedItem).Key,item.Key);RefreshAssignment();if(changed!=null)changed();});};
   remove.Click+=delegate{Run(delegate{var choice=messages.SelectedItem as Choice;Bin.Require(choice!=null&&project.Added.Any(e=>e.Key==choice.Key),"Choose an added named message to delete.");project.Remove(choice.Key);invalidDrafts.Remove(choice.Key);RefreshAssignment();if(changed!=null)changed();});};
   restore.Click+=delegate{Run(delegate{string target=((Choice)targets.SelectedItem).Key;project.Assignments.Remove(target);invalidDrafts.Remove(target);if(project.Defaults.ContainsKey(target))project.SetText(target,project.Defaults[target]);RefreshAssignment();if(changed!=null)changed();});};
   SetEditing(false);
   ThemePreferences.Style(this);
  }
  // WinForms ignores a disabled label's ForeColor and draws embossed text.
  // Leave instructions legible while the unavailable editing controls stay inert.
  void SetEditing(bool ready){
   targets.Enabled=messages.Enabled=name.Enabled=add.Enabled=restore.Enabled=ready;
   if(!ready){text.Enabled=remove.Enabled=false;name.Clear();}
  }
  void Run(Action action){try{Bin.Require(project!=null&&targets.SelectedItem!=null,"Load a ROM and choose a message target.");action();}catch(Exception ex){status.Text=ex.Message;status.ForeColor=Theme.ErrorText;}}
  public void LoadSubject(Rom source,NativeMessageProject draft,AdditionalWeaponProject addedWeapons,Func<List<GraphicReplacement>> stagedGraphics,Action onChanged){
   Bin.Require(source!=null&&draft!=null,"Load a source ROM and message project.");draft.Validate(source,addedWeapons);string selected=targets.SelectedItem==null?null:((Choice)targets.SelectedItem).Key;if(!Object.ReferenceEquals(project,draft)||!Object.ReferenceEquals(rom,source))invalidDrafts.Clear();rom=source;project=draft;weapons=addedWeapons;graphics=stagedGraphics;changed=onChanged;
   loading=true;try{targets.Items.Clear();foreach(var target in NativeMessageCatalog.Read(rom))targets.Items.Add(new Choice{Key=target.Key,Name=target.Name});if(weapons!=null)foreach(var weapon in weapons.Entries)targets.Items.Add(new Choice{Key="weapon:"+weapon.Key,Name=weapon.Name+" (added weapon)"});SetEditing(true);if(targets.Items.Count>0){targets.SelectedIndex=0;for(int i=0;i<targets.Items.Count;i++)if(((Choice)targets.Items[i]).Key==selected){targets.SelectedIndex=i;break;}}}finally{loading=false;}RefreshAssignment();
  }
  void RefreshAssignment(){if(project==null||targets.SelectedItem==null)return;var target=(Choice)targets.SelectedItem;string assigned;project.Assignments.TryGetValue(target.Key,out assigned);if(assigned==null)assigned=project.Defaults.ContainsKey(target.Key)?target.Key:"";loading=true;try{messages.Items.Clear();if(!project.Defaults.ContainsKey(target.Key))messages.Items.Add(new Choice{Key="",Name="No pickup message"});foreach(var item in NativeMessageCatalog.Read(rom))messages.Items.Add(new Choice{Key=item.Key,Name=item.Name});foreach(var item in project.Added)messages.Items.Add(new Choice{Key=item.Key,Name=item.Name+" (named)"});messages.SelectedIndex=-1;for(int i=0;i<messages.Items.Count;i++)if(((Choice)messages.Items[i]).Key==assigned){messages.SelectedIndex=i;break;}}finally{loading=false;}RefreshText();}
  void RefreshText(){loading=true;try{var choice=messages.SelectedItem as Choice;text.Text=choice==null||String.IsNullOrEmpty(choice.Key)?"":invalidDrafts.ContainsKey(choice.Key)?invalidDrafts[choice.Key]:project.Text(choice.Key);text.Enabled=choice!=null&&!String.IsNullOrEmpty(choice.Key);remove.Enabled=choice!=null&&project.Added.Any(e=>e.Key==choice.Key);status.ForeColor=Theme.Mint;status.Text=text.Text.Length+" / 27 characters.";}finally{loading=false;}RefreshPreview();}
  public void ValidatePending(){Bin.Require(invalidDrafts.Count==0,"Fix invalid in-game message text before building or saving.");if(project!=null)project.Validate(rom,weapons);}
  public void ClearSubject(){loading=true;try{rom=null;project=null;weapons=null;graphics=null;changed=null;invalidDrafts.Clear();targets.Items.Clear();messages.Items.Clear();text.Text="";status.Text="Load a Doom SNES ROM to edit its pickup and locked-door messages.";SetEditing(false);Image old=preview.Image;preview.Image=null;if(old!=null)old.Dispose();}finally{loading=false;}}
  public void RefreshPreview(){if(rom==null)return;var changes=graphics==null?null:graphics();var font=changes==null?null:changes.LastOrDefault(g=>g.Screen==PickupFont.Screen);Image old=preview.Image;preview.Image=PickupFont.MessagePreview(rom,text.Text,font);if(old!=null)old.Dispose();}
  protected override void Dispose(bool disposing){if(disposing&&preview.Image!=null){var image=preview.Image;preview.Image=null;image.Dispose();}base.Dispose(disposing);}
 }
}





