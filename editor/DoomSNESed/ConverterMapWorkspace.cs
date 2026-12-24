using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace DoomSNESed {
    // A row click changes the preview. Only a checkbox click or the space
    // bar changes the campaign, so reviewing a long list is safe.
    internal sealed class CampaignLevelList:CheckedListBox {
        protected override void WndProc(ref Message m){
            if(m.Msg==0x201||m.Msg==0x203){
                int pos=m.LParam.ToInt32();
                int x=(short)(pos&65535),y=(short)(pos>>16);
                if(x>Math.Max(18,ItemHeight)){
                    int index=IndexFromPoint(x,y);
                    if(index>=0){Focus();SelectedIndex=index;return;}
                }
            }
            base.WndProc(ref m);
        }
    }

    public sealed partial class ConverterForm {
        Dictionary<string,int> mapDestinations;
        bool linearExits;
        string[] CampaignSources(){
            if(NativeCampaign&&toolsDocument.Native.Placement!=null)
                return CampaignStorage.Playable(toolsDocument.Native).Select(m=>m.SourceMarker).ToArray();
            return levels.CheckedItems.Cast<string>().ToArray();
        }
        sealed class MapSettings {
            internal string[] Levels;
            internal bool Substitutions,Expanded;
            internal ConversionOptions Options;
        }
        readonly ConversionMapPreview fitPreview=new ConversionMapPreview();
        readonly ThemedProgressBar fitProgress=new ThemedProgressBar();
        readonly Label mapCount=new Label(),mapHint=new Label(),fitState=new Label(),fitHelp=new Label();
        readonly Button episodes=Theme.Button("Episode...");
        ContextMenuStrip episodeMenu;
        readonly Button openManual=Theme.Button("Manual settings"),undoFit=Theme.Button("Undo optimization"),
            compareFit=Theme.Button("Show original"),fitDetails=Theme.Button("View report"),
            resetFit=Theme.Button("Keep layout"),largeFit=Theme.Button("Fit large maps"),
            runFit=Theme.Button("Use recommendations"),undoManual=Theme.Button("Undo");
        readonly Button auto=Theme.Button("Simple optimization"),enhancedFit=Theme.Button("Enhanced optimization"),
            mapAdvice=Theme.Button("Map advice..."),chooseMapInput=Theme.Button("Choose PWAD...");
        readonly Label simpleHint=new Label(),enhancedHint=new Label();

        // Both costs are visible before clicking. Use the same theme buttons
        // as the rest of the app, with independent captions for narrow windows.
        Control CreateOptimizationActions(){
            var actions=MapGrid("PlanActions",3,2);
            MapCol(actions,-50);MapCol(actions,-50);MapCol(actions,162);
            MapRow(actions,44);MapRow(actions,0);
            auto.Name="OptimizeSimple";enhancedFit.Name="OptimizeEnhanced";
            openManual.Name="ManualMapSettings";undoFit.Name="UndoMapOptimization";
            SetActionStyle(auto,true);SetActionStyle(enhancedFit,true);
            SetActionStyle(openManual);SetActionStyle(undoFit);
            openManual.Margin=new Padding(0,0,0,3);undoFit.Margin=new Padding(0,3,0,0);
            auto.Click+=async delegate{await OptimizeMaps(false,method:MapFitMethod.Simple);};
            enhancedFit.Click+=async delegate{await OptimizeMaps(false,method:MapFitMethod.Enhanced);};
            MapLabel(simpleHint,"SimpleOptimizationHint");MapLabel(enhancedHint,"EnhancedOptimizationHint");
            foreach(var hint in new[]{simpleHint,enhancedHint}){
                hint.TextAlign=ContentAlignment.MiddleCenter;
                hint.ForeColor=Theme.Text;
                hint.Margin=new Padding(0,0,8,0);
            }
            auto.AccessibleName="Simple optimization";
            enhancedFit.AccessibleName="Enhanced optimization";
            auto.AccessibleDescription="Fits the checked maps with all four optional ROM fixes off. Busy views can glitch or crash. Existing ROM changes and Engine settings still apply.";
            enhancedFit.AccessibleDescription="Fits the checked maps and patches rendering in the output ROM. Protects drawing memory, redraws crowded views and extends distant wall scaling where needed. Can slow down. Enemy sight stays unchanged.";
            tips.SetToolTip(auto,auto.AccessibleDescription);
            tips.SetToolTip(simpleHint,auto.AccessibleDescription);
            tips.SetToolTip(enhancedFit,enhancedFit.AccessibleDescription);
            tips.SetToolTip(enhancedHint,enhancedFit.AccessibleDescription);
            actions.Controls.Add(auto,0,0);actions.Controls.Add(enhancedFit,1,0);
            actions.Controls.Add(simpleHint,0,1);actions.Controls.Add(enhancedHint,1,1);
            actions.Controls.Add(openManual,2,0);actions.Controls.Add(undoFit,2,1);
            Action resize=delegate{
                bool narrow=actions.Width<680;
                actions.ColumnStyles[2].Width=narrow?132:162;
                actions.RowStyles[0].Height=actions.Height<84?36:44;
                if(fittingLevels==null)SetModeButtonNames();
                simpleHint.Text=narrow?"Keeps rendering code.\nCan glitch or crash.":
                    "Keeps the Doom FX rendering code.\nBusy views can glitch or crash.";
                enhancedHint.Text=narrow?"Adds ROM drawing fixes.\nMay slow busy views.":
                    "Patches ROM rendering to reduce crashes.\nBusy views may slow down.";
                undoFit.Text=narrow?"Undo":"Undo optimization";
            };
            actions.SizeChanged+=delegate{resize();};resize();
            return actions;
        }
        void SetModeButtonNames(){
            int width=auto.Parent.Width;
            int available=(width-(width<680?132:162))/2-22;
            bool shortNames=TextRenderer.MeasureText("Enhanced optimization",enhancedFit.Font).Width>available;
            auto.Text=shortNames?"Simple fit":"Simple optimization";
            enhancedFit.Text=shortNames?"Enhanced fit":"Enhanced optimization";
        }
        void RefreshOptimizationActions(bool native,bool loaded,bool noRom,int count){
            SetModeButtonNames();
            auto.AccessibleName="Simple optimization";
            tips.SetToolTip(auto,auto.AccessibleDescription);
            bool canOptimize=!wadLoading&&!native;
            auto.Enabled=enhancedFit.Enabled=canOptimize&&!noRom&&loaded&&count>0;
            mapAdvice.Visible=loaded;
            mapHint.Visible=!loaded;
            mapAdvice.Enabled=canOptimize&&loaded&&!noRom&&levels.Items.Count>0;
            chooseMapInput.Visible=canOptimize&&(noRom||!loaded);
            chooseMapInput.Text=noRom?"Choose ROM...":"Choose PWAD...";
            chooseMapInput.Enabled=canOptimize;
            runFit.Enabled=canOptimize;
            runFit.Text=manualFixes.Checked?"Fit with my fixes":"Use recommendations";
            tips.SetToolTip(runFit,manualFixes.Checked?
                "Fit checked maps with the fixes selected under ROM fixes. Other manual map settings can change. Use Analyze selection to check all settings as they are.":
                "Fit checked maps and select only the ROM fixes recommended for them. Can include compact enemy sight. Review the report before building.");
        }

        Button romBrowse,pwadBrowse;
        Control mapChoices,mapFiles,bottomActions;
        TabPage mapsPage,manualPage;
        MapSettings previousSettings;
        ConversionRecommendation lastPlan;
        string planSummary,planProblem,planWarning;
        bool applyingMapPlan,selectionRefresh;
        CancellationTokenSource fittingLevels;

        static void SetActionStyle(Button button,bool primary=false){
            button.AutoSize=false;button.Dock=DockStyle.Fill;
            button.Padding=Padding.Empty;button.Margin=new Padding(0,0,8,0);
            if(primary){
                ((WorkspaceButton)button).Emphasized=true;
                button.Font=new Font("Segoe UI",11.5f,FontStyle.Bold);
            }
        }
        static TableLayoutPanel MapGrid(string name,int columns,int rows){
            var grid=new TableLayoutPanel{Name=name,Dock=DockStyle.Fill,ColumnCount=columns,RowCount=rows,
                Margin=Padding.Empty,Padding=Padding.Empty,BackColor=Theme.Panel,ForeColor=Theme.Text};
            if(rows==1)MapRow(grid,0);
            return grid;
        }
        static void MapRow(TableLayoutPanel panel,int size){
            panel.RowStyles.Add(size>0?new RowStyle(SizeType.Absolute,size):new RowStyle(SizeType.Percent,100));
        }
        static void MapCol(TableLayoutPanel panel,int size){
            panel.ColumnStyles.Add(size>0?new ColumnStyle(SizeType.Absolute,size):new ColumnStyle(SizeType.Percent,-size));
        }
        static void MapLabel(Label label,string name,bool bold=false){
            label.Name=name;label.Dock=DockStyle.Fill;label.Margin=Padding.Empty;label.AutoEllipsis=true;
            label.UseMnemonic=false;label.TextAlign=ContentAlignment.MiddleLeft;
            label.ForeColor=bold?Theme.Text:Theme.Muted;label.BackColor=Theme.Panel;
            if(bold)label.Font=new Font("Segoe UI",10.5f,FontStyle.Bold);
        }

        // Keep the map, size choice and action buttons together on a
        // smaller display. Larger windows retain the full workspace title.
        void AdaptConverterLayout(TableLayoutPanel layout,TableLayoutPanel paths,FlowLayoutPanel bottom){
            bool changing=false;
            bool? lastShort=null,lastNarrow=null;
            Action fit=delegate{
                if(changing||IsDisposed||Disposing)return;
                bool small=ClientSize.Height<812,narrow=ClientSize.Width<1180;
                if(lastShort==small&&lastNarrow==narrow)return;
                changing=true;
                try{
                    layout.SuspendLayout();
                    paths.SuspendLayout();
                    bottom.SuspendLayout();
                    lastShort=small;lastNarrow=narrow;
                    layout.RowStyles[0].Height=small?80:100;
                    layout.RowStyles[3].Height=small?47:60;
                    var top=layout.GetControlFromPosition(0,0) as TableLayoutPanel;
                    if(top!=null)top.GetControlFromPosition(0,1).Margin=small?Padding.Empty:new Padding(3);
                    paths.Padding=small?new Padding(12,1,12,1):new Padding(12);
                    paths.Margin=small?Padding.Empty:new Padding(3);
                    foreach(var button in new[]{romBrowse,pwadBrowse}){
                        button.AutoSize=!small;
                        button.Margin=small?new Padding(4,2,4,2):new Padding(4);
                        button.Height=small?30:34;
                    }
                    foreach(TabPage page in tabs.TabPages)foreach(Control item in page.Controls)
                        if(item is WorkspaceHeading)item.Height=small?30:56;
                    bottom.Padding=small||narrow?new Padding(2):new Padding(8);
                    foreach(Button button in bottom.Controls.OfType<Button>()){
                        button.AutoSize=!(small||narrow);
                        button.Margin=small||narrow?new Padding(2):new Padding(4);
                        button.Padding=narrow?new Padding(2,0,2,0):new Padding(12,0,12,0);
                        if(!button.AutoSize){
                            string text=button==editLevels?"Edit levels (22)":button.Text;
                            button.Width=TextRenderer.MeasureText(text,button.Font).Width+(narrow?16:31);
                            button.Height=small?33:34;
                        }
                    }
                }finally{
                    bottom.ResumeLayout(true);paths.ResumeLayout(true);layout.ResumeLayout(true);changing=false;
                }
            };
            ClientSizeChanged+=delegate{fit();};
            Shown+=delegate{lastShort=null;fit();};
            fit();
        }

        TabPage CreateMapsPage(){
            var page=mapsPage=new TabPage("Maps"){BackColor=Theme.Panel,ForeColor=Theme.Text};
            var scroll=new Panel{Name="CampaignScroll",Dock=DockStyle.Fill,AutoScroll=true,BackColor=Theme.Panel};
            page.Controls.Add(scroll);
            var body=MapGrid("CampaignWorkspace",2,2);
            body.Dock=DockStyle.None;body.Padding=new Padding(15,10,14,9);
            MapCol(body,266);MapCol(body,-100);MapRow(body,0);MapRow(body,50);
            scroll.Controls.Add(body);
            bool sizing=false;
            Action layout=delegate{
                if(sizing||!scroll.Visible||!scroll.IsHandleCreated)return;
                sizing=true;
                try{
                    bool canFit=scroll.Width>=720&&scroll.Height>=352;
                    if(scroll.AutoScroll==canFit)scroll.AutoScroll=!canFit;
                    body.Dock=canFit?DockStyle.Fill:DockStyle.None;
                    int h=Math.Max(352,scroll.ClientSize.Height);
                    bool compact=h<425;
                    body.Padding=compact?new Padding(13,5,12,5):new Padding(15,10,14,9);
                    body.RowStyles[1].Height=compact?43:50;
                    int width=scroll.ClientSize.Width;
                    if(h>scroll.ClientSize.Height&&!scroll.VerticalScroll.Visible)width-=SystemInformation.VerticalScrollBarWidth;
                    if(!canFit)body.Size=new Size(Math.Max(720,width),h);
                }finally{sizing=false;}
            };
            scroll.SizeChanged+=delegate{layout();};
            scroll.VisibleChanged+=delegate{layout();};scroll.HandleCreated+=delegate{layout();};
            var left=MapGrid("CampaignSelection",1,5);
            left.Margin=new Padding(0,0,18,0);MapCol(left,-100);
            MapRow(left,35);MapRow(left,36);MapRow(left,0);MapRow(left,41);MapRow(left,94);
            MapLabel(mapCount,"CampaignCount",true);MapLabel(mapHint,"CampaignHint");
            var range=MapGrid("CampaignEpisodes",2,1);MapCol(range,-100);MapCol(range,106);
            range.Controls.Add(mapCount);
            SetActionStyle(episodes);episodes.Name="SelectEpisode";episodes.Margin=new Padding(0,0,0,3);
            episodes.Click+=delegate{ShowEpisodes();};
            episodes.Disposed+=delegate{if(episodeMenu!=null)episodeMenu.Dispose();};
            tips.SetToolTip(episodes,"Select just one episode, add another, or remove one from the checked maps.");
            range.Controls.Add(episodes);left.Controls.Add(range,0,0);
            AddArrangement(left);
            levels.Name="CampaignLevels";levels.CheckOnClick=true;levels.IntegralHeight=false;
            levels.Dock=DockStyle.Fill;levels.BackColor=Theme.Background;levels.ForeColor=Theme.Text;
            levels.BorderStyle=BorderStyle.None;levels.Margin=new Padding(0,3,0,0);
            levels.AccessibleName="Source maps in PWAD order";
            tips.SetToolTip(levels,"Select a name to preview the map. Click its checkbox or press Space to include it.");
            var lists=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,3,0,0),BackColor=Theme.Panel};
            lists.Controls.Add(levels);lists.Controls.Add(savedMaps);left.Controls.Add(lists,0,2);
            var choices=MapGrid("CampaignRange",3,1);mapChoices=choices;
            choices.Padding=new Padding(0,8,0,0);MapCol(choices,-26);MapCol(choices,-29);MapCol(choices,-45);
            foreach(string text in new[]{"All","None","First only"}){
                string choice=text;
                var button=Theme.Button(text);SetActionStyle(button);
                button.Name="SelectMaps"+choice.Replace(" ","");
                if(choice=="First only")button.Margin=Padding.Empty;
                button.Click+=delegate{
                    SelectMapBatch(i=>choice=="All"||choice=="First only"&&i==0,choice=="First only"?0:-1);
                };
                choices.Controls.Add(button);
            }
            left.Controls.Add(choices,0,3);left.Controls.Add(SizePicker(),0,4);body.Controls.Add(left,0,0);
            var right=MapGrid("CampaignPlan",1,4);MapCol(right,-100);
            MapRow(right,90);MapRow(right,32);MapRow(right,36);MapRow(right,0);
            right.SizeChanged+=delegate{
                bool small=right.Height<370;
                right.RowStyles[0].Height=small?76:90;
                right.RowStyles[1].Height=small?26:32;
                right.RowStyles[2].Height=small?26:36;
            };
            right.Controls.Add(CreateOptimizationActions(),0,0);
            MapLabel(fitState,"OptimizationStatus",true);MapLabel(fitHelp,"OptimizationExplanation");
            fitHelp.TextAlign=ContentAlignment.TopLeft;
            var statusActions=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            reviewFixes.Name="ReviewRomFixes";reviewFixes.Dock=DockStyle.Right;
            reviewFixes.AutoSize=false;reviewFixes.Width=124;reviewFixes.Padding=Padding.Empty;
            statusActions.Padding=new Padding(0,3,0,0);
            statusActions.SizeChanged+=delegate{reviewFixes.Width=statusActions.Width<680?132:162;};
            reviewFixes.Click+=delegate{ReviewFixes();};
            tips.SetToolTip(reviewFixes,"Review the optional drawing and enemy sight changes before building the ROM.");
            chooseMapInput.Name="ChooseMapInput";chooseMapInput.Dock=DockStyle.Right;
            chooseMapInput.AutoSize=false;chooseMapInput.Width=136;chooseMapInput.Padding=Padding.Empty;
            chooseMapInput.Click+=delegate{(string.IsNullOrWhiteSpace(romPath.Text)?romBrowse:pwadBrowse).PerformClick();};
            statusActions.Controls.Add(fitState);statusActions.Controls.Add(reviewFixes);statusActions.Controls.Add(chooseMapInput);
            right.Controls.Add(statusActions,0,1);
            var detail=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            detail.Controls.Add(fitHelp);fitProgress.Dock=DockStyle.Top;fitProgress.Visible=false;
            fitProgress.Name="OptimizationProgress";detail.Controls.Add(fitProgress);
            right.Controls.Add(detail,0,2);
            fitPreview.Dock=DockStyle.Fill;fitPreview.Margin=Padding.Empty;
            CreateMapReview(right);body.Controls.Add(right,1,0);
            var footer=MapGrid("CampaignFiles",2,1);footer.Padding=new Padding(0,12,0,0);
            MapCol(footer,-51);MapCol(footer,-49);
            var projects=MapGrid("MapProjectActions",3,1);mapFiles=projects;
            MapCol(projects,-38);MapCol(projects,-31);MapCol(projects,-31);
            var baseMaps=Theme.Button("Use base levels");baseMaps.Name="UseBaseLevels";
            var save=Theme.Button("Save setup...");var load=Theme.Button("Open setup...");
            foreach(Button button in new[]{baseMaps,load,save}){
                SetActionStyle(button);projects.Controls.Add(button);
            }
            tips.SetToolTip(baseMaps,"Remove the PWAD input. Keep the base campaign and edit the ROM's assets.");
            baseMaps.Click+=async delegate{
                if(NativeCampaign)return;
                wadPath.Clear();await LoadWadAsync();
                report.Text="Base ROM levels selected. Music, graphics, engine and sound edits remain available.";
            };
            save.Click+=delegate{SaveSetup();};load.Click+=delegate{OpenSetup();};
            var views=MapGrid("CampaignReviewActions",3,1);
            MapCol(views,-37);MapCol(views,-31);MapCol(views,-32);views.Padding=new Padding(8,0,0,0);
            SetActionStyle(compareFit);SetActionStyle(fitDetails);fitDetails.Margin=Padding.Empty;
            compareFit.Name="CompareMap";fitDetails.Name="MapReport";
            SetActionStyle(viewRisks);viewRisks.Name="ViewRisks";
            viewRisks.Click+=async delegate{await ShowViewRisks();};
            tips.SetToolTip(viewRisks,"Optimize maps first, then inspect camera angles, review floor pressure and compare layout options.");
            views.Controls.Add(compareFit);views.Controls.Add(viewRisks);views.Controls.Add(fitDetails);
            footer.Controls.Add(projects,0,0);footer.Controls.Add(views,1,0);
            body.Controls.Add(footer,0,1);body.SetColumnSpan(footer,2);
            openManual.Click+=delegate{tabs.SelectedTab=manualPage;};
            undoFit.Click+=delegate{UndoMapSettings();};
            compareFit.Click+=delegate{if(comparison!=null){DismissComparison();return;}fitPreview.Compare();UpdateCompare();};
            fitDetails.Click+=delegate{ShowReport();};
            tips.SetToolTip(openManual,"Choose a preset or adjust geometry, compatibility, gameplay and ROM space individually.");
            tips.SetToolTip(undoFit,"Restore the options and checked maps from before the last optimization or preset.");
            BindMapInputs();
            RefreshMapPlan();
            return page;
        }
        // Apply the whole group before refreshing the plan. WinForms raises
        // ItemCheck while CheckedItems still contains the previous state.
        void SelectMapBatch(Func<int,bool> include,int focus){
            if(fittingLevels!=null||wadLoading||!levels.Enabled||!CurrentWad||NativeCampaign)return;
            applyingMapPlan=true;
            levels.BeginUpdate();
            try{
                for(int i=0;i<levels.Items.Count;i++)levels.SetItemChecked(i,include(i));
                if(focus>=0&&focus<levels.Items.Count)levels.SelectedIndex=focus;
            }finally{levels.EndUpdate();applyingMapPlan=false;}
            campaign=null;play.Enabled=false;InvalidatePlan();
        }
        void SelectEpisode(string prefix,bool add,bool remove){
            int focus=levels.Items.Cast<string>().ToList().FindIndex(s=>s.StartsWith(prefix,StringComparison.Ordinal));
            if(focus<0)return;
            SelectMapBatch(i=>((string)levels.Items[i]).StartsWith(prefix,StringComparison.Ordinal)?
                !remove:(add||remove)&&levels.GetItemChecked(i),remove?-1:focus);
        }
        ContextMenuStrip EpisodeChoices(){
            var menu=new ContextMenuStrip{ShowImageMargin=false};
            var add=new ToolStripMenuItem("Add to selection");
            var remove=new ToolStripMenuItem("Remove from selection");
            foreach(var group in levels.Items.Cast<string>().GroupBy(s=>s.Substring(0,2)).OrderBy(g=>g.Key)){
                string prefix=group.Key;
                string label="Episode "+prefix.Substring(1)+"   ("+group.Count()+(group.Count()==1?" map)":" maps)");
                menu.Items.Add("Only "+label,null,delegate{SelectEpisode(prefix,false,false);});
                add.DropDownItems.Add(label,null,delegate{SelectEpisode(prefix,true,false);});
                remove.DropDownItems.Add(label,null,delegate{SelectEpisode(prefix,false,true);});
            }
            if(menu.Items.Count>1){menu.Items.Add(new ToolStripSeparator());menu.Items.Add(add);menu.Items.Add(remove);}
            else{add.Dispose();remove.Dispose();}
            return menu;
        }
        void ShowEpisodes(){
            if(Disposing||IsDisposed||episodes.IsDisposed||!CurrentWad||NativeCampaign||fittingLevels!=null||wadLoading)return;
            if(episodeMenu!=null&&episodeMenu.Visible)return;
            // WinForms still needs the window handle after Closed, including
            // when a click elsewhere dismisses a submenu. Keep the menu with
            // its button and replace it only when a new PWAD list is opened.
            if(episodeMenu==null||!ReferenceEquals(episodeMenu.Tag,wad.Levels)){
                if(episodeMenu!=null)episodeMenu.Dispose();
                episodeMenu=EpisodeChoices();
                episodeMenu.Tag=wad.Levels;
            }
            episodeMenu.Show(episodes,0,episodes.Height);
        }
        bool NativeCampaign {get{return toolsDocument!=null&&toolsDocument.Native!=null;}}
        bool CurrentWad {
            get{
                if(wad==null||string.IsNullOrWhiteSpace(wadPath.Text))return false;
                try{return string.Equals(wad.PathName,Path.GetFullPath(wadPath.Text),StringComparison.OrdinalIgnoreCase);}
                catch(ArgumentException){return false;}
                catch(NotSupportedException){return false;}
                catch(PathTooLongException){return false;}
            }
        }
        void BindMapInputs(){
            tabs.Selecting+=delegate(object sender,TabControlCancelEventArgs e){
                if(fittingLevels!=null&&e.TabPage!=mapsPage)e.Cancel=true;
            };
            tabs.SelectedIndexChanged+=delegate{if(tabs.SelectedTab==mapsPage||tabs.SelectedTab==manualPage)RefreshMapPlan();};
            romPath.TextChanged+=delegate{ResetMapPlan();};
            wadPath.TextChanged+=delegate{
                // A recommendation belongs to the PWAD which was scanned.
                // Saving/reopening a native project must not clear its choices.
                if(!manualFixes.Checked)ShowFixes(new ConversionOptions());
                ResetMapPlan();
            };
            levels.SelectedIndexChanged+=delegate{if(!applyingMapPlan)RefreshMapPlan();};
            levels.SizeChanged+=delegate{
                if(!levels.IsHandleCreated||levels.SelectedIndex<0||levels.Height<=0)return;
                int visible=Math.Max(1,levels.ClientSize.Height/Math.Max(1,levels.ItemHeight));
                if(levels.SelectedIndex>=levels.TopIndex+visible)levels.TopIndex=levels.SelectedIndex-visible+1;
            };
            levels.ItemCheck+=delegate{
                if(applyingMapPlan||selectionRefresh||wadLoading||!IsHandleCreated)return;
                selectionRefresh=true;
                BeginInvoke(new Action(delegate{
                    selectionRefresh=false;
                    if(!IsDisposed&&!applyingMapPlan&&fittingLevels==null)InvalidatePlan();
                }));
            };
            foreach(CheckBox c in new[]{merge,weld,collapse,reject,tags,bestFit,closest,decorations,fitOversized,lossy})
                c.CheckedChanged+=delegate{if(!applyingMapPlan)InvalidatePlan();};
            maximizeMaps.CheckedChanged+=delegate{
                if(applyingMapPlan||wadLoading)return;
                int restored=allowExpanded.Checked?0:RestoreSizeSelection();
                compactLayouts=null;InvalidatePlan();
                if(restored>0){
                    planSummary="Restored "+restored+" maps. Choose an optimization method.";
                    RefreshMapPlan();
                }
            };
            allowExpanded.CheckedChanged+=delegate{
                if(applyingMapPlan||wadLoading)return;
                // Switching up after accepting the 2 MiB proposal should
                // reconsider only maps the tool itself left out. A manual
                // tick or untick invalidates the plan before this can run.
                int restored=allowExpanded.Checked?RestoreSizeSelection():0;
                compactLayouts=null;compactExpandedGrids=false;
                InvalidatePlan();
                if(restored>0){
                    planSummary="Restored "+restored+" maps for 4 MiB. Optimize again.";
                    RefreshMapPlan();
                }
            };
            lighting.SelectedIndexChanged+=delegate{if(!applyingMapPlan)InvalidatePlan();};
            fitScope.SelectedIndexChanged+=delegate{if(!applyingMapPlan)InvalidatePlan();};
            monsters.SelectedIndexChanged+=delegate{if(!applyingMapPlan)InvalidatePlan();};
        }
        int RestoreSizeSelection(){
            if(lastPlan==null||selectionRefresh||NativeCampaign||!CurrentWad||fittingLevels!=null||
                !new System.Collections.Generic.HashSet<string>(levels.CheckedItems.Cast<string>()).SetEquals(lastPlan.Levels))return 0;
            var missing=lastPlan.Reviews.Where(p=>p.StorageLimited&&p.Result==null).Select(p=>p.Name).ToArray();
            if(missing.Length==0)return 0;
            int restored=0;
            applyingMapPlan=true;levels.BeginUpdate();
            try{
                foreach(var name in missing){
                    int i=levels.Items.IndexOf(name);
                    if(i>=0&&!levels.GetItemChecked(i)){levels.SetItemChecked(i,true);restored++;}
                }
            }finally{levels.EndUpdate();applyingMapPlan=false;}
            return restored;
        }
        bool compactExpandedGrids;
        void ResetMapPlan(){
            previousSettings=null;
            InvalidatePlan();
        }
        void InvalidatePlan(){
            planProblem=null;planSummary=null;planWarning=null;lastPlan=null;comparison=null;
            if(storageMeter.Summary!=null){storageMeter.Summary=null;storageMeter.Invalidate();}
            RefreshMapPlan();
        }
        void UpdateCompare(){
            compareFit.Enabled=fitPreview.CanCompare&&fittingLevels==null;
            compareFit.Text=fitPreview.Comparing?"Show SNES layout":"Show original";
        }
        void RefreshMapPlan(){
            if(mapsPage==null||IsDisposed||Disposing||applyingMapPlan||fittingLevels!=null)return;
            bool native=NativeCampaign,loaded=CurrentWad&&!native;
            int total=loaded?levels.Items.Count:0,count=loaded?levels.CheckedItems.Count:0;
            episodes.Visible=loaded&&total!=0;
            episodes.Enabled=loaded&&!wadLoading;
            RefreshArrangement(native,loaded,count);
            if(!wadLoading)RefreshCampaignMusic();
            mapCount.Text=loaded?count+" of "+total+" selected":native?"Shared campaign":"Campaign";
            mapHint.Text=loaded?Path.GetFileName(wad.PathName):native?"Saved maps":"Optional PWAD";
            tips.SetToolTip(mapHint,loaded?wad.PathName:"The PWAD is optional when using base levels.");
            mapChoices.Enabled=loaded&&!wadLoading;levels.Visible=loaded;
            reviewFixes.Visible=(loaded||native)&&comparison==null;
            reviewFixes.Enabled=!wadLoading&&fittingLevels==null;
            string current=loaded?(levels.SelectedItem as string??levels.CheckedItems.Cast<string>().FirstOrDefault()??
                levels.Items.Cast<string>().FirstOrDefault()):null;
            var advice=lastPlan==null?null:lastPlan.Reviews.FirstOrDefault(r=>r.Name==current);
            bool noRom=string.IsNullOrWhiteSpace(romPath.Text);
            RefreshOptimizationActions(native,loaded,noRom,count);
            undoFit.Enabled=undoManual.Enabled=previousSettings!=null&&!native&&!wadLoading;
            resetFit.Enabled=largeFit.Enabled=!native&&!wadLoading;
            fitDetails.Enabled=!wadLoading&&!string.IsNullOrWhiteSpace(report.Text);
            viewRisks.Enabled=false;
            if(RefreshComparison(current,loaded&&!noRom&&!wadLoading&&count>0))return;
            viewRisks.Enabled=!wadLoading&&((advice!=null&&advice.Result!=null)||(native&&savedMaps.Items.Count>0));
            string state,help;
            if(wadLoading){state="Reading the PWAD";help="Loading level names and audio targets...";}
            else if(planProblem!=null){state="Check the selection";help=planProblem;fitDetails.Enabled=true;}
            else if(native){state="Editing saved levels   /   "+PwadFixPolicy.Method(SelectedFixes());help="Use ROM fixes to change rendering and keep your saved layout.";}
            else if(noRom){state="Choose a Doom SNES ROM to begin";help="Start with a clean 1995 USA ROM. Build ROM saves a new file.";}
            else if(!loaded){
                state=string.IsNullOrWhiteSpace(wadPath.Text)?"Using base levels":"Check the PWAD path";
                help=string.IsNullOrWhiteSpace(wadPath.Text)?"Add a Doom 1 PWAD to import maps, or continue with assets and engine settings.":"Choose a valid PWAD with classic E1M1-style maps.";
            }else if(lastPlan!=null){
                state=planSummary;
                help=planWarning??(advice==null?"This map was left unchecked. Select a recommended map to compare layouts.":
                     advice.Issue!=null?advice.Name+" was excluded. "+advice.Issue:
                     advice.Name+"   /   "+(advice.ViewSurvey!=null&&advice.ViewSurvey.Highest(3)>PwadVisibility.SegmentLimit?
                         "Check doors   /   "+advice.ViewSurvey.Highest(2)+" open, "+advice.ViewSurvey.Highest(3)+" stress   /   ":
                          advice.ViewSurvey!=null&&advice.ViewSurvey.Peak>=PwadViewSurvey.Watch?
                         "View risks ~"+advice.ViewSurvey.Peak+"/40 ("+(advice.ViewSurvey.Detailed?"detailed":"quick")+")   /   ":"")+
                         advice.Changes()+".");
            }else if(count==0){state="Choose the maps to check";help="Tick a box or choose All. Select a map name to preview it.";}
            else{
                state=planSummary??("Current settings   /   "+PwadFixPolicy.Method(SelectedFixes())+"   /   "+(count==1?"1 map":count+" maps"));
                help="Try Map advice for a recommendation. Engine settings and existing changes still apply.";
            }
            fitState.Text=state;fitHelp.Text=help;
            if(lastPlan!=null&&advice!=null&&advice.Result!=null&&planProblem==null&&planWarning==null&&
                TextRenderer.MeasureText(help,fitHelp.Font).Width>fitHelp.Width){
                bool changed=advice.RemovedEnemies>0||advice.RemovedFixed>0||advice.GeometryChanged;
                fitHelp.Text=advice.Name+"   /   "+(advice.ViewSurvey==null?"":
                    "Floors ~"+advice.ViewSurvey.Peak+"/40   /   Doors ~"+advice.ViewSurvey.Highest(2)+"/168   /   ")+
                    (changed?"Review layout and objects.":"See report for changes.");
            }
            tips.SetToolTip(fitHelp,help);tips.SetToolTip(fitState,state);
            string empty=native?"Your saved maps are in use. Choose Arrange maps to change their positions or Edit levels to change their layout.":
                "With no PWAD, you can still change music, graphics, sounds and engine options.\n\nTo convert maps, choose a PWAD, check the levels you want and choose Simple or Enhanced optimization. Review the changes, then use Build ROM.";
            fitPreview.Bind(loaded?wad:null,current,advice,empty);
            UpdateCompare();
        }

        MapSettings GetMapSettings(){
            return new MapSettings{Options=Options(),Expanded=allowExpanded.Checked,Substitutions=lossy.Checked,
                Levels=levels.CheckedItems.Cast<string>().ToArray()};
        }
        void ApplyMapSettings(MapSettings settings){
            var o=settings.Options;
            applyingMapPlan=true;
            levels.BeginUpdate();
            try{
                mapDestinations=CampaignPlacement.Copy(o.MapDestinations);linearExits=o.LinearExits;reduceViewStrips=o.ReduceViewStrips;compactLayouts=o.CompactLayouts;compactExpandedGrids=o.CompactExpandedGrids;
                merge.Checked=o.MergeSectors;weld.Checked=o.WeldVertices;collapse.Checked=o.CollapseWalls;
                tags.Checked=o.CompactTags;bestFit.Checked=o.BestFit;closest.Checked=o.ClosestActions;
                reject.Checked=o.RejectDisconnected;ShowFixes(o);maximizeMaps.Checked=!o.PreferMapDetail;decorations.Checked=o.RemoveDecorations;fitOversized.Checked=o.FitOversized;fitScope.SelectedIndex=(int)o.FitScope;
                lossy.Checked=settings.Substitutions;allowExpanded.Checked=settings.Expanded;
                lighting.SelectedIndex=Array.IndexOf(new[]{0,8,16,32,64},o.LightingStep);
                monsters.SelectedIndex=Array.IndexOf(new[]{0,16,32,48,64,80},o.MonsterLimit);
                for(int i=0;i<levels.Items.Count;i++)levels.SetItemChecked(i,settings.Levels.Contains((string)levels.Items[i]));
            }finally{levels.EndUpdate();applyingMapPlan=false;}
            campaign=null;play.Enabled=false;InvalidatePlan();
        }
        void UndoMapSettings(){
            if(previousSettings==null||fittingLevels!=null||NativeCampaign)return;
            var snapshot=previousSettings;
            previousSettings=null;
            ApplyMapSettings(snapshot);
            planSummary="Previous settings and map selection restored";
            RefreshMapPlan();
        }
        void ApplyMapPreset(bool fit){
            if(fittingLevels!=null||NativeCampaign)return;
            previousSettings=GetMapSettings();
            ApplyMapSettings(new MapSettings{Options=new ConversionOptions{FitOversized=fit,RomFixes=SelectedFixes(),KeepRomFixes=manualFixes.Checked,LinearExits=linearExits,MapDestinations=CampaignPlacement.Copy(mapDestinations)},
                Expanded=previousSettings.Expanded,Substitutions=fit,Levels=previousSettings.Levels});
            planSummary=fit?"Fit large maps preset applied":"Keep layout preset applied";
            RefreshMapPlan();
        }
        void AddMapPresets(TabPage page){
            manualPage=page;
            var preset=MapGrid("OptimizationPresets",5,1);
            preset.Dock=DockStyle.Top;preset.Height=65;preset.Padding=new Padding(14,11,6,11);
            MapCol(preset,-27);MapCol(preset,-21);MapCol(preset,-22);MapCol(preset,-12);MapCol(preset,-18);
            var view=Theme.Button("Back to maps");
            foreach(var button in new[]{runFit,resetFit,largeFit,undoManual,view}){
                SetActionStyle(button,button==runFit);preset.Controls.Add(button);
            }
            runFit.Name="OptimizeFromSettings";resetFit.Name="PreserveMapLayout";largeFit.Name="PresetFitLargeMaps";
            runFit.Click+=async delegate{await AutoConfigure();};
            resetFit.Click+=delegate{ApplyMapPreset(false);};
            largeFit.Click+=delegate{ApplyMapPreset(true);};
            undoManual.Click+=delegate{UndoMapSettings();};
            view.Click+=delegate{tabs.SelectedTab=mapsPage;};
            tips.SetToolTip(resetFit,"Reset to lossless cleanup. Disable reported substitutions and automatic population or layout reductions.");
            tips.SetToolTip(largeFit,"Allow substitutions and fit oversized maps if needed. Keep the current selection and ROM size policy.");
            tips.SetToolTip(undoManual,"Restore the previous preset or optimization and selection.");
            page.Controls.Add(preset);
        }
    }
}
