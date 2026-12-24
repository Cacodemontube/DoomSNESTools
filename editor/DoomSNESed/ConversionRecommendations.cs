using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace DoomSNESed {
    internal sealed class LevelRecommendation {
        public string Name,Issue;
        internal List<string> Notes;
        public Map Result;
        public NativeBuildInfo Info;
        public int Moving,Fixed,RemovedEnemies,RemovedFixed,Substitutions;
        public bool Edited,GeometryChanged,SharedMatchingSectors,StorageLimited;
        public PwadViewSurvey ViewSurvey;
        public int ReducedViewStrips,ViewMode,CompactLayout;
        public string Changes(){
            var changes=new List<string>();
            if(CompactLayout>0)changes.Add("compact layout");
            if(Edited)changes.Add("saved level edits");
            if(ReducedViewStrips>0)changes.Add(PwadViewTrim.Describe(ViewMode,ReducedViewStrips));
            if(GeometryChanged&&(ReducedViewStrips==0||SharedMatchingSectors))changes.Add(SharedMatchingSectors?"shared matching sectors":"simplified layout");
            if(RemovedEnemies>0)changes.Add("fewer enemies");
            if(RemovedFixed>0)changes.Add("fewer fixed objects");
            if(Substitutions>0)changes.Add("PC substitutions");
            return changes.Count==0?"native cleanup":string.Join(", ",changes);
        }
    }

    public sealed class ConversionRecommendation {
        public readonly List<string> Levels=new List<string>();
        public readonly ConversionOptions Options=new ConversionOptions();
        internal readonly List<LevelRecommendation> Reviews=new List<LevelRecommendation>();
        public string Report;
        public bool AllowSubstitutions=true;
        internal WadFile Input;
        internal bool JoinBanks,Pooled;

        // Only used on the private, unsaved planning ROM. Compile these
        // exact maps to verify joint storage without running the fit search
        // twice. Build ROM still imports fresh inputs and rechecks limits.
        internal void Stage(Rom rom){
            Bin.Require(Levels.Count>0,"No compatible levels selected.");
            var plans=Reviews.Where(p=>p.Result!=null).ToArray();
            Bin.Require(plans.Select(p=>p.Name).SequenceEqual(Levels),"Invalid planned map order.");
            foreach(var p in plans)ExpandedCampaign.Assign(rom,p.Result,JoinBanks,Pooled);
            PwadFixPolicy.Stage(rom,Options);
            rom.Project.CampaignSlots=plans.Select(p=>p.Result.Slot).ToArray();
            CampaignPlacement.Arrange(rom.Project,Input,Options.MapDestinations,JoinBanks);
            rom.Project.Placement.LinearExits=Options.LinearExits;rom.Project.Placement.PoolBanks=Pooled;
        }
    }

    public static class ConversionRecommendations {
        public static ConversionRecommendation Analyze(Rom rom,WadFile wad,string resources,Action<string> progress){
            return Plan(rom,wad,resources,wad.Levels,null,CancellationToken.None,
                step=>{if(progress!=null)progress(step.Stage+"   "+step.Detail);});
        }

        internal static ConversionRecommendation Plan(Rom rom,WadFile wad,string resources,
                IEnumerable<string> selected,LevelEditSet edits,CancellationToken stop,Action<BuildStep> progress,Dictionary<string,int> destinations=null,bool linearExits=false,string[] reduceViewStrips=null,ConversionOptions choices=null,bool smallGrids=false){
            var chosen=new HashSet<string>(selected,StringComparer.OrdinalIgnoreCase);
            var levels=CampaignPlacement.Order(wad.Levels.Where(chosen.Contains),null);
            Bin.Require(levels.Length!=0,"Check at least one PWAD map. Choose All to consider the whole file.");
            if(edits!=null)edits.Validate(rom,wad);
            var result=new ConversionRecommendation{Input=wad};
            result.Options.MapDestinations=CampaignPlacement.Copy(destinations);
            result.Options.LinearExits=linearExits;
            result.Options.ReduceViewStrips=reduceViewStrips;
            PwadFixPolicy.Begin(result.Options,choices);
            result.Options.CompactExpandedGrids=smallGrids;
            var notes=new List<string>();
            var expanded=ExpandedLevelSpace.Planner(rom,levels.Length);
            result.JoinBanks=expanded!=null&&expanded.JoinBanks;
            var available=ExpandedCampaign.Available(rom,expanded);
            bool needsFit=false;
            bool highDetail=RendererSettings.Get(rom.Project.Engine,rom.Bytes);
            bool pooled=PwadBankLayout.CanPlan(rom,result.Options,levels.Length);
            result.Options.FitOversized=true;
            for(int i=0;i<levels.Length;i++){
                int phase=0;
                string level=levels[i];
                var review=new LevelRecommendation{Name=level};
                result.Reviews.Add(review);
                Action<string> update=detail=>{
                    stop.ThrowIfCancellationRequested();
                    phase=Math.Min(9,phase+1);
                    if(progress!=null)progress(new BuildStep(4+(pooled?68:75)*(10*i+phase)/(10*levels.Length),
                        "Checking "+level+"   ("+(i+1)+" of "+levels.Length+")",detail));
                };
                update("Reading geometry, actions, textures and objects");
                var converter=new WadConverter(rom,resources){Options=result.Options,AllowLossy=true};
                try{
                    if(available.Count==0)
                        throw new InvalidDataException("No remaining native storage slot.");
                    Map map=converter.Import(wad,level,available[0],true);
                    var issues=converter.Report.Where(r=>r.Contains("No useful SNES analogue: linedef")||
                        r.Contains("No useful SNES analogue: sector")||r.Contains("replacement would be unusable")).ToArray();
                    if(issues.Length!=0)throw new InvalidDataException("Action logic has no usable native replacement. "+string.Join(" ",issues));
                    if(edits!=null){
                        var saved=edits.Apply(map);
                        review.Edited=!object.ReferenceEquals(saved,map);
                        map=saved;
                    }
                    int moving=PwadObjectFit.Peak(map,true),fixedObjects=PwadObjectFit.Peak(map,false);
                    int walls=map.Walls.Count,sectors=map.Sectors.Count;
                    var planner=new PwadLevelPlanner(rom,result.Options,available,result.Levels.Count,0,converter.Report,expanded);
                    if(pooled)planner.GeometryLimit=65520;
                    update(review.Edited?"Checking the edited layout without reducing it":"Measuring native geometry, collision data and objects per skill");
                    map=planner.Plan(map,review.Edited,false,update);
                    NativeBuildInfo info=pooled?NativeCompiler.Measure(rom,map):planner.Info;
                    if(!pooled)planner.Reserve(map);
                    result.Levels.Add(level);
                    needsFit|=planner.Fitted;
                    review.Result=map;review.Info=info;review.StorageLimited=planner.StorageLimited;
                    review.GeometryChanged=map.Walls.Count!=walls||map.Sectors.Count!=sectors;
                    review.SharedMatchingSectors=planner.SharedMatchingSectors;
                    review.ReducedViewStrips=planner.ReducedViewStrips;review.ViewMode=planner.ViewMode;
                    if(!pooled){
                        update("Checking floor overlap, wall density and views through open doors");
                        review.ViewSurvey=PwadViewSurvey.Scan(map,stop,info.RenderBudget);
                    }
                    review.Substitutions=converter.Report.Count(r=>r.StartsWith("SUBSTITUTION:"));
                    review.Moving=PwadObjectFit.Peak(map,true);
                    review.Fixed=PwadObjectFit.Peak(map,false);
                    review.RemovedEnemies=moving-review.Moving;
                    review.RemovedFixed=fixedObjects-review.Fixed;
                    review.Notes=converter.Report;
                }catch(InvalidDataException ex){
                    review.StorageLimited=ex.Message.Contains("Remaining ROM slots cannot hold");
                    review.Issue=review.StorageLimited?"No remaining ROM bank can hold this layout. Compare sizes or select fewer maps.":ex.Message;
                    review.Result=null;
                }
            }
            stop.ThrowIfCancellationRequested();
            if(pooled){
                var selection=new PwadBatchSelection(rom,result.Options,true,stop,detail=>{
                    if(progress!=null)progress(new BuildStep(73,"Balancing episodes in 2 MiB",detail));
                });
                bool placed=selection.Select(result.Reviews,notes);
                result.Pooled=placed&&!selection.NativePairs;
                result.Levels.Clear();
                foreach(var pending in result.Reviews.Where(p=>p.Result!=null)){
                    if(placed)result.Levels.Add(pending.Name);
                    else{pending.Result=null;pending.Issue="No usable bank assignment.";}
                }
                needsFit|=result.Options.CompactLayouts!=null;
            }
            // Data for one large level can take a bank that would also
            // hold someone else's geometry. Retry *the whole selection*
            // with compact collision grids before omitting a 4 MiB level.
            // Keep the first, unmodified layout if it already fits.
            if(!smallGrids&&expanded!=null&&!rom.IsModified&&levels.Length>1&&
               result.Reviews.Any(m=>m.Result==null&&m.StorageLimited)){
                stop.ThrowIfCancellationRequested();
                if(progress!=null)progress(new BuildStep(78,"Repacking the 4 MiB campaign",
                    "Trying smaller collision tables before leaving out levels"));
                var smaller=Plan(rom,wad,resources,levels,edits,stop,progress,destinations,linearExits,
                    reduceViewStrips,choices,true);
                if(smaller.Levels.Count>result.Levels.Count&&result.Levels.All(smaller.Levels.Contains)){
                    smaller.Report="4 MiB retry kept "+(smaller.Levels.Count-result.Levels.Count)+
                        " more maps with compact collision tables. All previous maps retained.\r\n"+smaller.Report;
                    return smaller;
                }
            }
            foreach(var review in result.Reviews){
                string level=review.Name;
                if(review.Result==null){notes.Add("DISABLED "+level+": "+review.Issue);continue;}
                Map map=review.Result;NativeBuildInfo info=review.Info;
                if(review.ViewSurvey==null){
                    if(progress!=null)progress(new BuildStep(78,"Checking "+level,"Estimating floors, walls and open-door views"));
                    review.ViewSurvey=PwadViewSurvey.Scan(map,stop,info.RenderBudget);
                }
                    notes.Add("RECOMMENDED "+level+": "+map.Sectors.Count+" sectors, "+info.Segments+" segments; "+
                        info.GeometryBytes+" / "+info.GeometryCapacity+" geometry bytes, "+info.DataBytes+" / "+info.DataCapacity+
                        " data bytes; "+info.RenderBytes+" / "+info.RenderBudget+" display list bytes; "+review.Substitutions+" substitution categories.");
                    notes.AddRange(review.ViewSurvey.Report(highDetail).Select(line=>"  "+line));
                    if(review.Edited)notes.Add("  Saved DoomSNESed layout preserved.");
                    if(review.StorageLimited)notes.Add("  Storage affected this layout. Compare sizes to check whether an expanded bank can retain more of the map.");
                    if(info.Segments>1800||info.Areas>400||review.Moving>72||review.Fixed>160)
                        notes.Add("  Heavy map. Test frame rate and combat on each skill. Peak objects "+review.Moving+" movable / "+review.Fixed+" fixed.");
                    notes.AddRange(review.Notes.Where(r=>r.StartsWith("FIT ")||r.StartsWith("Storage ")||
                        r.StartsWith("Rebuilt ")||r.Contains(" wall repair:")||r.StartsWith("SUBSTITUTION:")).Select(r=>"  "+r));
            }
            // If omitting incompatible levels changed which native storage
            // layout the final build will use, remeasure the remaining batch
            // against that exact layout. Keep every rejection in the report.
            if(result.JoinBanks&&result.Levels.Count>0&&result.Levels.Count<=22){
                var accepted=Plan(rom,wad,resources,result.Levels,edits,stop,progress,destinations,linearExits,reduceViewStrips,choices,smallGrids);
                var kept=accepted.Reviews.ToDictionary(item=>item.Name);
                accepted.Reviews.Clear();
                foreach(var item in result.Reviews)
                    accepted.Reviews.Add(item.Result==null?item:kept[item.Name]);
                accepted.Report="BATCH CHECK   "+accepted.Levels.Count+" of "+levels.Length+
                    " maps retained. Rechecked the smaller selection in the standard map slots.\r\n"+
                    string.Join("\r\n",result.Reviews.Where(item=>item.Result==null).Select(item=>"DISABLED "+item.Name+": "+item.Issue))+
                    "\r\n\r\n"+accepted.Report;
                return accepted;
            }
            string fixes=PwadFixPolicy.Recommend(result,highDetail);
            result.Options.FitOversized=needsFit;
            string changes=needsFit?"Fit oversized maps is ON. Review FIT entries below for changes to gameplay and geometry.":
                "Fit oversized maps is OFF. No automatic population or surface reductions.";
            result.Report="AUTO CONFIGURE COMPLETE - no ROM/project/patch exported\r\n"+result.Levels.Count+" / "+
                levels.Length+" checked levels recommended. The Maps table shows their play positions. "+(wad.Levels.Count-levels.Length)+" unchecked levels left out.\r\n"+
                (rom.Project.ForceFourMiB?"Target: 4 MiB Super FX. Mesen is recommended.\r\n":"Target: 2 MiB standard cartridge.\r\n")+
                fixes+"\r\n\r\n"+
                "Preferred settings: exact geometry cleanup, matching-sector merge, conservative visibility, compact tags, closest usable actions, best-fit storage.\r\n"+
                changes+"\r\nReported texture/object substitutions are ON. Levels needing unsupported action omissions are excluded.\r\n"+
                "Check the report before building. Substitutions can change how a level plays. Gameplay still needs playtesting.\r\n\r\n"+
                string.Join("\r\n",notes);
            return result;
        }
    }
}
