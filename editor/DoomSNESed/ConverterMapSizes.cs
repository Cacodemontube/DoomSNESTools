using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        // A comparison is an in-memory dry run, including the user's assets
        // and engine edits. It never writes files or changes the selection.
        sealed class MapTrial {
            internal bool Expanded;
            internal ConversionRecommendation Plan;
            internal StorageSummary Budget;
            internal string Failure,Warning,BossChanges;
            internal MapFitMethod Method;
            internal bool AtRisk,Guarded,Redraw,LongWalls,Modified,HighDetail;
            internal string Label {get{return PwadFixPolicy.Method(Plan.Options.RomFixes)+"   /   "+Size;}}
            internal void CheckDrawing(Rom game,byte[] image){
                var high=RendererAllocation.Find(image);
                HighDetail=high!=null&&high.Enabled;
                Modified=game.IsModified;
                BossChanges=PwadBoss.Changes(game.Bytes,image);
                LongWalls=PwadProjection.Address(image)!=0;
                Guarded=HighDetail?high.VisibilityGuard:
                    PwadViewSafety.Installed(image)&&PwadVisibility.Installed(image)&&PwadStripGuard.Installed(image);
                Redraw=HighDetail?high.RedrawViews:PwadViewPasses.Installed(image);
                AtRisk=!Guarded&&Plan.Reviews.Any(m=>m.Result!=null&&PwadFixPolicy.Crowded(m.ViewSurvey,HighDetail));
                if(Plan.Options.Has(PwadRomFixes.DrawingLimits)&&!Guarded||
                    Plan.Options.Has(PwadRomFixes.Redraw)&&!Redraw)
                    Warning="Some drawing fixes could not be installed. Check the report before building.";
                else if(Budget.ProjectionWarning!=null)
                    Warning="Check distant walls. See the report for the scale table limit.";
                else if(game.IsModified)
                    Warning="This ROM is already modified. Simple keeps existing changes. Use a clean base for original drawing.";
            }
            internal bool Ready { get {return Failure==null&&Plan.Levels.Count>0&&Budget!=null&&
                Budget.OutputBytes==(Expanded?0x400000:0x200000);} }
            internal string Size { get {return Expanded?"4 MiB":"2 MiB";} }
            internal string Counts(){
                var maps=Plan.Reviews.Where(p=>p.Result!=null).Select(p=>p.Result).ToArray();
                return maps.Sum(p=>p.Sectors.Count).ToString("N0")+" sectors   /   "+
                    maps.Sum(p=>p.Walls.Count).ToString("N0")+" walls   /   "+
                    maps.Sum(p=>p.Things.Count).ToString("N0")+" objects";
            }
            internal bool RetainsMoreThan(MapTrial previous){
                return Plan.Reviews.Zip(previous.Plan.Reviews,(a,b)=>a.Result!=null&&b.Result!=null&&
                    (a.Result.Sectors.Count>b.Result.Sectors.Count||a.Result.Walls.Count>b.Result.Walls.Count||
                     a.Result.Things.Count>b.Result.Things.Count)).Any(value=>value);
            }
            internal string Summary(){
                if(!Ready)return Failure??"No compatible level in this selection.";
                return Plan.Levels.Count+" of "+Plan.Reviews.Count+" maps fit. "+Counts()+". "+
                    Budget.ReusableFree.ToString("N0")+" bytes reusable, subject to bank limits.";
            }
        }

        sealed class MapComparison {
            internal MapSettings Before;
            internal MapTrial Two,Four;
            internal string[] Differences(){
                if(!Two.Ready||!Four.Ready)return new string[0];
                return Two.Plan.Reviews.Zip(Four.Plan.Reviews,(l,r)=>{
                    if(l.Result==null||r.Result==null)return l.Result==r.Result?null:l.Name+
                        (r.Result!=null?" is included only at 4 MiB.":" is included only at 2 MiB.");
                    int sectors=r.Result.Sectors.Count-l.Result.Sectors.Count;
                    int walls=r.Result.Walls.Count-l.Result.Walls.Count;
                    int items=r.Result.Things.Count-l.Result.Things.Count;
                    if(sectors==0&&walls==0&&items==0)return null;
                    return l.Name+" at 4 MiB   "+sectors.ToString("+0;-0;0")+" sectors, "+
                        walls.ToString("+0;-0;0")+" walls, "+items.ToString("+0;-0;0")+" objects.";
                }).Where(s=>s!=null).ToArray();
            }
            internal string Report(){
                return "ROM SIZE COMPARISON\r\n"+
                    "2 MiB   "+Two.Summary()+"\r\n4 MiB   "+Four.Summary()+"\r\n"+
                    string.Join("\r\n",Differences())+"\r\nOn a clean USA base, both sizes can use up to 27 positions when the data fits. Both have the same object and geometry limits per map.\r\n"+
                    GameIntegration.MesenPreviewNotice+"\r\n2 MiB   /   STANDARD\r\n"+Two.Plan.Report+
                    "\r\n\r\n4 MiB   /   SUPER FX\r\n"+Four.Plan.Report;
            }
        }
        sealed class SizeCard {
            internal Label Title=new Label(),Count=new Label(),Totals=new Label(),Selection=new Label(),Detail=new Label();
            internal Button Apply=Theme.Button("");
        }
        readonly SizeCard twoCard=new SizeCard(),fourCard=new SizeCard();
        readonly RadioButton sizeTwo=new RadioButton(),sizeFour=new RadioButton();
        readonly Button compareSizes=Theme.Button("Compare sizes");
        readonly Label sizeHelp=new Label();
        Control sizeOptions,comparisonView;
        MapComparison comparison;
        bool syncingSize;

        Control SizePicker(){
            var grid=MapGrid("CampaignSizePicker",2,3);
            MapCol(grid,-45);MapCol(grid,-55);
            MapRow(grid,32);MapRow(grid,29);MapRow(grid,25);
            grid.Padding=new Padding(0,8,0,0);
            var label=new Label();MapLabel(label,"OutputSize",true);label.Text="ROM size";
            SetActionStyle(compareSizes);compareSizes.Name="CompareRomSizes";compareSizes.Margin=Padding.Empty;
            grid.Controls.Add(label,0,0);grid.Controls.Add(compareSizes,1,0);
            foreach(var radio in new[]{sizeTwo,sizeFour}){
                bool four=radio==sizeFour;
                radio.Name=four?"FourMiB":"TwoMiB";radio.Text=four?"4 MiB":"2 MiB";
                radio.AccessibleName=radio.Text+(four?" expanded Super FX ROM":" original cartridge size");
                radio.Dock=DockStyle.Fill;radio.ForeColor=Theme.Text;radio.BackColor=Theme.Panel;
                radio.Margin=new Padding(0,2,0,0);
                radio.CheckedChanged+=delegate{if(radio.Checked&&!syncingSize)allowExpanded.Checked=four;};
                tips.SetToolTip(radio,four?
                    "Create a 4 MiB Super FX ROM. More room for maps and assets. "+GameIntegration.MesenPreviewNotice:
                    "Create a standard 2 MiB ROM. The converter will report what does not fit.");
                grid.Controls.Add(radio,four?1:0,1);
            }
            MapLabel(sizeHelp,"OutputSizeHint");
            grid.Controls.Add(sizeHelp,0,2);grid.SetColumnSpan(sizeHelp,2);
            allowExpanded.CheckedChanged+=delegate{SyncSizePicker();};
            compareSizes.Click+=async delegate{
                if(comparison!=null){DismissComparison();return;}
                await OptimizeMaps(true);
            };
            tips.SetToolTip(compareSizes,"Compare both sizes with the current ROM fixes. Choose a plan to apply it or go back to keep your settings.");
            SyncSizePicker();
            return sizeOptions=grid;
        }
        void SyncSizePicker(){
            syncingSize=true;
            try{
                sizeTwo.Checked=!allowExpanded.Checked;sizeFour.Checked=allowExpanded.Checked;
                sizeHelp.Text=allowExpanded.Checked?"Super FX   /   Mesen recommended":"Standard cartridge size";
                tips.SetToolTip(sizeHelp,allowExpanded.Checked?GameIntegration.MesenPreviewNotice:
                    "Choose 4 MiB for extra storage in a compatible emulator. Level RAM limits stay the same.");
            }finally{syncingSize=false;}
        }
        Control CreateSizeCard(SizeCard card,bool four){
            string key=four?"Four":"Two";
            var panel=MapGrid(key+"MiBPlan",1,6);
            panel.Margin=new Padding(four?4:0,0,four?0:4,0);
            panel.Padding=new Padding(10,6,10,9);
            panel.BackColor=Theme.Background;
            MapCol(panel,-100);
            MapRow(panel,23);MapRow(panel,23);MapRow(panel,39);MapRow(panel,22);MapRow(panel,0);MapRow(panel,35);
            int i=0;
            foreach(var label in new[]{card.Title,card.Count,card.Totals,card.Selection,card.Detail}){
                MapLabel(label,key+"MiBInfo"+i,i==0||i==1);
                label.BackColor=Theme.Background;
                if(i==2||i==4)label.TextAlign=ContentAlignment.TopLeft;
                if(i==3)label.ForeColor=Theme.Text;
                panel.Controls.Add(label,0,i++);
            }
            card.Title.Text=four?"4 MiB   /   Super FX":"2 MiB   /   Standard";
            card.Apply.Name="Use"+key+"MiB";card.Apply.Text=four?"Use 4 MiB":"Use 2 MiB";
            SetActionStyle(card.Apply);card.Apply.Margin=new Padding(0,3,0,0);
            panel.Controls.Add(card.Apply,0,5);
            card.Apply.Click+=delegate{
                var pair=comparison;
                if(pair==null||fittingLevels!=null)return;
                MapTrial plan=four?pair.Four:pair.Two;
                if(plan.Ready)AcceptPlan(plan,pair.Before);
            };
            return panel;
        }
        void CreateMapReview(TableLayoutPanel parent){
            var surface=new Panel{Name="CampaignReview",Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Theme.Panel};
            var choices=MapGrid("CampaignComparison",2,1);MapCol(choices,-50);MapCol(choices,-50);
            choices.Controls.Add(CreateSizeCard(twoCard,false),0,0);
            choices.Controls.Add(CreateSizeCard(fourCard,true),1,0);
            comparisonView=choices;comparisonView.Visible=false;
            surface.Controls.Add(fitPreview);surface.Controls.Add(choices);parent.Controls.Add(surface,0,3);
        }
        void ShowSize(SizeCard card,MapTrial trial,string current){
            int count=trial.Plan.Levels.Count,skip=trial.Plan.Reviews.Count-count;
            bool warning=trial.Ready&&(trial.Warning!=null||trial.AtRisk);
            card.Count.Text=!trial.Ready?"Does not fit":count+" of "+trial.Plan.Reviews.Count+" maps fit"+(warning?" *":"");
            card.Count.ForeColor=trial.Ready?Theme.Accent:Theme.Text;
            var omitted=trial.Plan.Reviews.Where(p=>p.Result==null).Select(p=>p.Name).ToArray();
            card.Totals.Text=trial.Ready?trial.Counts().Replace(" walls   /   "," walls\n")+"   /   "+
                (trial.Budget.ReusableFree/1024.0).ToString("N0")+" KiB free":ShortReason(trial.Failure??"No maps could be converted. Open the report for the reasons.");
            var level=trial.Plan.Reviews.FirstOrDefault(p=>p.Name==current);
            card.Selection.Text=skip==0?"All selected maps included":"Left out   "+string.Join(", ",omitted);
            if(!trial.Ready)card.Selection.Text="Review the conversion report";
            string note=warning?(trial.AtRisk?"* Crash risk. ":"* Check report. "):"";
            if(level!=null&&level.Result!=null){
                var m=level.Result;
                note+=level.Name+"   /   "+m.Sectors.Count+" sectors, "+m.Walls.Count+" walls, "+m.Things.Count+" objects.";
            }else if(level!=null)note+=level.Name+"   /   "+ShortReason(level.Issue);
            else note+="Select a checked map to see its results.";
            card.Detail.Text=note;
            if(level!=null&&level.Result!=null&&card.Detail.Height<card.Detail.Font.Height*2+3){
                card.Detail.Text=level.Name+"   /   "+(warning?(trial.AtRisk?"* Crash risk":"* Check report"):
                    level.Result.Sectors.Count+" sectors, "+level.Result.Walls.Count+" walls");
            }
            card.Apply.Text="Use "+trial.Size+(skip>0&&trial.Ready?"  ("+count+(count==1?" map)":" maps)"):"");
            card.Apply.Enabled=trial.Ready;
            foreach(var label in new[]{card.Selection,card.Totals,card.Detail})tips.SetToolTip(label,label==card.Detail?note:label.Text);
            tips.SetToolTip(card.Apply,trial.Summary());
        }
        void DismissComparison(){
            comparison=null;
            comparisonView.Visible=false;fitPreview.Visible=true;
            RefreshMapPlan();
        }
        bool RefreshComparison(string current,bool ready){
            bool comparing=comparison!=null;
            compareSizes.Text="Compare sizes";
            compareSizes.Enabled=!comparing&&ready;
            fitPreview.Visible=!comparing;comparisonView.Visible=comparing;
            if(!comparing)return false;
            ShowSize(twoCard,comparison.Two,current);
            ShowSize(fourCard,comparison.Four,current);
            var changes=comparison.Differences();
            string selected=changes.FirstOrDefault(t=>t.StartsWith(current+" "));
            string highlight=selected??changes.FirstOrDefault();
            fitState.Text=highlight==null?"Compare ROM sizes   /   "+comparison.Before.Levels.Length+" selected":highlight+
                (changes.Length>1?"   /   "+(changes.Length-1)+" more in report":"");
            string two=PwadFixPolicy.Method(comparison.Two.Plan.Options.RomFixes);
            string four=PwadFixPolicy.Method(comparison.Four.Plan.Options.RomFixes);
            fitHelp.Text=(two==four?two+" optimization":"2 MiB "+two+" / 4 MiB "+four)+
                (comparison.Two.AtRisk||comparison.Four.AtRisk?"   /   Busy views can crash. Try Enhanced optimization.":
                "   /   Choose a size or go back to keep your settings.");
            tips.SetToolTip(fitHelp,fitHelp.Text);tips.SetToolTip(fitState,fitState.Text);
            compareFit.Text="Back to map";compareFit.Enabled=true;fitDetails.Enabled=true;
            return true;
        }
    }
}
