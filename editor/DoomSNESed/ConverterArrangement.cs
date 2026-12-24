using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        readonly Button arrangeMaps=Theme.Button("Arrange maps...");
        readonly ListBox savedMaps=new ListBox();
        Dictionary<string,int> shownPositions=new Dictionary<string,int>();
        void AddArrangement(TableLayoutPanel left){
            var header=MapGrid("CampaignPlacement",2,1);MapCol(header,-100);MapCol(header,124);
            var prompt=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            SetActionStyle(mapAdvice);
            mapAdvice.Name="MapAdvice";mapAdvice.Margin=new Padding(0,0,6,2);
            mapAdvice.Click+=delegate{ShowMapAdvice();};
            mapAdvice.AccessibleDescription="Get a read-only recommendation for one map, checked maps or the whole PWAD. Compare both methods and sizes.";
            tips.SetToolTip(mapAdvice,mapAdvice.AccessibleDescription);
            prompt.Controls.Add(mapHint);prompt.Controls.Add(mapAdvice);
            header.Controls.Add(prompt);
            SetActionStyle(arrangeMaps);arrangeMaps.Name="ArrangeMaps";arrangeMaps.Margin=new Padding(0,0,0,2);
            arrangeMaps.Click+=delegate{ArrangeMaps();};
            tips.SetToolTip(arrangeMaps,"Keep each PWAD marker, swap maps, or move a map into an empty SNES slot.");
            header.Controls.Add(arrangeMaps);left.Controls.Add(header,0,1);
            levels.FormattingEnabled=true;
            levels.Format+=delegate(object sender,ListControlConvertEventArgs e){
                string marker=e.ListItem as string;
                if(marker==null||wad==null)return;
                int dest;string title;
                if(shownPositions.TryGetValue(marker,out dest)&&dest<27&&MapNames.SourceSlot(marker)!=dest)
                    e.Value=marker+"  ->  "+MapNames.Slot(dest);
                else if(wad.Titles.TryGetValue(marker,out title))e.Value=marker+"    "+title;
            };
            savedMaps.Name="SavedCampaignOrder";savedMaps.Dock=DockStyle.Fill;
            savedMaps.BackColor=Theme.Background;savedMaps.ForeColor=Theme.Text;
            savedMaps.BorderStyle=BorderStyle.None;savedMaps.IntegralHeight=false;
            savedMaps.Margin=new Padding(0,3,0,0);savedMaps.Visible=false;
            savedMaps.DoubleClick+=delegate{if(arrangeMaps.Enabled)ArrangeMaps();};
        }
        void RefreshArrangement(bool native,bool loaded,int count){
            bool saved=native&&toolsDocument.Native.Placement!=null;
            arrangeMaps.Enabled=!wadLoading&&fittingLevels==null&&(saved||loaded&&count>0&&count<=27);
            savedMaps.Visible=saved;
            if(saved){
                var p=toolsDocument.Native;
                var text=CampaignStorage.Playable(p).Select(m=>{
                    string name;
                    return MapNames.Slot(m.Slot)+(m.SourceMarker==MapNames.Slot(m.Slot)?"":"  <-  "+m.SourceMarker)+
                        (p.Placement.Titles!=null&&p.Placement.Titles.TryGetValue(m.SourceMarker,out name)?"    "+name:"");
                }).ToArray();
                if(!text.SequenceEqual(savedMaps.Items.Cast<string>())){
                    savedMaps.BeginUpdate();
                    try{savedMaps.Items.Clear();savedMaps.Items.AddRange(text.Cast<object>().ToArray());}
                    finally{savedMaps.EndUpdate();}
                }
            }else if(loaded){
                var positions=CampaignPlacement.Targets(CampaignSources(),mapDestinations);
                if(positions.Count!=shownPositions.Count||positions.Any(p=>!shownPositions.ContainsKey(p.Key)||shownPositions[p.Key]!=p.Value)){
                    shownPositions=positions;levels.Invalidate();
                }
            }
        }
        HashSet<string> SecretSources(string[] sources){
            if(NativeCampaign)return new HashSet<string>(CampaignStorage.Playable(toolsDocument.Native)
                .Where(CampaignRoute.HasBoth).Select(m=>m.SourceMarker));
            var result=new HashSet<string>();
            foreach(string marker in sources){
                var edited=levelEdits==null?null:levelEdits.Maps.FirstOrDefault(m=>m.SourceMarker==marker);
                if(edited!=null){if(CampaignRoute.HasBoth(edited))result.Add(marker);continue;}
                try{
                    byte[] lines=wad.Map(marker)["LINEDEFS"];bool normal=false,secret=false;
                    for(int i=0;i+14<=lines.Length;i+=14){
                        int action=Bin.U16(lines,i+6);
                        normal|=action==11||action==52;secret|=action==51;
                    }
                    if(normal&&secret)result.Add(marker);
                }catch(InvalidDataException){/* Leave validation to the map checker. */}
            }
            return result;
        }
        internal CampaignArrangeDialog NewArrangement(){
            string[] sources=CampaignSources();
            Bin.Require(sources.Length>0&&sources.Length<=27,"Select between 1 and 27 source maps to arrange their slots.");
            string focus=levels.SelectedItem as string;
            if(NativeCampaign&&savedMaps.SelectedIndex>=0&&savedMaps.SelectedIndex<sources.Length)focus=sources[savedMaps.SelectedIndex];
            var titles=NativeCampaign?toolsDocument.Native.Placement.Titles:wad.Titles;
            string[] original=File.Exists(romPath.Text)?MapNames.Read(previewSource.Get(romPath.Text,resources).Bytes):
                Enumerable.Range(0,27).Select(MapNames.Slot).ToArray();
            return new CampaignArrangeDialog(sources,mapDestinations,linearExits,original,titles,
                textChanges.LastOrDefault(t=>t.Id==MapNames.TextId),SecretSources(sources),focus){Icon=Icon};
        }
        void ArrangeMaps(){
            try{
                FlushText();
                using(var dialog=NewArrangement()){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    ApplyArrangement(dialog.Result,dialog.Linear);
                }
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"Arrange maps");}
        }
        internal void ApplyArrangement(Dictionary<string,int> targets,bool sequential){
            var placements=CampaignPlacement.Copy(targets);
            if(NativeCampaign){
                var p=toolsDocument.Native;
                var selected=p.Maps.FirstOrDefault(m=>m.Slot==toolsDocument.SelectedSlot);
                CampaignPlacement.Arrange(p,null,placements);
                p.Placement.LinearExits=sequential;
                toolsDocument.SelectedSlot=selected!=null&&p.CampaignSlots.Contains(selected.Slot)?selected.Slot:p.CampaignSlots[0];
            }else previousSettings=GetMapSettings();
            mapDestinations=placements;linearExits=sequential;
            campaign=null;play.Enabled=false;InvalidatePlan();
            if(mapNamesRefresh!=null)mapNamesRefresh();
            if(engineRefresh!=null)engineRefresh();
            planSummary="Map positions updated";
            RefreshMapPlan();
        }
    }
}
