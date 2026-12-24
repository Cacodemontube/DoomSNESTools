using System;using System.IO;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class ConverterForm {
  Action messageRefresh;
  void AddMessageTab(){
   var tab=new TabPage("In-game Text"){BackColor=Theme.Panel};tabs.TabPages.Add(tab);var editor=new NativeMessageEditor{Name="InGameMessageEditor"};tab.Controls.Add(editor);
   var status=new Label{Dock=DockStyle.Bottom,Height=48,Padding=new Padding(8),ForeColor=Theme.Muted,Text="Pickup and locked-door text uses the ROM's red message font. Named messages can be assigned to added weapon pickups."};tab.Controls.Add(status);
   var cache=previewSource;Rom loaded=null;NativeMessageProject active=null;string weaponKeys=null;
   messageRefresh=delegate{
    if(tabs.SelectedTab!=tab)return;
    try{
     Bin.Require(File.Exists(romPath.Text),"Choose a Doom SNES ROM first.");var source=cache.Get(romPath.Text,resources);var weapons=NativeMessageAllocation.Weapons(source,engineChanges);
     if(engineChanges.Weapons==null&&weapons!=null)engineChanges.Weapons=weapons;if(engineChanges.Messages==null)engineChanges.Messages=NativeMessageProject.Capture(source);string keys=weapons==null?"":String.Join("|",weapons.Entries.Select(e=>e.Key+":"+e.Name).ToArray());
     if(!Object.ReferenceEquals(source,loaded)||!Object.ReferenceEquals(active,engineChanges.Messages)||keys!=weaponKeys){editor.LoadSubject(source,engineChanges.Messages,weapons,()=>graphicChanges,()=>AssetsChanged());loaded=source;active=engineChanges.Messages;weaponKeys=keys;ThemePreferences.Style(editor);}else editor.RefreshPreview();
     status.ForeColor=Theme.Muted;status.Text="Changes refresh instantly in the native red font. Editing a named message updates every pickup assigned to it.";
    }catch(Exception ex){status.ForeColor=Theme.ErrorText;status.Text=ex.Message;}
   };
   textFlushers.Add(delegate{if(Object.ReferenceEquals(active,engineChanges.Messages))editor.ValidatePending();});
   tabs.SelectedIndexChanged+=delegate{if(tabs.SelectedTab==tab)messageRefresh();};
   romPath.TextChanged+=delegate{loaded=null;active=null;weaponKeys=null;editor.ClearSubject();if(tabs.SelectedTab==tab)messageRefresh();};
  }
 }
}
