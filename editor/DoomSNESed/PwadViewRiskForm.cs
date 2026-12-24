using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoomSNESed {
    internal sealed class PwadViewRiskForm:Form {
        sealed class Result {
            public readonly Map Map;
            public readonly PwadViewSurvey.Scanner Scanner;
            public readonly PwadViewSurvey Survey;
            public Result(Map map,CancellationToken cancel,Action<int> progress,int budget){
                Map=map;Scanner=new PwadViewSurvey.Scanner(map,360,budget);
                Survey=Scanner.Scan(true,cancel,progress);
            }
        }

        readonly Map source;
        readonly string marker,protection;
        readonly bool editable,reduced,highDetail;
        readonly int budget,savedMode;
        readonly Action<int> setDrawing;
        int projectDrawing;
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly ThemedProgressBar progress=new ThemedProgressBar();
        readonly ViewRiskMap canvas=new ViewRiskMap();
        readonly Label summary=Note("Checking standing viewpoints..."),engine=Note(""),detail=Note(""),
            location=Note(""),guidance=Note(""),comparison=Note(""),legend=Note(""),feedback=Note("");
        readonly ListBox views=new ListBox();
        readonly ComboBox metric=new ComboBox(),policy=new ComboBox();
        int Metric {get{return Math.Max(0,metric.SelectedIndex);}}
        internal int ReductionMode {get{return policy.SelectedIndex+1;}}
        readonly Button visit=Theme.Button("Go to view in 3D");
        bool Walls {get{return metric.SelectedIndex==1;}}
        internal PwadViewPoint Camera {get{return eye;}}
        internal PwadViewSurvey FullSurvey {get{return original==null||display==null?null:original.Survey;}}
        readonly TrackBar angle=new TrackBar();
        readonly Button toggle=Theme.Button("Preview change"),apply=Theme.Button("Apply"),close=Theme.Button("Close"),
            zoom=Theme.Button("Zoom in"),worst=Theme.Button("Worst angle"),openings=Theme.Button("Openings...");
        readonly Font strong;
        Result original,alternative,display;
        int strips;
        PwadViewPoint eye;
        bool updating,released;
        internal bool RequestReduction {get;private set;}
        internal Task Ready {get;private set;}

        internal static Label Note(string message){
            return new Label{Text=message,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Theme.Text,Margin=Padding.Empty,UseMnemonic=false};
        }
        internal static TableLayoutPanel Stack(params int[] sizes){
            var grid=new TableLayoutPanel{RowCount=sizes.Length,ColumnCount=1,Margin=Padding.Empty,Dock=DockStyle.Fill};
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int n in sizes)grid.RowStyles.Add(new RowStyle(n<0?SizeType.Percent:SizeType.Absolute,Math.Abs(n)));
            return grid;
        }
        internal static TableLayoutPanel Row(params int[] sizes){
            var grid=new TableLayoutPanel{RowCount=1,ColumnCount=sizes.Length,Margin=Padding.Empty,Dock=DockStyle.Fill};
            grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(int n in sizes)grid.ColumnStyles.Add(new ColumnStyle(n<0?SizeType.Percent:SizeType.Absolute,Math.Abs(n)));
            return grid;
        }
        public PwadViewRiskForm(Map map,string name,string report,bool canEdit,bool enabled,bool openInEditor=false,int saved=1,int renderBudget=NativeBuildInfo.RenderCapacity,
                int drawing=-1,Action<int> changeDrawing=null,bool highDetail=true){
            this.highDetail=canvas.HighDetail=highDetail;
            setDrawing=changeDrawing;projectDrawing=drawing;
            budget=renderBudget;savedMode=Math.Max(1,saved);
            source=map;marker=name;protection=report;editable=canEdit;reduced=enabled;
            Text=name+"  |  View risks";Name="ViewRiskDialog";
            Font=SystemFonts.MessageBoxFont;strong=new Font(Font,FontStyle.Bold);
            BackColor=Theme.Panel;ForeColor=Theme.Text;StartPosition=FormStartPosition.CenterParent;
            MinimizeBox=false;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.Dpi;
            MinimumSize=new Size(904,622);ClientSize=new Size(1064,688);
            var main=Stack(27,39,-100,55,43);main.Padding=new Padding(17,10,17,14);
            Controls.Add(main);
            summary.Font=strong;main.Controls.Add(summary,0,0);
            progress.Dock=DockStyle.Fill;progress.Margin=new Padding(0,7,0,7);
            var state=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            state.Controls.Add(progress);state.Controls.Add(engine);
            main.Controls.Add(state,0,1);
            var body=Row(-100,352);
            main.Controls.Add(body,0,2);
            var left=Stack(-100,25,25);
            body.Controls.Add(left,0,0);
            left.Controls.Add(canvas,0,0);
            left.Controls.Add(legend,0,1);
            feedback.Text="Click a pin or an open spot. Right-click to aim. The wedge shows one drawing strip.";
            left.Controls.Add(feedback,0,2);
            var right=Stack(32,-100,28,22,43,38,86);
            right.Padding=new Padding(16,0,0,0);body.Controls.Add(right,1,0);
            metric.Dock=DockStyle.Fill;metric.DropDownStyle=ComboBoxStyle.DropDownList;
            metric.Items.AddRange(new object[]{"Floors and ceilings   /   original limit 40",highDetail?"Wall load   /   high detail splits above 340":"Wall load   /   standard budget 680",
                "Open doors   /   168 visible segments","All openings   /   stress test"});
            metric.Name="ViewMetric";metric.AccessibleName="Estimate to inspect";
            metric.SelectedIndex=0;metric.Enabled=false;metric.Margin=Padding.Empty;
            metric.SelectedIndexChanged+=delegate{if(display!=null)ShowLayout(display);};
            right.Controls.Add(metric,0,0);
            views.Name="RiskViews";views.Dock=DockStyle.Fill;views.DrawMode=DrawMode.OwnerDrawFixed;
            views.IntegralHeight=false;views.BorderStyle=BorderStyle.None;views.Margin=Padding.Empty;
            views.ItemHeight=Math.Max(26,Font.Height+7);
            views.BackColor=Theme.Background;views.ForeColor=Theme.Text;
            views.DrawItem+=DrawView;
            views.SelectedIndexChanged+=delegate{if(!updating&&views.SelectedIndex>=0)FocusPin(views.SelectedIndex);};
            right.Controls.Add(views,0,1);
            detail.Font=strong;right.Controls.Add(detail,0,2);
            right.Controls.Add(location,0,3);
            angle.Name="ViewAngle";angle.AccessibleName="Direction in degrees from east";
            angle.Minimum=0;angle.Maximum=359;angle.TickFrequency=45;
            angle.LargeChange=15;angle.AutoSize=false;angle.Dock=DockStyle.Fill;
            angle.ValueChanged+=delegate{if(!updating)AimAt(angle.Value);};
            right.Controls.Add(angle,0,4);
            var buttons=Row(-36,-28,-36);buttons.Controls.Add(worst);buttons.Controls.Add(zoom);buttons.Controls.Add(openings);
            openings.Name="PreviewOpenings";openings.Enabled=false;
            openings.Click+=delegate{
                if(display==null||eye==null||display.Survey.SceneError!=null)return;
                using(var preview=new PwadOpeningPreview(display.Map,display.Scanner,eye,marker,Metric==3){Icon=Icon}){
                    if(preview.ShowDialog(this)==DialogResult.OK){
                        var next=preview.Camera;
                        Inspect(next.X,next.Y,next.Angle);
                    }
                }
            };
            right.Controls.Add(buttons,0,5);
            right.Controls.Add(guidance,0,6);
            main.Controls.Add(comparison,0,3);
            var actions=Row(-100,180,185,118);
            visit.Name="VisitView";visit.Visible=openInEditor;visit.Enabled=false;
            visit.Click+=delegate{if(eye!=null)DialogResult=DialogResult.OK;};
            policy.Name="ViewAdjustment";policy.AccessibleName="Map adjustment to compare";
            policy.DropDownStyle=ComboBoxStyle.DropDownList;policy.Dock=DockStyle.Fill;
            policy.Margin=new Padding(0,10,12,4);policy.Visible=editable&&!reduced;policy.Enabled=false;
            if(setDrawing==null){
                policy.Items.AddRange(PwadViewTrim.Choices);policy.SelectedIndex=savedMode-1;
                policy.SelectedIndexChanged+=delegate{if(policy.Enabled&&original!=null)Ready=Compare();};
            }else{
                policy.Visible=true;policy.Name="ProjectDrawing";policy.AccessibleName="Drawing fixes for this PWAD project";
                policy.Items.AddRange(new object[]{"Original drawing","Protect drawing memory","Protect and redraw crowded views"});
                if(projectDrawing==3)policy.Items.Add("Legacy floor storage only");
                policy.SelectedIndex=projectDrawing;
                policy.SelectedIndexChanged+=delegate{if(policy.Enabled)DrawingState(false);};
            }
            actions.Controls.Add(policy,0,0);actions.Controls.Add(toggle,1,0);
            actions.Controls.Add(openInEditor?visit:apply,2,0);actions.Controls.Add(close,3,0);
            main.Controls.Add(actions,0,4);
            foreach(var button in new[]{toggle,apply,close,zoom,worst,visit,openings}){
                button.Dock=DockStyle.Fill;button.AutoSize=false;button.Padding=Padding.Empty;
                button.Margin=new Padding(2,2,2,2);
            }
            close.DialogResult=DialogResult.Cancel;CancelButton=close;
            toggle.Name="PreviewStrips";apply.Name="ApplyStrips";zoom.Name="RiskZoom";
            toggle.Visible=apply.Visible=false;
            angle.Enabled=worst.Enabled=zoom.Enabled=visit.Enabled=false;
            canvas.Pick=FocusPin;canvas.Inspect=Inspect;canvas.Aim=AimAt;
            worst.Click+=delegate{if(eye!=null)Inspect(eye.X,eye.Y);};
            zoom.Click+=delegate{canvas.Zoomed=!canvas.Zoomed;zoom.Text=canvas.Zoomed?"Zoom out":"Zoom in";};
            if(setDrawing==null)toggle.Click+=delegate{ShowLayout(display==original?alternative:original);};
            else{
                toggle.Name="ApplyProjectDrawing";
                toggle.Click+=delegate{
                    if(policy.SelectedIndex<0||policy.SelectedIndex==projectDrawing)return;
                    setDrawing(policy.SelectedIndex);projectDrawing=policy.SelectedIndex;
                    DrawingState(true);
                };
            }
            apply.Click+=delegate{
                RequestReduction=!reduced;
                DialogResult=DialogResult.OK;
            };
            Shown+=delegate{Ready=Check();};
            ThemePreferences.Style(this);
        }
        protected override void Dispose(bool disposing){
            if(disposing&&!released){
                released=true;
                stop.Cancel();stop.Dispose();strong.Dispose();
                if(visit.Parent==null)visit.Dispose();
                if(apply.Parent==null)apply.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override void OnFormClosed(FormClosedEventArgs e){
            stop.Cancel();base.OnFormClosed(e);
        }
        async Task Check(){
            CancellationToken cancel=stop.Token;
            try{
                int last=-1;
                IProgress<int> pulse=new Progress<int>(value=>{
                    if(cancel.IsCancellationRequested||IsDisposed||display!=null)return;
                    progress.Value=value;
                });
                Bin.Require(source.Vertices.Count>0&&source.Walls.Count>0&&source.Sectors.Count>0,
                    "Draw or load a map with floors and walls first.");
                Action<int> update=value=>{if(value!=last){last=value;pulse.Report(value);}};
                // Closing the modal can immediately return the original map to
                // the editor. Scan only a snapshot, including during cancellation.
                var snapshot=PwadGeometryFit.Copy(source);
                await Task.Run(delegate{
                    var alt=editable&&!reduced?PwadViewTrim.Preview(snapshot,savedMode,out strips):null;
                    original=new Result(snapshot,cancel,v=>update(alt==null?v:v/2),budget);
                    cancel.ThrowIfCancellationRequested();
                    if(alt!=null)alternative=new Result(alt,cancel,v=>update(50+v/2),budget);
                },cancel);
                if(cancel.IsCancellationRequested||IsDisposed)return;
                progress.Visible=false;
                engine.Text=ShortReport();
                if(original.Survey.SceneError!=null){
                    while(metric.Items.Count>2)metric.Items.RemoveAt(2);
                    engine.Text="Door scan unavailable. "+original.Survey.SceneError;
                }
                if(original.Survey.Highlight>=2&&original.Survey.Highest(3)>PwadVisibility.SegmentLimit)
                    metric.SelectedIndex=original.Survey.Highlight;
                apply.Text=reduced?"Restore layout":"Apply to "+marker;
                policy.Enabled=metric.Enabled=true;
                UpdateComparison();
                ShowLayout(original);
            }catch(OperationCanceledException){}
            catch(Exception ex){
                if(!cancel.IsCancellationRequested&&!IsDisposed){
                    summary.Text="Unable to inspect this layout";
                    comparison.Text=ex.Message;
                    if(!progress.IsDisposed)progress.Visible=false;
                }
            }
        }
        string ShortReport(){
            if(!string.IsNullOrEmpty(protection)&&protection.Contains("drawing fixes are off"))
                return "Drawing fixes are off. Crowded views can freeze. Try Enhanced optimization or select Optimization > ROM fixes.";
            if(!string.IsNullOrEmpty(protection)&&
                (protection.Contains("WARNING")||protection.Contains("not detected")||protection.Contains("Rebuild from")))
                return "Check the build report. Some renderer protections are missing. Rebuild from the base ROM before testing complex views.";
            return "Red marks a crowded view in one pass. Optimization > ROM fixes can redraw smaller sections. Even then, 168 segments or 63 occupied sectors in a section can hide walls or sprites. Test moving doors and lifts.";
        }
        async Task Compare(){
            var cancel=stop.Token;
            int mode=ReductionMode;
            policy.Enabled=apply.Enabled=toggle.Enabled=false;
            alternative=null;ShowLayout(original);
            comparison.Text="Checking "+PwadViewTrim.Choices[mode-1].ToLowerInvariant()+"...";
            progress.Value=0;progress.Visible=true;
            IProgress<int> pulse=new Progress<int>(value=>{
                if(!cancel.IsCancellationRequested&&!IsDisposed&&!policy.Enabled)progress.Value=value;
            });
            try{
                var candidate=await Task.Run(delegate{
                    var alt=PwadViewTrim.Preview(original.Map,mode,out strips);
                    return alt==null?null:new Result(alt,cancel,v=>pulse.Report(v),budget);
                },cancel);
                if(cancel.IsCancellationRequested||IsDisposed)return;
                if(candidate!=null&&candidate.Survey.SceneError!=null)
                    throw new System.IO.InvalidDataException(candidate.Survey.SceneError);
                alternative=candidate;
                UpdateComparison();
                ShowLayout(alternative??original);
            }catch(OperationCanceledException){}
            catch(Exception ex){
                if(!cancel.IsCancellationRequested&&!IsDisposed){
                    comparison.Text="Unable to preview this adjustment. "+ex.Message;
                    toggle.Visible=apply.Visible=false;
                }
            }finally{
                if(!cancel.IsCancellationRequested&&!IsDisposed){
                    progress.Visible=false;policy.Enabled=toggle.Enabled=true;
                }
            }
        }
        void DrawingState(bool applied){
            toggle.Text="Apply to project";toggle.Visible=true;
            toggle.Enabled=policy.SelectedIndex!=projectDrawing;
            var survey=original.Survey;
            string state=projectDrawing==0?"Original drawing. Optional drawing limits and redraws are off.":
                projectDrawing==1?"Drawing limits on. Redraws off. Overloaded views can have gaps.":
                projectDrawing==2?"Drawing limits and redraws on. Extra passes can slow down crowded views.":
                "Legacy floor storage. The new drawing limits and redraws are off.";
            engine.Text="Project   /   "+state+(survey.SceneError==null?"":" Door scan unavailable.");
            string recommendation=PwadFixPolicy.Crowded(survey,highDetail)?
                "Recommended for this map   /   Protect and redraw crowded views.":
                "Review other maps before changing the drawing settings for the whole campaign.";
            comparison.Text=(applied?"Applied to the project. Save the project and build a new ROM.":recommendation)+
                "\r\nThe choice below affects all maps. It leaves geometry and gameplay settings unchanged.";
        }
        void UpdateComparison(){
            if(setDrawing!=null){DrawingState(false);return;}
            toggle.Visible=alternative!=null;
            apply.Visible=editable&&(alternative!=null||reduced);
            if(alternative!=null){
                var a=original.Survey;var b=alternative.Survey;
                comparison.Text="Preview   /   "+strips+" changes     Floors "+a.Peak+" \u2192 "+b.Peak+
                    "     Open doors "+a.Highest(2)+" \u2192 "+b.Highest(2)+"     Stress "+a.Highest(3)+" \u2192 "+b.Highest(3)+
                    "     Walls "+a.PeakWalls(highDetail)+" \u2192 "+b.PeakWalls(highDetail)+"\r\n"+
                    PwadViewTrim.Effect(ReductionMode)+" Apply rechecks the selection. Undo restores the previous settings.";
            }else if(editable&&reduced)comparison.Text=PwadViewTrim.Choices[savedMode-1]+
                " is enabled for "+marker+". Restore the layout to try another adjustment.";
            else comparison.Text=editable?"No eligible surfaces for this adjustment. Try another option below, or inspect openings and add cover in DoomSNESed.":
                "Read-only map review. Try open doors and the all-openings stress test. Go to a view in DoomSNESed to inspect the geometry.";
        }
        void ShowLayout(Result next){
            display=next;openings.Enabled=false;
            var survey=display.Survey;
            summary.Text=marker+(next==alternative?"   /   Preview":"   /   SNES layout")+"      "+
                survey.Positions.ToString("N0")+" places      Floors "+survey.Peak+"/40     Walls "+survey.PeakWalls(highDetail)+
                (survey.SceneError==null?"     Doors open "+survey.Highest(2)+"/168     Stress "+survey.Highest(3)+"/168":"");
            legend.Text=(Metric>=2?"Red   over 168      Amber   134\u2013168      Green   below 134":
                Walls?(highDetail?"Amber   over 340      Blue   272\u2013340      Green   below 272":
                    "Amber   over 680      Blue   544\u2013680      Green   below 544"):"Amber   over 40      Blue   32\u201340      Green   below 32")+
                "      Gold lines   visible boundaries";
            if(setDrawing==null)toggle.Text=next==alternative?"Show current layout":"Preview change";
            apply.Enabled=reduced||next==alternative;
            updating=true;
            views.BeginUpdate();
            try{
                views.Items.Clear();
                foreach(var p in survey.Ranked(Metric))views.Items.Add(p);
            }finally{views.EndUpdate();updating=false;}
            canvas.LayoutMap(display.Map,survey,Metric);
            if(views.Items.Count>0)FocusPin(0);
            else{
                eye=null;location.Text="";detail.Text="No valid standing point was found.";
                angle.Enabled=worst.Enabled=zoom.Enabled=visit.Enabled=false;
            }
        }
        void DrawView(object sender,DrawItemEventArgs e){
            if(e.Index<0||e.Index>=views.Items.Count)return;
            var p=(PwadViewPoint)views.Items[e.Index];
            int y=e.Bounds.Y,h=e.Bounds.Height;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            var back=selected?Theme.Selected:views.BackColor;
            var ink=selected?Theme.SelectionText:AeroClientStyle.Readable(Theme.Text,back);
            using(var bg=new SolidBrush(back))e.Graphics.FillRectangle(bg,e.Bounds);
            using(var pin=new SolidBrush(ViewRiskMap.Pin(p.Value(Metric),Metric,highDetail)))e.Graphics.FillRectangle(pin,0,y,5,h-1);
            string[] labels={(e.Index+1).ToString(),p.Position,p.Direction,Metric>=2?p.Value(Metric)+" / 168":Walls?"~"+PwadViewSurvey.WallLoad(p.Crossings,highDetail):p.Records+" / 40"};
            int[] stops={9,39,156,244,e.Bounds.Width};
            for(int i=0;i<4;i++){
                TextRenderer.DrawText(e.Graphics,labels[i],i==3?strong:views.Font,
                    new Rectangle(stops[i],y,Math.Max(0,stops[i+1]-stops[i]),h),ink,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
            }
        }
        void FocusPin(int index){
            var p=display.Survey.Ranked(Metric)[index];
            updating=true;views.SelectedIndex=index;updating=false;
            Inspect(p.X,p.Y,p.Angle);
        }
        void AimAt(int bearing){
            if(eye!=null)Inspect(eye.X,eye.Y,bearing);
        }
        void Inspect(int x,int y){Inspect(x,y,-1);}
        void Inspect(int x,int y,int bearing){
            var lines=new HashSet<int>();
            if(Metric>=2&&display.Survey.SceneError!=null)return;
            var p=display.Scanner.Probe(x,y,bearing,Metric,lines);
            if(p==null){
                feedback.Text="Pick an open area with headroom, at least 16 units from a solid wall.";
                return;
            }
            eye=p;
            feedback.Text="Click to move. Right-drag to aim. The wedge shows "+(Metric>=2?"the full view.":"one drawing strip.");
            updating=true;
            try{
                if(views.SelectedIndex>=0){
                    var pin=display.Survey.Ranked(Metric)[views.SelectedIndex];
                    if(pin.X!=x||pin.Y!=y)views.ClearSelected();
                }
                openings.Enabled=display.Survey.SceneError==null;
                angle.Value=eye.Angle;angle.Enabled=worst.Enabled=zoom.Enabled=visit.Enabled=true;
            }finally{updating=false;}
            canvas.FocusView(eye,lines);
            detail.Text=Walls?"~"+PwadViewSurvey.WallLoad(eye.Crossings,highDetail)+" wall crossings   /   "+eye.Direction:eye.Risk+"    /    ~"+eye.Records+" records    /    "+eye.Direction;
            location.Text="Sector "+eye.Sector+"   ("+eye.Position+")   "+eye.Layers+" layers";
            guidance.Text=Walls?
                (highDetail?"Estimated wall boundaries across 72 columns. Drawing protection can split busy high-detail views.":
                    "Estimated wall boundaries across 36 columns. The guard checks the actual clipped widths during play.")+
                    " Shorten long sight lines or simplify layers of narrow steps.":
                eye.Records>=PwadViewSurvey.Watch?
                "Test a full turn here. Reduce repeated steps and trim in the highlighted area, or break long views with a solid wall. Keep exits and moving sectors clear.":
                "Less pressure in this direction. Check nearby landings and turn with doors open. The scan cannot predict every moving surface or sprite.";
            if(Metric>=2){
                detail.Text="~"+eye.Value(Metric)+" / 168 segments    /    "+eye.Direction;
                location.Text="Sector "+eye.Sector+"   ("+eye.Position+")    Start "+eye.Initial+"    Doors "+eye.Open;
                guidance.Text=eye.Value(Metric)>PwadVisibility.SegmentLimit?"With redraw enabled   /   "+eye.AfterRedraw():Metric==2?
                    "Assumes all doors open. The view extends over low sky edges. Other closed sectors block it. Try a solid corner to break up a long corridor.":
                    "All two-sided openings exposed. Some lifts may never open together. Try Open doors to compare. Distant walls can drop out above 168 segments.";
            }
            if(alternative!=null){
                var other=(display==alternative?original:alternative).Scanner.Probe(eye.X,eye.Y,eye.Angle,Metric);
                if(other!=null)feedback.Text="Current ~"+(display==original?eye:other).Value(Metric)+"    /    Preview ~"+
                    (display==alternative?eye:other).Value(Metric)+"     \u00b7     Click to move. Right-drag to aim.";
            }
        }
    }
}
