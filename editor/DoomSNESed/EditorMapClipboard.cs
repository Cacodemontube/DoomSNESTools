using System;using System.Linq;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed partial class EditorForm {
  const string MapClipboardFormat="DoomSNESed.MapFragment.v1";MapFragment localMapClipboard;bool localClipboardOnly;
  Func<string> readMapClipboard=delegate{return Clipboard.ContainsData(MapClipboardFormat)?Clipboard.GetData(MapClipboardFormat) as string:null;};
  Action<string> writeMapClipboard=delegate(string json){var data=new DataObject();data.SetData(MapClipboardFormat,false,json);Clipboard.SetDataObject(data,true);};
  void CopyMapSelection(){
   if(scene.Visible||EditingText())return;NeedRom();
   int[] selected=canvas.Selection.Count>0?canvas.Selection.OrderBy(i=>i).ToArray():items.SelectedIndices.Cast<int>().ToArray();
   var fragment=MapClipboard.Capture(map,mode,selected,rom.SourceHash);bool shared=true;
   try{writeMapClipboard(ProjectJson.Create().Serialize(fragment));}catch(ExternalException){shared=false;}
   localMapClipboard=fragment;localClipboardOnly=!shared;Status("Copied "+mode.ToLowerInvariant()+". Move the pointer and press Ctrl+V to paste."+(shared?"":" Windows clipboard is busy; this editor session retains the copy."));
  }
  void PasteMapSelection(){
   if(scene.Visible||EditingText())return;NeedRom();MapFragment fragment=null;
   if(localClipboardOnly)fragment=localMapClipboard;
   else try{string json=readMapClipboard();if(json!=null)fragment=ProjectJson.Create().Deserialize<MapFragment>(json);}catch(ExternalException){fragment=localMapClipboard;}
   Bin.Require(fragment!=null,"Copy a DoomSNESed map selection first.");
   MapPasteResult pasted=null;Point position=canvas.CursorPoint;
   Edit(delegate{
    pasted=MapClipboard.Paste(map,fragment,position,rom.SourceHash);
    Bin.Require(pasted.Map.Things.All(t=>rom.PlaceableObject(t.Type)),"The pasted selection uses an actor unavailable in this ROM project.");
    int index=rom.Project.Maps.FindIndex(m=>m.Slot==map.Slot);map=pasted.Map;rom.Project.Maps[index]=map;canvas.Map=scene.Map=map;
   });
   SelectMode(pasted.Mode);refreshing=true;items.ClearSelected();canvas.Selection.Clear();
   foreach(int index in pasted.Selection){items.SetSelected(index,true);canvas.Selection.Add(index);}refreshing=false;
   if(pasted.Selection.Length>0)SelectItem(pasted.Selection[0]);SelectMultiple();canvas.Focus();canvas.Invalidate();scene.Invalidate();UpdateBanner();
   Status("Pasted "+pasted.Selection.Length+" "+pasted.Mode.ToLowerInvariant()+" at X "+position.X+", Y "+position.Y+". Internal tags use fresh values. Ctrl+Z undoes this paste; F5 checks native geometry and space.");
  }
 }
}
