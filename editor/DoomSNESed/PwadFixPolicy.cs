using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // Choice of native code is independent of permission to simplify
    // geometry. A manual import starts with the original routines.
    [Flags]
    public enum PwadRomFixes {
        None=0,DrawingLimits=1,Redraw=2,LongWalls=4,SectorSight=8
    }

    internal static class PwadFixPolicy {
        internal const PwadRomFixes Rendering=PwadRomFixes.DrawingLimits|PwadRomFixes.Redraw|PwadRomFixes.LongWalls;
        internal const PwadRomFixes All=Rendering|PwadRomFixes.SectorSight;
        // The labels describe the effective selection, including old setups.
        // Do not store a second, possibly stale, mode in a shared project.
        internal static string Method(PwadRomFixes fixes){
            var value=Normalize(fixes);
            return value==PwadRomFixes.None?"Simple":value==Rendering?"Enhanced":"Custom";
        }
        internal static PwadRomFixes Normalize(PwadRomFixes value){
            value&=All;
            if((value&PwadRomFixes.Redraw)!=0)value|=PwadRomFixes.DrawingLimits;
            return value;
        }
        internal static bool Has(this ConversionOptions options,PwadRomFixes flag){
            return (Normalize(options.RomFixes)&flag)!=0;
        }
        internal static void Stage(Rom rom,ConversionOptions options){
            rom.Project.ProtectImportedViews=options.Has(PwadRomFixes.DrawingLimits);
            rom.Project.FastCrowdedViews=!options.Has(PwadRomFixes.Redraw);
        }
        internal static void Capture(Rom rom,ConversionOptions settings){
            if(settings==null||!PwadViewSafety.Imported(rom))return;
            var playable=CampaignStorage.Playable(rom.Project).ToArray();
            var value=Normalize(settings.RomFixes)&(PwadRomFixes.LongWalls|PwadRomFixes.SectorSight);
            if(PwadViewSafety.Enabled(rom)){
                value|=PwadRomFixes.DrawingLimits;
                if(rom.Project.FastCrowdedViews!=true)value|=PwadRomFixes.Redraw;
            }
            if(playable.Any(m=>m.ExtendedProjection))value|=PwadRomFixes.LongWalls;
            if(playable.Any(m=>m.GroupSight))value|=PwadRomFixes.SectorSight;
            settings.RomFixes=value;
            settings.FastCrowdedViews=null;
        }
        // Shared projects already have their final maps. Apply optional
        // changes to the working copy only. Never reimport to change a hook.
        internal static void EditNative(Rom rom,ConversionOptions settings){
            if(settings==null||!PwadViewSafety.Imported(rom)||rom.IsModified)return;
            var current=new ConversionOptions();
            Capture(rom,current);
            if(!settings.KeepRomFixes&&current.RomFixes==Normalize(settings.RomFixes))return;
            Stage(rom,settings);
            var active=CampaignStorage.Playable(rom.Project).ToArray();
            foreach(var map in active){
                map.ExtendedProjection=settings.Has(PwadRomFixes.LongWalls)&&PwadProjection.Count(map)>0;
                if(!settings.Has(PwadRomFixes.SectorSight))map.GroupSight=false;
            }
            if(settings.Has(PwadRomFixes.SectorSight)&&PwadBankLayout.Uses(rom.Project)&&
               PwadSectorGroups.Supported(rom.Bytes)&&active.All(m=>m.EditGeometry&&!m.GroupSight)){
                // Native edits may have grown since the last fit. Check the
                // same bank constraints without changing the saved maps.
                var rows=active.Select(m=>new PwadBankLayout.Row(m,NativeCompiler.Measure(rom,m))).ToArray();
                if(PwadBankLayout.Pack(PwadBankLayout.Pool(rom),rows,120000,System.Threading.CancellationToken.None,
                     true,PwadBankLayout.DrawingSpace(rom))==null)
                    foreach(var map in active)map.GroupSight=true;
            }
        }
        internal static ConversionOptions FromArgs(string[] args){
            var options=new ConversionOptions();
            if(args.Contains("--rom-fixes"))options.RomFixes=All;
            if(args.Contains("--view-guards")||args.Contains("--fast-views"))options.RomFixes|=PwadRomFixes.DrawingLimits;
            if(args.Contains("--redraw-views"))options.RomFixes|=PwadRomFixes.Redraw;
            if(args.Contains("--long-walls"))options.RomFixes|=PwadRomFixes.LongWalls;
            if(args.Contains("--compact-sight"))options.RomFixes|=PwadRomFixes.SectorSight;
            options.RomFixes=Normalize(options.RomFixes);
            options.KeepRomFixes=options.RomFixes!=0||args.Contains("--keep-fixes");
            options.PreferMapDetail=args.Contains("--favor-detail");
            return options;
        }
        // Reserve conservatively while comparing layouts. The survey is
        // performed on the final shapes, including any compact BSPs. Only
        // the fixes justified by retained levels make it into the proposal.
        internal static void Begin(ConversionOptions plan,ConversionOptions choices){
            plan.PreferMapDetail=choices!=null&&choices.PreferMapDetail;
            plan.KeepRomFixes=choices!=null&&choices.KeepRomFixes;
            plan.RomFixes=plan.KeepRomFixes?Normalize(choices.RomFixes):All;
        }
        internal static bool Crowded(PwadViewSurvey v,bool highDetail){
            return v!=null&&(v.Peak>=PwadViewSurvey.Watch||
                v.BusyWalls(highDetail)||
                Math.Max(v.Highest(2),v.Highest(3))>=PwadVisibility.SegmentLimit*4/5||
                v.StressViews.Any(p=>p.Rooms>=PwadVisibility.SectorLimit));
        }
        static string Markers(IEnumerable<LevelRecommendation> list){
            var names=list.Select(v=>v.Name).ToArray();
            return string.Join(", ",names.Take(4))+(names.Length>4?" +"+(names.Length-4):"");
        }
        internal static string Recommend(ConversionRecommendation plan,bool highDetail){
            var choices=plan.Options;
            var maps=plan.Reviews.Where(item=>item.Result!=null).ToArray();
            var heavy=maps.Where(item=>Crowded(item.ViewSurvey,highDetail)).ToArray();
            var distances=maps.Where(m=>PwadProjection.Count(m.Result)>0).ToArray();
            var text=new List<string>();
            var wanted=PwadRomFixes.None;
            if(heavy.Length>0){
                wanted|=PwadRomFixes.DrawingLimits|PwadRomFixes.Redraw;
                text.Add("Crowded floors, walls or door views on "+Markers(heavy)+
                    ". Guard drawing memory and redraw smaller sections. Extra passes can reduce frame rate.");
            }
            if(distances.Length>0){
                wanted|=PwadRomFixes.LongWalls;
                text.Add("Long sight lines on "+Markers(distances)+". Extend the wall scale table to avoid distorted distant walls.");
            }
            if(maps.Any(m=>m.Result.GroupSight)){
                wanted|=PwadRomFixes.SectorSight;
                text.Add("This layout uses a smaller enemy sight table and a native comparison to save map space.");
            }
            if(!choices.KeepRomFixes)choices.RomFixes=wanted;
            var title=choices.KeepRomFixes?"ROM FIXES   /   Selected settings":"ROM FIXES   /   Recommended settings";
            var report=new List<string>{title,Summary(choices)};
            report.AddRange(text);
            if((wanted&~choices.RomFixes)!=0){
                report.Add("WARNING  A recommended fix is off. Test open doors, moving floors and long views. Crowded views can freeze the original renderer.");
                if(choices.RomFixes==PwadRomFixes.None)
                    report.Add("Try Enhanced optimization to add rendering fixes, or use View risks to review the layout.");
            }
            report.Add("Both methods can change map data. Existing ROM changes, Engine settings and campaign routing still apply. The Doom FX source is untouched.");
            report.Add("Review or change these choices under Optimization > ROM fixes before building.");
            return string.Join("\r\n",report);
        }
        internal static string Summary(ConversionOptions options){
            var enabled=new List<string>();
            if(options.Has(PwadRomFixes.DrawingLimits))enabled.Add("drawing limits");
            if(options.Has(PwadRomFixes.Redraw))enabled.Add("smaller view sections");
            if(options.Has(PwadRomFixes.LongWalls))enabled.Add("long walls");
            if(options.Has(PwadRomFixes.SectorSight))enabled.Add("compact enemy sight");
            if(enabled.Count==0)
                return "Simple   /   Optional ROM fixes off. Keeps the base rendering and enemy sight routines. Busy views can glitch or crash.";
            return Method(options.RomFixes)+"   /   Enabled when applicable   /   "+string.Join(", ",enabled)+"."+
                (options.Has(PwadRomFixes.Redraw)?" Extra drawing passes can slow busy views.":"");
        }
    }
}
