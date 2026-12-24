using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        // Imports are keyed by source marker so they travel with a PWAD map.
        // Playback of unchanged music reads the destination's native song word.
        // In a reopened cartridge the native slot is also the assignment key.
        Rom musicBase;
        Dictionary<string,string> musicMarkers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        MusicScene[] musicScenes=MusicRoutes.RetailScenes;
        Action updateEngineMusic;
        string MusicKey(string slot){
            string key;
            return slot!=null&&musicMarkers.TryGetValue(slot,out key)?key:slot;
        }
        string SelectedMusicKey(){return MusicKey(musicMaps.SelectedItem as string);}
        string MusicLabel(string slot){
            string key=MusicKey(slot);
            if(slot==null||key==slot)return slot;
            return slot.StartsWith("Unused ") ? slot : slot+"   (from "+key+")";
        }
        string MusicDetails(string slot){
            if(slot==null)return "";
            if(slot.StartsWith("Unused "))return "This map is unchecked. Check it again to use the replacement or reset this row to remove it.";
            if(musicBase==null)return "Choose a Doom SNES ROM to preview or replace the score.";
            try{
                int entry=MusicTargets.Read(musicBase.Bytes,slot);
                string origin=MusicLabel(slot)+"   /   ROM bank "+(entry>>8)+"   /   Song "+(entry&255);
                return origin+"\r\n\r\nPlay the ROM score, edit its instruments, or import a replacement for this slot.";
            }catch(InvalidDataException ex){return ex.Message;}
        }
        IEnumerable<KeyValuePair<string,int>> MusicPositions(){
            if(!NativeCampaign&&CurrentWad){
                return CampaignPlacement.Targets(levels.CheckedItems.Cast<string>(),mapDestinations)
                    .Where(p=>p.Value>=0&&p.Value<27).OrderBy(p=>p.Value);
            }
            var project=NativeCampaign?toolsDocument.Native:musicBase==null?null:musicBase.Project;
            if(project==null)return Enumerable.Empty<KeyValuePair<string,int>>();
            return CampaignStorage.Playable(project).OrderBy(m=>m.Slot).Select(m=>
                new KeyValuePair<string,int>(string.IsNullOrEmpty(m.SourceMarker)?MapNames.Slot(m.Slot):m.SourceMarker,m.Slot));
        }
        void RefreshCampaignMusic(bool force=false){
            if(IsDisposed||Disposing||musicMaps.IsDisposed)return;
            var rows=new List<string>();
            var markers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var scenes=new List<MusicScene>();
            if(musicBase!=null){
                rows.Add(MusicTargets.Title);
                rows.Add(MusicTargets.Intermission);
                if(MusicTargets.Available(musicBase.Bytes,MusicTargets.CompanyLogo))rows.Add(MusicTargets.CompanyLogo);
            }
            try{
                foreach(var pair in MusicPositions()){
                    string slot=MapNames.Slot(pair.Value);
                    markers.Add(slot,pair.Key);
                    rows.Add(slot);
                    scenes.Add((MusicScene)pair.Value);
                }
            }catch(InvalidDataException){
                // Arrange maps reports conflicts. Do not bind a score to a
                // different position while a conflicting edit is in progress.
                return;
            }
            if(musicBase!=null){
                scenes.Add(MusicScene.Title);scenes.Add(MusicScene.Intermission);
                if(rows.Contains(MusicTargets.CompanyLogo))scenes.Add(MusicScene.CompanyLogo);
            }else if(scenes.Count==0)scenes.AddRange(MusicRoutes.RetailScenes);
            // Keep a way to undo a staged replacement after unchecking a map.
            if(audioChanges!=null&&audioChanges.Music!=null)
                foreach(var music in audioChanges.Music){
                    if(string.IsNullOrEmpty(music.Map)||MusicTargets.IsSpecial(music.Map)||markers.ContainsValue(music.Map))continue;
                    string orphan="Unused "+music.Map;
                    rows.Add(orphan);markers.Add(orphan,music.Map);
                }
            if(!force&&musicMaps.Items.Cast<string>().SequenceEqual(rows)&&
                markers.All(p=>MusicKey(p.Key)==p.Value)&&musicScenes.SequenceEqual(scenes))return;
            string selected=SelectedMusicKey();
            string keep=rows.FirstOrDefault(slot=>markers.ContainsKey(slot)?markers[slot]==selected:slot==selected);
            musicMaps.BeginUpdate();
            try{
                musicMaps.Items.Clear();
                musicMarkers=markers;
                musicMaps.Items.AddRange(rows.ToArray());
                if(rows.Count!=0)musicMaps.SelectedItem=keep??rows[0];
            }finally{musicMaps.EndUpdate();}
            if(!musicScenes.SequenceEqual(scenes)){
                musicScenes=scenes.ToArray();
                if(updateEngineMusic!=null)updateEngineMusic();
            }
        }
        void BindMusicTree(TreeView tree,TreeNode music){
            updateEngineMusic=delegate{
                var active=tree.SelectedNode;
                bool selected=active!=null&&active.Parent==music;
                bool expanded=music.IsExpanded;
                tree.BeginUpdate();
                try{
                    music.Nodes.Clear();
                    foreach(var scene in musicScenes)
                        music.Nodes.Add(new TreeNode(scene.ToString()){Tag=scene});
                    if(expanded)music.Expand();
                    if(selected)tree.SelectedNode=music.Nodes.Cast<TreeNode>().FirstOrDefault(n=>Equals(n.Tag,active.Tag))??music;
                }finally{tree.EndUpdate();}
            };
            updateEngineMusic();
        }
    }
}
