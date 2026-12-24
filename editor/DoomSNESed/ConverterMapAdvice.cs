using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace DoomSNESed {
    public sealed partial class ConverterForm {
        // Keep a recommendation tied to the actual compiled layout it describes.
        // A 2 MiB fit can differ from a 4 MiB fit in more than the map roster.
        sealed class MapAdvicePage {
            internal string Name,Method,Title,Text;
            internal MapTrial Trial;
            internal LevelRecommendation Review;
            public override string ToString(){return Name==null?"Campaign summary":Name+"     "+Method;}
        }

        sealed class MapAdviceResult {
            internal readonly List<MapAdvicePage> Pages=new List<MapAdvicePage>();
            internal readonly List<MapTrial> Trials=new List<MapTrial>();
            internal string Report;
            bool expanded;
            static LevelRecommendation Find(MapTrial trial,string marker){
                return trial.Plan.Reviews.FirstOrDefault(m=>m.Name==marker);
            }
            static bool NeedsLongWalls(LevelRecommendation map){
                return PwadProjection.Count(map.Result)>0;
            }
            static bool Incomplete(LevelRecommendation map){
                return map.ViewSurvey==null||map.ViewSurvey.Positions==0||map.ViewSurvey.SceneError!=null;
            }
            static bool MissingFix(MapTrial trial,LevelRecommendation map){
                return (PwadFixPolicy.Crowded(map.ViewSurvey,trial.HighDetail)&&(!trial.Guarded||!trial.Redraw))||
                    (NeedsLongWalls(map)&&!trial.LongWalls);
            }
            static int Count(MapTrial trial){return trial.Ready?trial.Plan.Levels.Count:0;}
            static int Unprotected(MapTrial trial){
                return trial.Plan.Reviews.Count(m=>m.Result!=null&&MissingFix(trial,m));
            }
            // Prefer a complete fit with protection where measurements warrant
            // it. Keep the chosen size and the base renderer on ties.
            MapTrial Preferred(IEnumerable<MapTrial> choices,string marker){
                var ready=choices.Where(t=>t.Ready&&(marker==null||t.Plan.Levels.Contains(marker)));
                return ready.OrderBy(t=>(marker==null?Unprotected(t)>0:MissingFix(t,Find(t,marker)))?1:0)
                    .ThenByDescending(t=>marker==null?Count(t):1)
                    .ThenBy(t=>t.Expanded==expanded?0:1)
                    .ThenBy(t=>t.Method==MapFitMethod.Simple?0:1).FirstOrDefault();
            }

            internal static MapAdviceResult Analyze(ConverterSetup setup,WadFile input,string resources,string[] markers,
                    CancellationToken cancel,Action<BuildStep> progress,Action<string> completed=null){
                cancel.ThrowIfCancellationRequested();
                Bin.Require(markers.Length>0,"Select a map to analyze.");
                var result=new MapAdviceResult{expanded=setup.AllowExpanded};
                var json=ProjectJson.Create();
                progress(new BuildStep(0,"Preparing read-only analysis","Copying the settings and staged assets"));
                var saved=json.Serialize(setup);
                foreach(bool four in new[]{false,true}){
                    foreach(var method in new[]{MapFitMethod.Simple,MapFitMethod.Enhanced}){
                        cancel.ThrowIfCancellationRequested();
                        int at=result.Trials.Count;
                        Action<BuildStep> step=s=>{
                            cancel.ThrowIfCancellationRequested();
                            progress(new BuildStep(25*at+s.Percent/4,(at+1)+"/4   "+s.Stage,s.Detail));
                        };
                        MapTrial trial;
                        try{
                            var copy=json.Deserialize<ConverterSetup>(saved);
                            // Each fit starts from the same unmodified inputs, including
                            // the campaign's map assignments, actor edits and audio.
                            trial=CheckTrial(copy,input,resources,markers,four,method,null,cancel,s=>
                                step(new BuildStep(markers.Length==1?s.Percent*4/5:s.Percent,s.Stage,s.Detail)));
                        }catch(InvalidDataException ex){
                            trial=new MapTrial{Expanded=four,Method=method,Failure=ex.Message,Plan=new ConversionRecommendation()};
                            trial.Plan.Options.RomFixes=method==MapFitMethod.Simple?PwadRomFixes.None:PwadFixPolicy.Rendering;
                        }
                        if(trial.Ready&&markers.Length==1){
                            var map=trial.Plan.Reviews.Single(m=>m.Result!=null);
                            var scanner=new PwadViewSurvey.Scanner(map.Result,360,map.Info.RenderBudget);
                            map.ViewSurvey=scanner.Scan(true,cancel,p=>step(new BuildStep(80+p/5,trial.Label,
                                "Detailed view scan   /   "+map.Name+"   /   checking floors, walls and doors")));
                        }
                        result.Trials.Add(trial);
                        if(completed!=null)completed(trial.Label+"   /   "+Outcome(trial,null,markers.Length));
                    }
                }
                cancel.ThrowIfCancellationRequested();
                result.Describe(input,markers);
                progress(new BuildStep(100,"Recommendations ready","No settings or files changed"));
                return result;
            }

            static string Outcome(MapTrial t,string marker,int total){
                var m=marker==null?null:Find(t,marker);
                if(!t.Ready&&t.Failure!=null)return "Check failed. "+ShortReason(t.Failure);
                if(marker==null){
                    var omitted=t.Plan.Reviews.Where(item=>item.Result==null).Select(item=>item.Name).ToArray();
                    int risks=t.Ready?Unprotected(t):0;
                    return Count(t)+" of "+total+" fit"+(omitted.Length==0?".":". Left out   "+string.Join(", ",omitted)+".")+
                        (risks==0?"":" Review "+risks+(risks==1?" map":" maps")+" with drawing risks.");
                }
                if(m==null||m.Result==null)return "Left out. "+ShortReason(m==null?null:m.Issue);
                if(!t.Ready)return "No verified campaign fit.";
                return "Fits. "+m.Changes()+"."+(MissingFix(t,m)?" Drawing risk remains.":"");
            }
            static void Caveats(StringBuilder text,MapTrial trial){
                if(trial.BossChanges!=null)text.AppendLine("Map logic   "+trial.BossChanges+
                    " This changes Super FX code independently of drawing fixes.");
                if(trial.Warning!=null)text.AppendLine(trial.Warning);
                if(trial.Expanded)text.AppendLine("Use an emulator with 4 MiB Super FX support, such as Mesen.");
            }
            static string Explain(LevelRecommendation m,bool highDetail){
                var v=m.ViewSurvey;
                var why=new List<string>();
                if(v!=null){
                    if(v.Peak>=PwadViewSurvey.Watch)why.Add("floors and ceilings peak at "+v.Peak+" / "+PwadViewSurvey.Limit);
                    if(v.Highest(2)>=PwadVisibility.SegmentLimit*4/5)
                        why.Add("open doors expose about "+v.Highest(2)+" / "+PwadVisibility.SegmentLimit+" segments");
                    if(v.Highest(3)>=PwadVisibility.SegmentLimit*4/5&&v.Highest(3)>v.Highest(2))
                        why.Add("all openings together reach "+v.Highest(3)+" / "+PwadVisibility.SegmentLimit+" segments");
                    if(v.StressViews.Any(p=>p.Rooms>=PwadVisibility.SectorLimit))why.Add("the open view fills the sector list");
                    if(v.BusyWalls(highDetail))
                        why.Add("estimated wall crossings reach "+v.PeakWalls(highDetail)+" / "+PwadViewSurvey.WallBudget(highDetail)+
                            (highDetail?" in high detail":" in standard detail"));
                }
                if(NeedsLongWalls(m))why.Add("map dimensions allow views beyond the normal wall scale table");
                if(why.Count==0)return Incomplete(m)?"View sampling was incomplete. Inspect the map before choosing a method.":
                    "The sampled views and map dimensions did not flag a need for drawing fixes.";
                return string.Join("\r\n",why.Select(line=>"- "+char.ToUpperInvariant(line[0])+line.Substring(1)+"."))+"\r\n";
            }
            MapAdvicePage Level(string marker,int total){
                var text=new StringBuilder();
                var trial=Preferred(Trials,marker);
                var page=new MapAdvicePage{Name=marker,Trial=trial,Method="Review"};
                if(trial==null){
                    page.Title=marker+"   /   No verified fit in this selection";
                    text.AppendLine("Check the reasons below. Try analyzing this map on its own to separate map limits from campaign storage.");
                }else{
                    var m=page.Review=Find(trial,marker);
                    bool missing=MissingFix(trial,m),heavy=PwadFixPolicy.Crowded(m.ViewSurvey,trial.HighDetail),far=NeedsLongWalls(m);
                    if(!missing&&!Incomplete(m))page.Method=PwadFixPolicy.Method(trial.Plan.Options.RomFixes);
                    page.Title=marker+"   /   "+(page.Method=="Review"?"Review before building":"Try "+page.Method)+"   /   "+trial.Size;
                    text.AppendLine(Explain(m,trial.HighDetail));
                    if(missing)text.AppendLine("Neither tested method fully covers the flagged views for this layout. Add cover or break up long sight lines, then retest.");
                    else if(heavy||far){
                        if(heavy)text.AppendLine("Use drawing protection and smaller redraws. Busy views can slow down or still show gaps.");
                        if(far)text.AppendLine("Use the longer scale table to reduce distant wall distortion. The map bounds give a conservative estimate.");
                        if(!heavy&&far)text.AppendLine("For fewer changes, try only the distant wall option under Optimization > ROM fixes.");
                        if(heavy&&!far)text.AppendLine("You can leave distant wall scaling off for this map.");
                    }else if(!Incomplete(m))text.AppendLine(trial.Method==MapFitMethod.Simple?
                        "Keep the base rendering routines. Test moving doors and crowded fights in the ROM.":
                        "Only Enhanced kept this layout in the selected campaign. Check this map on its own for a Simple fit.");
                    if(Incomplete(m))text.AppendLine("Use View risks and playtest any views that could not be checked.");
                    if(trial.BossChanges!=null&&(marker=="E1M8"||marker=="E2M8"))
                        text.AppendLine("Map logic   "+trial.BossChanges+" This is separate from the renderer.");
                    if(trial.Modified)text.AppendLine("The base ROM is modified. Existing changes may still be active.");
                    text.AppendLine().AppendLine("LAYOUT CHECKED   /   "+trial.Label);
                    text.AppendLine(m.Result.Sectors.Count+(m.Result.Sectors.Count==1?" sector, ":" sectors, ")+m.Result.Walls.Count+" walls, "+
                        m.Result.Things.Count+(m.Result.Things.Count==1?" object. ":" objects. ")+
                        m.Info.RenderBytes.ToString("N0")+" / "+m.Info.RenderBudget.ToString("N0")+" display bytes.");
                    text.AppendLine("Peak per skill   "+m.Moving+" moving and "+m.Fixed+" fixed objects. "+m.Substitutions+
                        (m.Substitutions==1?" substitution category.":" substitution categories."));
                    if(m.RemovedEnemies>0||m.RemovedFixed>0)
                        text.AppendLine("Peak reduction   "+Math.Max(0,m.RemovedEnemies)+" moving and "+Math.Max(0,m.RemovedFixed)+" fixed objects. Check fights and pickups.");
                    text.AppendLine().AppendLine("VIEWS TO TEST   /   "+(trial.HighDetail?"HIGH DETAIL":"STANDARD DETAIL"));
                    if(m.ViewSurvey!=null)foreach(string line in m.ViewSurvey.Report(trial.HighDetail))text.AppendLine(line.Trim());
                }
                text.AppendLine().AppendLine("FIT IN THIS SELECTION");
                foreach(var t in Trials)text.AppendLine(t.Label+"   /   "+Outcome(t,marker,total));
                if(trial!=null&&trial.Expanded)text.AppendLine("For 4 MiB, use a Super FX emulator such as Mesen.");
                if(page.Review!=null&&page.Review.Notes!=null){
                    var details=page.Review.Notes.Where(s=>s.StartsWith("FIT ")||s.StartsWith("SUBSTITUTION:")||s.Contains(" wall repair:")).ToArray();
                    if(details.Length>0)text.AppendLine().AppendLine("CHANGES TO REVIEW").AppendLine(string.Join("\r\n",details));
                }
                page.Text=text.ToString().Trim();return page;
            }
            void Describe(WadFile input,string[] markers){
                bool requested=expanded;
                var best=Preferred(Trials,null);
                // Anchor map pages to the size recommended for the campaign,
                // using another size only when the map cannot fit or needs it.
                if(best!=null)expanded=best.Expanded;
                var maps=markers.Select(marker=>Level(marker,markers.Length)).ToArray();
                var text=new StringBuilder();
                string title;
                if(best==null){
                    title="No verified campaign fit";
                    text.AppendLine("Select each map for the reason. Try individual maps or review the staged assets and Engine settings.");
                }else{
                    title=(Unprotected(best)>0?"Review":"Try")+" "+best.Label+"   /   "+Count(best)+" of "+markers.Length+(markers.Length==1?" map fits":" maps fit");
                    text.AppendLine("Choose one method for the whole ROM. Individual recommendations below show where extra changes help.");
                    var heavy=best.Plan.Reviews.Where(m=>m.Result!=null&&PwadFixPolicy.Crowded(m.ViewSurvey,best.HighDetail)).Select(m=>m.Name).ToArray();
                    var far=best.Plan.Reviews.Where(m=>m.Result!=null&&NeedsLongWalls(m)).Select(m=>m.Name).ToArray();
                    if(heavy.Length>0)text.AppendLine("Crowded views   "+string.Join(", ",heavy)+". Extra drawing passes may slow down here.");
                    if(far.Length>0)text.AppendLine("Possible distant wall distortion   "+string.Join(", ",far)+". Check long sight lines.");
                    if(heavy.Length==0&&far.Length==0)text.AppendLine("No drawing fix was indicated by the sampled views and map dimensions in this fit.");
                    if(Unprotected(best)>0)text.AppendLine("Some rendering risks remain. Reduce sight lines, compare other sizes or adjust the selection.");
                    if(Count(best)<markers.Length)text.AppendLine("Review the maps left out below before choosing a size. Try fewer maps or less asset data.");
                    Caveats(text,best);
                }
                text.AppendLine().AppendLine("CAMPAIGN FIT   /   INCLUDING CURRENT ASSETS AND ENGINE SETTINGS");
                foreach(var trial in Trials){
                    text.AppendLine(trial.Label+"   /   "+Outcome(trial,null,markers.Length));
                    if(trial.Ready&&trial.Warning!=null&&trial!=best)text.AppendLine("    "+trial.Warning);
                }
                foreach(var method in new[]{MapFitMethod.Simple,MapFitMethod.Enhanced}){
                    var two=Trials.First(t=>!t.Expanded&&t.Method==method);
                    var four=Trials.First(t=>t.Expanded&&t.Method==method);
                    if(two.Ready&&four.Ready&&four.RetainsMoreThan(two))
                        text.AppendLine(four.Label+" retains extra layout detail or objects on shared maps.");
                }
                if(Trials.Any(t=>!t.Expanded&&t.Ready&&Count(t)<markers.Length&&t.Plan.Reviews.Any(m=>m.StorageLimited))){
                    text.AppendLine().AppendLine("Staying at 2 MiB? Try Optimization > ROM fixes > Use compact enemy sight tables and Fit with my fixes. "+
                        "This separate code change can save space. The four trials leave it off.");
                }
                text.AppendLine().AppendLine("PER MAP   /   SELECT A MAP FOR DETAILS");
                foreach(var group in maps.GroupBy(m=>m.Method))
                    text.AppendLine(group.Key+"   "+string.Join(", ",group.Select(m=>m.Name)));
                text.AppendLine().AppendLine("Simple keeps the base renderer. Crowded views can glitch or crash. Enhanced patches drawing in the output ROM. "+
                    "Both can simplify layouts, substitute assets and remove objects. Existing ROM changes, Engine settings and campaign routing still apply.");
                text.AppendLine("These are estimates. Playtest doors, lifts, distant walls and fights. Use Analyze selection to check your current manual settings.");
                Pages.Add(new MapAdvicePage{Title=title,Text=text.ToString().Trim()});
                Pages.AddRange(maps);
                Report="DoomSNESconv   /   Map advice   /   "+Path.GetFileName(input.PathName)+"\r\n"+
                    (markers.Length==1?"Detailed map scan":"Campaign scan")+"   /   "+markers.Length+" selected   /   "+
                    (requested?"4":"2")+" MiB selected in Maps\r\n"+
                    "Read-only analysis. No settings applied or ROM written.\r\n\r\n"+
                    string.Join("\r\n\r\n",Pages.Select(p=>p.Title+"\r\n"+p.Text))+"\r\n";
            }
        }
    }
}
