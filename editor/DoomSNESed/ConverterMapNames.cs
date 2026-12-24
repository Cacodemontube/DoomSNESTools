using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed partial class ConverterForm {
        Action mapNamesRefresh;
        void AddMapNamesTab(){
            var tab=new TabPage("Map Names"){BackColor=Theme.Panel};tabs.TabPages.Add(tab);
            var grid=new DataGridView{Name="MapNamesGrid",Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Background,ForeColor=Color.Black};
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Slot",ReadOnly=true,FillWeight=35});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Base ROM name",ReadOnly=true});grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Automap name",MaxInputLength=MapNames.MaxLength});
            grid.Columns.Add(new DataGridViewTextBoxColumn{Name="SNES slot",ReadOnly=true,FillWeight=45,Visible=false});
            foreach(DataGridViewColumn column in grid.Columns)column.SortMode=DataGridViewColumnSortMode.NotSortable;
            var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48,Padding=new Padding(8)};
            var load=Theme.Button("Load from base ROM");var restore=Theme.Button("Restore original names");var clear=Theme.Button("Clear unchecked names");top.Controls.Add(load);top.Controls.Add(restore);top.Controls.Add(clear);var sourceNames=Theme.Button("PWAD source names...");top.Controls.Add(sourceNames);
            var status=new Label{Name="MapNamesStatus",Dock=DockStyle.Bottom,Height=80,Padding=new Padding(10),ForeColor=Theme.Mint};
            var sample=new NativeTextPreview{Name="MapNamePreview",Dock=DockStyle.Bottom,Height=52,BackColor=Color.Black,AccessibleName="Automap name in the native ROM font"};
            bool loading=false,clearUnused=false;string[] original=null,defaults=null;WadFile nameSource=null;Rom previewRom=null;Dictionary<string,string> sourceOverrides=null;TextBox editingName=null;var sourceCache=previewSource;
            Action redraw=delegate{Image old=sample.Image;sample.Image=null;try{if(previewRom!=null&&grid.CurrentCell!=null){int row=grid.CurrentCell.RowIndex;string name=grid.IsCurrentCellInEditMode&&grid.CurrentCell.ColumnIndex==2&&editingName!=null?editingName.Text:Convert.ToString(grid.Rows[row].Cells[2].Value);sample.Image=MapNames.Preview(previewRom,row,name,graphicChanges);}}finally{if(old!=null)old.Dispose();}sample.Invalidate();};
            EventHandler typing=delegate{if(loading)return;try{redraw();}catch(Exception ex){status.Text=ex.Message;}};
            Action update=delegate{
                if(loading||original==null||nameSource!=wad)return;
                string[] names=grid.Rows.Cast<DataGridViewRow>().Select(r=>Convert.ToString(r.Cells[2].Value)).ToArray();
                var draft=new TextReplacement{Id=MapNames.TextId,ClearUnusedMapNames=clearUnused,
                    MapNameOverrides=sourceOverrides==null?null:new Dictionary<string,string>(sourceOverrides),
                    Lines=names.Select((name,i)=>new CreditLine{Record=i,
                        Text=nameSource!=null&&(name==defaults[i]||sourceOverrides!=null&&sourceOverrides.ContainsKey(MapNames.Slot(i)))?original[i]:name}).ToList()};
                textDrafts[MapNames.TextId]=draft;
                try{
                    foreach(var name in names)MapNames.ValidateName(name);
                    draft.MapNameOverrides=MapNames.OverrideSnapshot(sourceOverrides);
                    var entered=MapNames.Values(draft);
                    var display=entered;
                    string note="";
                    if(nameSource!=null){
                        var selected=CampaignPlacement.Order(CampaignSources(),mapDestinations).Take(27).ToArray();
                        var positions=CampaignPlacement.Targets(selected,mapDestinations);
                        if(selected.Length>0)display=MapNames.CampaignNames(original,draft,selected,selected.Select(s=>positions[s]).ToArray(),nameSource.Titles,out note);
                    }
                    int limit=MapNames.Linked(previewRom.Bytes)!=null||nameSource!=null&&display.Sum(n=>n.Length+1)>MapNames.Capacity?
                        MapNames.LongCapacity:MapNames.Capacity;
                    int size=MapNames.EncodeTable(display,limit).Length;
                    redraw();textChanges.RemoveAll(t=>t.Id==MapNames.TextId);
                    if(clearUnused||sourceOverrides!=null&&sourceOverrides.Count>0||!entered.SequenceEqual(original))textChanges.Add(draft);
                    textErrors.Remove(MapNames.TextId);textDrafts.Remove(MapNames.TextId);status.ForeColor=Theme.Mint;
                    status.Text=size+" / "+limit+" shared name bytes. Up to 27 uppercase characters per name. "+
                        (nameSource==null?"The game displays the name without its slot prefix.":
                        "Names follow the source map. Arrange maps changes its SNES slot. Unchecked maps have no destination. ")+note;
                    AssetsChanged();
                }catch(Exception ex){
                    textErrors[MapNames.TextId]=ex.Message;status.ForeColor=Theme.ErrorText;status.Text=ex.Message;AssetsChanged();
                }
            };
            Action refresh=delegate{
                try{
                    Bin.Require(File.Exists(romPath.Text),"Choose a base ROM first.");
                    var rom=sourceCache.Get(romPath.Text,resources);previewRom=rom;original=MapNames.Read(rom.Bytes);
                    var staged=textDrafts.ContainsKey(MapNames.TextId)?textDrafts[MapNames.TextId]:textChanges.FirstOrDefault(t=>t.Id==MapNames.TextId);
                    clearUnused=staged!=null&&staged.ClearUnusedMapNames;
                    sourceOverrides=staged==null||staged.MapNameOverrides==null?null:new Dictionary<string,string>(staged.MapNameOverrides);
                    string[] names=staged==null?original:MapNames.Values(staged);
                    nameSource=wad;defaults=(string[])original.Clone();
                    var positions=CampaignPlacement.Targets(CampaignSources(),mapDestinations);
                    loading=true;grid.Rows.Clear();
                    grid.Columns[0].HeaderText=nameSource==null?"Slot":"PWAD";
                    grid.Columns[3].Visible=nameSource!=null;
                    for(int i=0;i<27;i++){
                        string marker=MapNames.Slot(i),name=names[i],custom;
                        int slot;
                        bool assigned=nameSource!=null&&positions.TryGetValue(marker,out slot)&&slot<27;
                        if(nameSource!=null&&nameSource.Levels.Contains(marker)){
                            defaults[i]=MapNames.DefaultTitle(marker,original,nameSource.Titles);
                            if(sourceOverrides!=null&&sourceOverrides.TryGetValue(marker,out custom))name=custom;
                            else if(name==original[i]||clearUnused&&assigned&&name.Length==0)name=defaults[i];
                        }
                        grid.Rows.Add(marker,original[i],name,assigned?MapNames.Slot(positions[marker]):"");
                    }
                    loading=false;update();
                }catch(Exception ex){loading=false;original=null;status.Text=ex.Message;}
            };
            load.Click+=delegate{sourceCache.Clear();refresh();};restore.Click+=delegate{clearUnused=false;sourceOverrides=null;textDrafts.Remove(MapNames.TextId);textChanges.RemoveAll(t=>t.Id==MapNames.TextId);textErrors.Remove(MapNames.TextId);refresh();};
            clear.Click+=delegate{if(original==null||wad==null){status.Text="Load a PWAD and choose its campaign levels before clearing unchecked names.";return;}var selected=CampaignSources();if(selected.Any(s=>MapNames.SourceSlot(s)<0&&(sourceOverrides==null||!sourceOverrides.ContainsKey(s)))){status.Text="These source levels do not match the E1..E3 name rows. Names were left unchanged; set their PWAD source-name overrides first.";return;}clearUnused=true;loading=true;for(int i=0;i<27;i++)if(!selected.Contains(MapNames.Slot(i)))grid.Rows[i].Cells[2].Value="";loading=false;update();};
            sourceNames.Click+=delegate{try{if(wad==null||previewRom==null){status.Text="Load a base ROM and PWAD first.";return;}grid.EndEdit();using(var dialog=new MapSourceNamesDialog(previewRom,wad.Levels,CampaignSources(),sourceOverrides,graphicChanges,wad.Titles)){if(dialog.ShowDialog(this)!=DialogResult.OK)return;sourceOverrides=dialog.Overrides;update();refresh();}}catch(Exception ex){status.Text=ex.Message;status.ForeColor=Theme.ErrorText;}};
            grid.CellEndEdit+=delegate(object sender,DataGridViewCellEventArgs args){
                if(!loading&&original!=null&&args.RowIndex>=0&&args.ColumnIndex==2&&nameSource!=null){
                    string key=MapNames.Slot(args.RowIndex);
                    if(nameSource.Levels.Contains(key)){
                        if(sourceOverrides==null)sourceOverrides=new Dictionary<string,string>();
                        string value=Convert.ToString(grid.Rows[args.RowIndex].Cells[2].Value);
                        if(value==defaults[args.RowIndex])sourceOverrides.Remove(key);
                        else sourceOverrides[key]=value;
                    }
                }
                update();
            };grid.SelectionChanged+=delegate{if(!loading&&original!=null&&grid.CurrentCell!=null)try{redraw();}catch(Exception ex){status.Text=ex.Message;}};
            tab.Enter+=delegate{refresh();};textFlushers.Add(delegate{if(original!=null){grid.EndEdit();update();}});
            grid.EditingControlShowing+=delegate(object sender,DataGridViewEditingControlShowingEventArgs e){if(editingName!=null)editingName.TextChanged-=typing;editingName=e.Control as TextBox;if(editingName!=null){editingName.CharacterCasing=grid.CurrentCell!=null&&grid.CurrentCell.ColumnIndex==2?CharacterCasing.Upper:CharacterCasing.Normal;if(grid.CurrentCell!=null&&grid.CurrentCell.ColumnIndex==2)editingName.TextChanged+=typing;}};
            romPath.TextChanged+=delegate{previewRom=null;Image old=sample.Image;sample.Image=null;if(old!=null)old.Dispose();};sample.Disposed+=delegate{if(sample.Image!=null){sample.Image.Dispose();sample.Image=null;}};
            mapNamesRefresh=refresh;
            tab.Controls.Add(grid);tab.Controls.Add(sample);tab.Controls.Add(status);tab.Controls.Add(top);
        }
    }
}
