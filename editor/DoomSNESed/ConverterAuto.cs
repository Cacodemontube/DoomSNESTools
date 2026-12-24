using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        void CancelMapPlan(){
            if(fittingLevels==null)return;
            auto.Enabled=false;
            fitState.Text="Stopping at the next safe point...";
            fittingLevels.Cancel();
        }
        void PlanningControls(bool active){
            if(MainMenuStrip!=null)MainMenuStrip.Enabled=!active;
            romPath.Parent.Enabled=bottomActions.Enabled=mapFiles.Enabled=mapChoices.Enabled=sizeOptions.Enabled=comparisonView.Enabled=!active;
            levels.Enabled=!active&&!NativeCampaign;
            mapAdvice.Enabled=enhancedFit.Enabled=openManual.Enabled=reviewFixes.Enabled=chooseMapInput.Enabled=!active;
            fitHelp.Visible=!active;
            fitProgress.Visible=active;
            if(active){
                auto.Text="Cancel";auto.AccessibleName="Cancel optimization";auto.Enabled=true;
                tips.SetToolTip(auto,"Cancel optimization and keep the previous settings.");
                fitState.Text="Preparing the compatibility check...";
                fitProgress.Value=1;
                undoFit.Enabled=fitDetails.Enabled=viewRisks.Enabled=compareFit.Enabled=arrangeMaps.Enabled=episodes.Enabled=false;
                auto.Focus();
            }else RefreshMapPlan();
        }
        static string ShortReason(string text){
            return (text??"").Replace("\r"," ").Replace("\n"," ").Trim();
        }
        enum MapFitMethod { Current, Simple, Enhanced, Recommendations }

        // A named preset belongs to the trial, never to the live controls.
        // Cancellation, failed placement and Back to map must preserve both
        // the original selection and any manually chosen drawing settings.
        static ConversionOptions TrialFixes(ConversionOptions before,MapFitMethod method){
            if(method==MapFitMethod.Recommendations)return before;
            return new ConversionOptions {
                PreferMapDetail=before.PreferMapDetail,
                KeepRomFixes=true,
                RomFixes=method==MapFitMethod.Simple?PwadRomFixes.None:
                    method==MapFitMethod.Enhanced?PwadFixPolicy.Rendering:before.RomFixes
            };
        }
        // A trial always uses a private ROM. The recommendation window and
        // both automatic buttons must test the same assignments and assets.
        static MapTrial CheckTrial(ConverterSetup setup,WadFile input,string resources,string[] selection,
            bool expanded,MapFitMethod method,string[] reduction,CancellationToken cancel,Action<BuildStep> progress){
            cancel.ThrowIfCancellationRequested();
            var options=setup.Options;
            var fixes=TrialFixes(options,method);
            var trial=new MapTrial{Expanded=expanded,Method=method};
            string methodName=fixes.KeepRomFixes?PwadFixPolicy.Method(fixes.RomFixes):"Recommendations";
            Action<BuildStep> update=step=>{
                cancel.ThrowIfCancellationRequested();
                progress(new BuildStep(step.Percent,methodName+"   /   "+trial.Size+"   /   "+step.Stage,step.Detail));
            };
            update(new BuildStep(1,"Reading the base ROM",Path.GetFileName(setup.Rom)));
            var game=new Rom(setup.Rom,resources);
            ConverterProgram.StageInputs(game,input,selection,setup.Graphics,setup.Audio,
                setup.Texts,setup.Engine,setup.Actors,setup.LevelEdits,expanded);
            var plan=trial.Plan=ConversionRecommendations.Plan(game,input,resources,selection,setup.LevelEdits,
                cancel,update,options.MapDestinations,options.LinearExits,reduction??options.ReduceViewStrips,fixes);
            // Pinning the trial is temporary. Do not turn on the manual
            // lock for a future import when either preset is accepted.
            plan.Options.KeepRomFixes=options.KeepRomFixes&&
                (method==MapFitMethod.Current||method==MapFitMethod.Recommendations);
            if(plan.Levels.Count==0)return trial;
            update(new BuildStep(80,"Checking the whole campaign","Engine settings, assets and free ROM space"));
            try{
                game.Project.Audio=ConverterProgram.SelectedAudio(setup.Audio,plan.Levels.ToArray());
                plan.Stage(game);
                byte[] image;
                using(BuildProgress.Listen(step=>update(new BuildStep(80+step.Percent*19/100,step.Stage,step.Detail))))
                    image=game.Compile();
                Bin.Require(image.Length==(expanded?0x400000:0x200000),
                    "The selected ROM size cannot hold this base and its edits.");
                trial.Budget=game.Budget;
                trial.CheckDrawing(game,image);
                plan.Report+="\r\n\r\nCAMPAIGN AND ASSET CHECK PASSED\r\n"+trial.Size+"   /   "+trial.Summary()+"\r\n"+
                    CampaignStorage.Report(game.Budget);
                if(trial.BossChanges!=null)plan.Report+="\r\nMAP LOGIC   "+trial.BossChanges+"\r\n";
                if(trial.Warning!=null)plan.Report+="\r\nWARNING  "+trial.Warning+"\r\n";
                if(expanded)plan.Report+=GameIntegration.MesenPreviewNotice;
                if(!string.IsNullOrEmpty(game.Budget.XbandReport))plan.Report+="\r\n"+game.Budget.XbandReport;
            }catch(OperationCanceledException){throw;}
            catch(InvalidDataException ex){
                trial.Budget=game.Budget??new StorageSummary();
                trial.Budget.Error="Campaign check stopped. See the report.";
                trial.Failure=ex.Message;
                plan.Report+="\r\n\r\nCAMPAIGN AND ASSET CHECK STOPPED\r\n"+trial.Failure+
                    "\r\nReview the map selection, assets or engine options before building.";
            }
            return trial;
        }
        Task AutoConfigure(){return OptimizeMaps(false,method:MapFitMethod.Recommendations);}
        bool ConfirmMapLogic(MapTrial trial){
            if(!trial.Ready||trial.Method!=MapFitMethod.Simple||trial.BossChanges==null)return true;
            return MessageBox.Show(this,trial.BossChanges+"\r\n\r\n"+
                "This needs a separate Super FX code change in the output ROM. The drawing and enemy sight fixes will stay off.\r\n\r\n"+
                "Allow this map logic change and apply the fit? Choose No to keep your current settings.",
                "Simple optimization   /   Map logic needed",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void AcceptPlan(MapTrial trial,MapSettings before){
            if(!ConfirmMapLogic(trial))return;
            var result=trial.Plan;
            var budget=trial.Budget;
            comparison=null;
            int recommended=result.Levels.Count,skipped=before.Levels.Length-recommended;
            if(trial.Ready){
                previousSettings=before;
                ApplyMapSettings(new MapSettings{Options=result.Options,Levels=result.Levels.ToArray(),
                    Substitutions=result.AllowSubstitutions,Expanded=trial.Expanded});
                levels.SelectedIndex=levels.Items.IndexOf(result.Levels[0]);
            }else if(result.Reviews.Count>0)levels.SelectedIndex=levels.Items.IndexOf(result.Reviews[0].Name);
            lastPlan=result;planProblem=null;planWarning=trial.Warning;
            string summary=before.Levels.Length==1?"Map":recommended+" of "+before.Levels.Length+" maps";
            if(recommended==0)planSummary="No maps fit. Your previous settings are unchanged.";
            else if(!trial.Ready)planProblem=ShortReason(trial.Failure)+" Open View report.";
            else planSummary=PwadFixPolicy.Method(result.Options.RomFixes)+"   /   "+summary+" checked"+
                    (skipped>0?"   /   "+skipped+" left out":"")+"   /   "+trial.Size+
                    (trial.Warning!=null?"   /   Check report":trial.AtRisk?"   /   Crash risk":"");
            report.Text=result.Report;
            storageMeter.Summary=budget;storageMeter.Invalidate();
            RefreshMapPlan();
        }
        async Task OptimizeMaps(bool compare,string[] reduction=null,MapFitMethod method=MapFitMethod.Current){
            if(fittingLevels!=null){CancelMapPlan();return;}
            if(wadLoading||NativeCampaign)return;
            tabs.SelectedTab=mapsPage;
            if(string.IsNullOrWhiteSpace(romPath.Text)){romBrowse.PerformClick();return;}
            if(string.IsNullOrWhiteSpace(wadPath.Text)){pwadBrowse.PerformClick();return;}
            if(!CurrentWad)await LoadWadAsync();
            if(IsDisposed||Disposing||wadLoading||fittingLevels!=null)return;
            try{
                Bin.Require(CurrentWad,"Choose a valid Doom 1 PWAD. "+ShortReason(report.Text));
                Bin.Require(File.Exists(romPath.Text),"Choose a valid Doom SNES ROM.");
                var before=GetMapSettings();
                Bin.Require(before.Levels.Length>0,"Tick one or more maps, or choose All to check the entire PWAD.");
                var setup=CaptureSetup();
                setup.Rom=Path.GetFullPath(setup.Rom);
                WadFile input=wad;
                var stop=fittingLevels=new CancellationTokenSource();
                using(stop){
                    IProgress<BuildStep> progress=new Progress<BuildStep>(step=>{
                        if(IsDisposed||fittingLevels!=stop||stop.IsCancellationRequested)return;
                        fitProgress.Value=Math.Max(fitProgress.Value,step.Percent);
                        fitState.Text=step.Stage+"   /   "+step.Detail;
                    });
                    try{
                        PlanningControls(true);
                        var result=await Task.Run(delegate{
                            Func<bool,int,int,MapTrial> check=(expanded,start,span)=>
                                CheckTrial(setup,input,resources,before.Levels,expanded,method,reduction,stop.Token,
                                    step=>progress.Report(new BuildStep(start+step.Percent*span/100,step.Stage,step.Detail)));
                            // Show both outcomes before changing any checkboxes if
                            // the standard cartridge would lose a map to storage.
                            int firstSpan=compare?50:before.Expanded?100:75;
                            var first=check(compare?false:before.Expanded,0,firstSpan);
                            bool offer=!before.Expanded&&(!first.Ready||first.Plan.Levels.Count<before.Levels.Length||
                                first.Budget.ProjectionWarning!=null||first.Plan.Reviews.Any(v=>v.StorageLimited));
                            var pair=new MapComparison{Before=before};
                            if(first.Expanded)pair.Four=first;else pair.Two=first;
                            if(compare||offer){
                                var other=check(true,firstSpan,100-firstSpan);
                                if(compare||other.Ready&&(!first.Ready||other.Plan.Levels.Count>first.Plan.Levels.Count||
                                        first.Budget.ProjectionWarning!=null&&other.Budget.ProjectionWarning==null||other.RetainsMoreThan(first)))
                                    pair.Four=other;
                            }
                            return pair;
                        },stop.Token);
                        if(IsDisposed||Disposing)return;
                        stop.Token.ThrowIfCancellationRequested();
                        if(result.Two!=null&&result.Four!=null){
                            comparison=result;
                            var difference=result.Differences().FirstOrDefault();
                            if(difference!=null)levels.SelectedIndex=levels.Items.IndexOf(difference.Split(' ')[0]);
                            report.Text=result.Report();
                        }else AcceptPlan(result.Two??result.Four,before);
                    }finally{
                        fittingLevels=null;
                        if(!IsDisposed&&!Disposing)PlanningControls(false);
                    }
                }
            }catch(OperationCanceledException){
                if(!IsDisposed&&!Disposing){
                    fitState.Text="Optimization cancelled";
                    fitHelp.Text="Your selection and settings are unchanged.";
                }
            }catch(Exception ex){
                if(IsDisposed||Disposing)return;
                planProblem=ShortReason(ex.Message);
                report.Text="Optimization stopped. No files written.\r\n"+ex.Message;
                RefreshMapPlan();
            }
        }
    }
}
