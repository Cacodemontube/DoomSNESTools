using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        readonly Button viewRisks=Theme.Button("View risks...");
        string[] reduceViewStrips;
        Dictionary<string,int> compactLayouts;

        async Task ShowViewRisks(){
            if(fittingLevels!=null||wadLoading||comparison!=null)return;
            try{
                var current=levels.SelectedItem as string??levels.CheckedItems.Cast<string>().FirstOrDefault();
                var review=lastPlan==null?null:lastPlan.Reviews.FirstOrDefault(r=>r.Name==current);
                bool saved=NativeCampaign;
                var layout=saved?CampaignStorage.Playable(toolsDocument.Native).ElementAtOrDefault(Math.Max(0,savedMaps.SelectedIndex)):
                    review==null?null:review.Result;
                if(layout==null)return;
                var strips=new HashSet<string>(reduceViewStrips??new string[0]);
                int trim=saved?0:PwadViewTrim.Get(strips,current);
                bool enabled=trim>0;
                bool editable=!saved&&!review.Edited&&levels.CheckedItems.Contains(current);
                var budget=storageMeter.Summary;
                using(var window=new PwadViewRiskForm(layout,saved?MapNames.Slot(layout.Slot):current,
                    budget==null?null:budget.ViewStorageReport,editable,enabled,false,trim,review!=null&&review.Info!=null?review.Info.RenderBudget:NativeBuildInfo.RenderCapacity,
                    highDetail:RendererSettings.Get(engineChanges,previewSource.Get(romPath.Text,resources).Bytes)){Icon=Icon}){
                    var answer=window.ShowDialog(this);
                    if(!saved&&window.FullSurvey!=null){
                        review.ViewSurvey=window.FullSurvey;
                        fitPreview.RefreshSurvey();RefreshMapPlan();
                    }
                    if(answer!=DialogResult.OK||!editable)return;
                    PwadViewTrim.Set(strips,current,window.RequestReduction?window.ReductionMode:0);
                }
                // Snapshot the original settings in OptimizeMaps, so Undo also
                // restores the previous set of maps with explicit geometry edits.
                await OptimizeMaps(false,strips.OrderBy(x=>x).ToArray());
                if(!IsDisposed&&!Disposing&&levels.Items.Contains(current))levels.SelectedItem=current;
            }catch(Exception ex){
                if(!IsDisposed&&!Disposing)MessageBox.Show(this,ex.Message,"View risks",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
    }

    public sealed partial class EditorForm {
        void CheckViewRisks(){
            NeedRom();
            Bin.Require(map!=null,"Select a map first.");
            var high=RendererAllocation.Find(rom.Bytes);
            bool protectedView=high!=null&&high.Enabled?high.DynamicWalls&&high.BoundedFloors:PwadViewSafety.Installed(rom.Bytes);
            string storage=high!=null&&high.Enabled&&high.AdaptiveStrips?
                "High detail divides crowded views into narrower passes at full resolution.":
                protectedView?"Dynamic floor space is present in this ROM.":"Dynamic floor space was not detected. To protect a PWAD, rebuild it in DoomSNESconv using the base ROM.";
            bool guarded=high!=null&&high.Enabled?high.VisibilityGuard:PwadVisibility.Installed(rom.Bytes);
            if(!guarded)storage+=" Rebuild from the base ROM to add visible segment protection.";
            int drawing=-1;
            Action<int> change=null;
            // Editing a clean-base native PWAD project is reversible. An
            // opened SFC already contains its code and remains inspection-only.
            if(!rom.IsModified&&PwadViewSafety.Imported(rom)){
                var project=rom.Project;
                drawing=!project.ProtectImportedViews.HasValue&&!project.FastCrowdedViews.HasValue?3:
                    !PwadViewSafety.Enabled(rom)?0:project.FastCrowdedViews==true?1:2;
                change=mode=>{
                    project.ProtectImportedViews=mode==3?(bool?)null:mode!=0;
                    project.FastCrowdedViews=mode==3?(bool?)null:mode!=2;
                    if(sharedProject!=null&&sharedProject.Setup!=null&&sharedProject.Setup.Options!=null)
                        sharedProject.Setup.Options.KeepRomFixes=true;
                    dirty=true;Commit();
                    Status("Changed project drawing settings. Save the project and build a new ROM.");
                };
            }
            scene.ReleaseMouseLook();
            using(var window=new PwadViewRiskForm(map,MapNames.Slot(map.Slot),storage,false,false,true,0,
                    NativeBuildInfo.Capacity(rom),drawing,change,RendererSettings.Get(rom.Project.Engine,rom.Bytes)){Icon=Icon}){
                if(window.ShowDialog(this)!=DialogResult.OK||window.Camera==null)return;
                var p=window.Camera;
                if(!scene.Visible)Toggle3D();
                scene.Camera=new SceneCamera{X=p.X,Y=p.Y,Z=map.Sectors[p.Sector].Floor+42,Angle=p.Angle*Math.PI/180.0};
                scene.Invalidate();scene.Focus();
            }
        }
    }
}
