using System;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  sealed class SoundReplacementChoice {internal string Key,Label;public override string ToString(){return Label;}}
  static bool ChooseAddedSoundReplacement(IWin32Window owner,AddedSoundProject draft,int index,out string key){
   key=null;using(var dialog=new Form{Name="AddedSoundReplacementDialog",Text="Remove "+draft.Slots[index].Name,Width=570,Height=240,StartPosition=FormStartPosition.CenterParent,BackColor=Theme.Panel,ForeColor=Theme.Text}){
    var label=new Label{Dock=DockStyle.Top,Height=65,Padding=new Padding(10),Text="Choose the sound that should replace references to this effect. Unused effects can be removed without a replacement. Changes remain local until Apply changes."};
    var choices=new ComboBox{Name="AddedSoundReplacement",Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Theme.Background,ForeColor=Theme.Text};
    choices.Items.Add(new SoundReplacementChoice{Label="No replacement (only if unused)"});
    for(int id=0;id<107;id++)choices.Items.Add(new SoundReplacementChoice{Key="effect:"+id,Label=id+" - "+((WeaponEffect)id)});
    foreach(var slot in draft.Slots.Where((s,i)=>i!=index))choices.Items.Add(new SoundReplacementChoice{Key=slot.Key,Label="Added - "+slot.Name});choices.SelectedIndex=26;
    var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};var cancel=Theme.Button("Cancel");cancel.DialogResult=DialogResult.Cancel;var accept=Theme.Button("Remove");accept.Name="ConfirmRemoveAddedSound";accept.DialogResult=DialogResult.OK;buttons.Controls.Add(cancel);buttons.Controls.Add(accept);
    dialog.Controls.Add(choices);dialog.Controls.Add(label);dialog.Controls.Add(buttons);dialog.AcceptButton=accept;dialog.CancelButton=cancel;ThemePreferences.Style(dialog);if(dialog.ShowDialog(owner)!=DialogResult.OK)return false;key=((SoundReplacementChoice)choices.SelectedItem).Key;return true;
   }
  }
 }
}
