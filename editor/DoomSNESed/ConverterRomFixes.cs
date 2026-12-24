using System.Windows.Forms;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        readonly CheckBox protectViews=new CheckBox(),longWalls=new CheckBox(),
            compactSight=new CheckBox(),manualFixes=new CheckBox();
        bool loadingFixes;
        readonly Button reviewFixes=Theme.Button("ROM fixes...");
        void ReviewFixes(){
            var categories=manualPage.Controls.Find("OptimizationCategories",true);
            tabs.SelectedTab=manualPage;
            if(categories.Length==1){
                var pages=categories[0] as TabControl;
                if(pages!=null)pages.SelectedTab=pages.TabPages["OptimizationRomFixes"];
            }
        }
        PwadRomFixes SelectedFixes(){
            var value=PwadRomFixes.None;
            if(protectViews.Checked)value|=PwadRomFixes.DrawingLimits;
            if(adaptiveViews.Checked)value|=PwadRomFixes.Redraw;
            if(longWalls.Checked)value|=PwadRomFixes.LongWalls;
            if(compactSight.Checked)value|=PwadRomFixes.SectorSight;
            return PwadFixPolicy.Normalize(value);
        }
        void ShowFixes(ConversionOptions options){
            if(options.FastCrowdedViews.HasValue){
                options.RomFixes|=PwadRomFixes.LongWalls|PwadRomFixes.DrawingLimits;
                if(!options.FastCrowdedViews.Value)options.RomFixes|=PwadRomFixes.Redraw;
                options.FastCrowdedViews=null;
            }
            loadingFixes=true;
            try{
                protectViews.Checked=options.Has(PwadRomFixes.DrawingLimits);
                adaptiveViews.Checked=options.Has(PwadRomFixes.Redraw);
                longWalls.Checked=options.Has(PwadRomFixes.LongWalls);
                compactSight.Checked=options.Has(PwadRomFixes.SectorSight);
                manualFixes.Checked=options.KeepRomFixes;
            }finally{loadingFixes=false;}
        }
        void AddRomFixes(FlowLayoutPanel panel){
            protectViews.Name="ProtectViews";adaptiveViews.Name="RedrawViews";
            longWalls.Name="ExtendScale";compactSight.Name="CompactSight";manualFixes.Name="KeepRomFixes";
            AddOption(panel,manualFixes,"Use my fixes when fitting from this tab",false,
                "Changing a fix checks this box. Fit with my fixes keeps your selection. Clear it to use recommendations. The two buttons in Maps always apply their own presets.");
            AddOption(panel,protectViews,"Protect drawing memory",false,
                "Stops closed doors exposing hidden geometry and bounds wall and sector lists. Prevents known freezes on crowded PWAD views. A full list may still leave gaps.");
            AddOption(panel,adaptiveViews,"Redraw crowded views in smaller sections",false,
                "Reduces missing walls around open doors, moving pillars and busy courtyards. Uses drawing protection and a little ROM space. Extra passes can lower frame rate.");
            AddOption(panel,longWalls,"Extend the scale table for distant walls",false,
                "Prevents distant geometry projecting across the foreground. Requires a free bank span on maps with long views. Check the allocation report.");
            AddOption(panel,compactSight,"Use compact enemy sight tables when space is tight",false,
                "For a packed 2 MiB PWAD campaign. Replaces generated visibility matrices with connected sector groups and an equivalent enemy check if the maps need the space.");
            foreach(var option in new[]{protectViews,adaptiveViews,longWalls,compactSight,manualFixes}){
                option.CheckedChanged+=delegate{
                    if(applyingMapPlan||loadingFixes||wadLoading)return;
                    loadingFixes=true;
                    try{
                        if(option==adaptiveViews&&adaptiveViews.Checked)protectViews.Checked=true;
                        if(option==protectViews&&!protectViews.Checked)adaptiveViews.Checked=false;
                        if(option!=manualFixes)manualFixes.Checked=true;
                    }finally{loadingFixes=false;}
                    InvalidatePlan();
                };
            }
        }
    }
}
