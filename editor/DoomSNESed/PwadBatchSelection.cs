using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Choice=DoomSNESed.PwadBatchFit.Choice;

namespace DoomSNESed {
    // All map names here are source names. Physical bank order must never
    // change the episode, intermission title, music or explicit assignment.
    internal sealed class PwadBatchSelection {
        sealed class Entry {
            internal LevelRecommendation Review;
            internal List<Choice> Shapes=new List<Choice>();
            internal Choice Small;
            internal int Episode,Priority,Ordinal;
        }
        readonly CancellationToken cancel;
        readonly Section[] pool;
        readonly int capacity;
        readonly int[] drawing;
        readonly List<Entry> entries=new List<Entry>();
        readonly Rom rom;
        readonly ConversionOptions options;
        readonly bool automatic;
        readonly Action<string> progress;
        internal PwadBatchSelection(Rom game,ConversionOptions settings,bool recommend,CancellationToken stop,Action<string> update){
            rom=game;options=settings;automatic=recommend;cancel=stop;progress=update;
            pool=PwadBankLayout.Pool(rom);drawing=PwadBankLayout.DrawingSpace(rom,options);
            capacity=pool.Sum(p=>p.Size)-drawing.Sum();
        }
        bool Fits(IEnumerable<Choice> pick,int work=3500){
            cancel.ThrowIfCancellationRequested();
            return PwadBankLayout.Pack(pool,pick.Select(c=>c.Row),work,cancel,true,drawing)!=null;
        }
        static int Cost(Choice c){
            return c.Row.Total;
        }
        static int Loss(Choice c){
            int removed=c.Review.Result.Walls.Count-c.Row.Level.Walls.Count;
            int detail=c.Profile%10;
            return detail==0?0:detail*detail*100+Math.Max(0,removed);
        }
        static Choice ChangeSight(Choice c,bool group){
            var level=c.Row.Level;
            if(level.GroupSight==group)return c;
            var info=c.Info.WithGeometryBytes(c.Info.GeometryBytes+PwadSectorGroups.Saved(level)*(group?-1:1));
            level.GroupSight=group;
            return new Choice(c.Review,level,info,c.Profile);
        }
        bool GroupSectors(){
            if(!options.Has(PwadRomFixes.SectorSight)||!PwadSectorGroups.Supported(rom.Bytes)||entries.Any(e=>!e.Small.Row.Level.EditGeometry)||
                entries.Sum(e=>PwadSectorGroups.Saved(e.Small.Row.Level))<=0)return false;
            foreach(var e in entries){
                e.Small=ChangeSight(e.Small,true);
                e.Shapes[0]=e.Small;
            }
            return true;
        }
        // Each candidate works on its own copy. Only publish results in
        // source order after all workers finish. Limit CPU/memory use on
        // small desktops and keep reporting on one serialized callback.
        void Compare(string stage,Func<Entry,bool> include,Action<Entry> action){
            var todo=entries.Where(include).ToList();
            var dispatch=new object();int current=0;
            Action<Entry> worker=e=>{
                cancel.ThrowIfCancellationRequested();
                if(progress!=null)lock(dispatch)progress(stage+e.Review.Name+"   ("+(++current)+" / "+todo.Count+")");
                action(e);
            };
            int cores=Math.Min(3,Environment.ProcessorCount/3);
            if(cores<2||todo.Count<3){foreach(var e in todo)worker(e);return;}
            try{
                Parallel.ForEach(todo,new ParallelOptions{MaxDegreeOfParallelism=cores,CancellationToken=cancel},worker);
            }catch(AggregateException error){
                cancel.ThrowIfCancellationRequested();
                var first=error.Flatten().InnerExceptions.First();
                throw new InvalidDataException("Map comparison stopped. "+first.Message,first);
            }
        }
        bool Adjustable(Entry e){
            return !e.Review.Edited&&e.Review.ViewMode==0&&options.FitOversized&&
                options.FitScope!=PwadFitScope.ObjectsOnly&&e.Small.Row.GeometryBytes>=15000;
        }
        void SmallerTrees(){
            Compare("Optimizing the BSP for ",e=>Adjustable(e)&&e.Small.Profile<10&&
                (options.CompactLayouts==null||!options.CompactLayouts.ContainsKey(e.Review.Name)),e=>{
                var original=e.Small;
                try{
                    var variant=PwadBatchFit.Alternative(rom,e.Review,10+original.Profile);
                    if(variant!=null&&Cost(variant)<Cost(original)){
                        e.Shapes.Add(variant);e.Small=variant;
                    }
                }catch(InvalidDataException){/* keep the measured tree */}
            });
        }
        void AddShapes(){
            Compare("Comparing smaller layouts for ",e=>Adjustable(e)&&e.Small.Profile==0,e=>{
                for(int p=1;p<=4;p++){
                    cancel.ThrowIfCancellationRequested();
                    try{
                        var variant=PwadBatchFit.Alternative(rom,e.Review,p);
                        if(variant==null||e.Shapes.Any(v=>v.Row.GeometryBytes<=variant.Row.GeometryBytes&&
                            v.Row.DataBytes<=variant.Row.DataBytes&&v.Row.ScaleBytes<=variant.Row.ScaleBytes))continue;
                        e.Shapes.Add(variant);
                    }catch(InvalidDataException){/* discard only the speculative layout */}
                }
                e.Small=e.Shapes.OrderBy(Cost).First();
            });
        }
        void ExtraLayout(Entry e,int profile){
            cancel.ThrowIfCancellationRequested();
            try{
                var candidate=PwadBatchFit.Alternative(rom,e.Review,profile);
                if(candidate==null)return;
                e.Shapes.Add(candidate);
                if(Cost(candidate)<Cost(e.Small))e.Small=candidate;
            }catch(InvalidDataException){/* another verified layout stays available */}
        }
        Choice[] Largest(int previous){
            if(progress!=null)progress("Checking combinations of maps across episodes and bank boundaries");
            for(int n=UpperBound();n>previous;n--){
                if(!automatic&&n!=entries.Count)break;
                var picked=Pick(n);
                if(picked!=null)return picked;
            }
            return null;
        }
        Choice[] TryExtra(Choice[] normal){
            int retained=normal==null?0:normal.Length;
            if(options.PreferMapDetail||retained>=Math.Min(27,entries.Count)||
                !options.FitOversized||options.FitScope==PwadFitScope.ObjectsOnly)return normal;
            Compare("Checking whether extra fitting can retain another map. Measuring ",e=>Adjustable(e)&&
                (options.CompactLayouts==null||!options.CompactLayouts.ContainsKey(e.Review.Name)),e=>ExtraLayout(e,17));
            var extra=Largest(retained);
            if(extra==null)return normal;
            // Spend time comparing the less invasive versions only on
            // selected maps whose strongest version helped the new roster.
            var refine=new HashSet<LevelRecommendation>(extra.Where(c=>c.Profile==17).Select(c=>c.Review));
            Compare("Restoring detail within the new map budget for ",e=>refine.Contains(e.Review),e=>{
                ExtraLayout(e,15);ExtraLayout(e,16);
                if(!e.Shapes.Any(c=>c.Profile==10))ExtraLayout(e,10);
            });
            return extra;
        }
        // An optimistic bound from total bytes and from the number of large
        // chunks that can share a bank. Never use a combined byte count alone
        // as proof that a campaign will fit.
        int UpperBound(){
            int max=0;
            // Each roster needs exactly one table, as long as its most
            // distant view. Bound the total for each possible table size.
            foreach(int scale in entries.SelectMany(e=>e.Shapes.Select(c=>c.Row.ScaleBytes)).Distinct()){
                int remaining=capacity-scale,n=0;
                // The long-distance table takes a whole placement just
                // like a geometry block. In particular, if its length is
                // over half the widest bank it cannot share with any
                // other large map. Check this per table size: omitting a
                // distant level may remove the requirement altogether.
                int half=pool[pool.Length-1].Size/2;
                int large=pool.Count(s=>s.Size>half)-drawing.Count(size=>size>half)-(scale>half?1:0);
                if(large<0)continue;
                int small=entries.Count(e=>e.Shapes.Any(c=>c.Row.ScaleBytes<=scale&&c.Row.GeometryBytes<=half));
                foreach(int cost in entries.Select(e=>e.Shapes.Where(c=>c.Row.ScaleBytes<=scale)
                    .Select(Cost).DefaultIfEmpty(int.MaxValue).Min()).OrderBy(v=>v)){
                    if(cost>remaining)break;
                    remaining-=cost;n++;
                }
                max=Math.Max(max,Math.Min(Math.Min(27,n),small+large));
            }
            var sizes=entries.Select(e=>e.Shapes.Min(c=>c.Row.GeometryBytes)).ToArray();
            foreach(int size in sizes.Distinct())
                max=Math.Min(max,sizes.Count(v=>v<size)+pool.Sum(p=>p.Size/size));
            return max;
        }
        static int Balance(int[] x){
            // Include every selected episode if possible. Among equally
            // large rosters, favor an even spread, also for partial WADs.
            return x.Count(n=>n==0)*1000+x.Sum(n=>n*n);
        }
        static int Score(Choice[] list){
            return list.Sum(c=>c.Review.Edited?1000000:
                c.Review.Name.EndsWith("M1")?50000:c.Review.Name.EndsWith("M8")?20000:0)-list.Sum(c=>Loss(c));
        }
        Choice[] Pick(int count){
            var groups=Enumerable.Range(0,3).Select(i=>entries.Where(q=>q.Episode==i).ToArray()).ToArray();
            var targets=(from a in Enumerable.Range(0,Math.Min(count,groups[0].Length)+1)
                         from b in Enumerable.Range(0,Math.Min(count-a,groups[1].Length)+1)
                         let c=count-a-b where c<=groups[2].Length select new[]{a,b,c})
                         .OrderBy(Balance).ThenByDescending(q=>q[0]).ThenByDescending(q=>q[1]);
            Choice[] best=null;
            int balance=int.MaxValue,score=int.MinValue,targeted=384;
            var checkedSets=new HashSet<string>();
            foreach(var quota in targets){
                if(best!=null&&Balance(quota)>balance)break;
                cancel.ThrowIfCancellationRequested();
                int minimum=0;
                for(int ep=0;ep<3;ep++)minimum+=groups[ep].Select(e=>Cost(e.Small)).OrderBy(x=>x).Take(quota[ep]).Sum();
                if(minimum>capacity)continue;
                List<Entry> cheapest=null;
                bool placed=false;
                Action<List<Entry>> consider=selected=>{
                    var key=string.Join(",",selected.Select(e=>e.Ordinal).OrderBy(n=>n));
                    if(!checkedSets.Add(key))return;
                    var picked=selected.Select(e=>e.Small).ToArray();
                    if(picked.Sum(c=>Cost(c))>capacity)return;
                    if(!Fits(picked,16000)){
                        var narrow=selected.Select(e=>e.Shapes.OrderBy(x=>x.Row.GeometryBytes).First()).ToArray();
                        if(narrow.SequenceEqual(picked)||!Fits(narrow,16000))return;
                        picked=narrow;
                    }
                    placed=true;
                    if(best==null||Score(picked)>score){best=picked;balance=Balance(quota);score=Score(picked);}
                };
                for(int strategy=0;strategy<7;strategy++){
                    var selected=new List<Entry>();
                    for(int ep=0;ep<3;ep++){
                        var sorted=groups[ep].OrderBy(e=>{
                            var row=e.Small.Row;
                            switch(strategy){
                                case 0:return row.Total;
                                case 1:return row.Total-e.Priority;
                                case 2:return row.GeometryBytes;
                                case 3:return row.Total+row.ScaleBytes;
                                case 4:return row.Total+row.DataBytes;
                                case 5:return row.Total+Loss(e.Small)*3-e.Priority;
                                default:return e.Ordinal-e.Priority;
                            }
                        }).ThenBy(e=>e.Ordinal);
                        selected.AddRange(sorted.Take(quota[ep]));
                    }
                    if(strategy==0)cheapest=selected;
                    consider(selected);
                }
                if(placed||targeted<=0)continue;
                // A slightly larger map may have a shorter geometry block
                // and leave a bank that can hold two more data tables. Try
                // exchanging individual maps before reducing the roster.
                var substitutes=entries.Except(cheapest).OrderBy(e=>Cost(e.Small)).ToList();
                foreach(var remove in cheapest.OrderByDescending(e=>Cost(e.Small))){
                    if(targeted<=0)break;
                    foreach(var add in substitutes.Where(e=>e.Episode==remove.Episode)){
                        if(minimum-Cost(remove.Small)+Cost(add.Small)>capacity||targeted<=0)break;
                        var trial=cheapest.Select(e=>e==remove?add:e).ToList();
                        if(trial.Sum(e=>Cost(e.Small))+trial.Max(e=>e.Small.Row.ScaleBytes)>capacity)continue;
                        targeted--;consider(trial);
                    }
                }
            }
            return best;
        }
        void RestoreDetail(Choice[] best){
            // Try to undo extra simplification without losing an episode or
            // reducing the number of maps. Restore cheap detail first.
            var entriesByReview=entries.ToDictionary(e=>e.Review);
            for(int pass=0;pass<2;pass++){
                var indices=Enumerable.Range(0,best.Length).Where(i=>best[i].Profile>0).OrderBy(i=>{
                    var row=entriesByReview[best[i].Review];
                    return (double)(Cost(row.Shapes[0])-Cost(best[i]))/Math.Max(1,Loss(best[i]));
                }).ToArray();
                foreach(int i in indices){
                    var e=entriesByReview[best[i].Review];var old=best[i];
                    foreach(var trial in e.Shapes.Where(c=>Loss(c)<Loss(old)||Loss(c)==Loss(old)&&c.Profile<old.Profile)
                        .OrderBy(Loss).ThenBy(c=>c.Profile)){
                        best[i]=trial;
                        if(Fits(best,18000))break;
                        best[i]=old;
                    }
                }
            }
        }
        // Preserve the established table bindings and allocation accounting
        // whenever each selected map fits a complete original pair.
        internal bool NativePairs {get;private set;}
        bool AssignOriginal(){
            var open=rom.Project.Maps.Select(m=>m.Slot).OrderBy(n=>n).ToList();
            if(drawing.Length>0||entries.Count>open.Count||entries.Any(e=>e.Small.Profile!=0||e.Small.Row.ScaleBytes!=0))return false;
            var slots=new List<int>();
            foreach(var e in entries){
                var info=e.Small.Info;
                var pairs=CampaignDataSpace.Pairs(rom,open);
                int slot=open.Where(i=>rom.GetSection(i,"A").Size>=info.GeometryBytes&&rom.GetSection(i,"B").Size>=info.DataBytes)
                    .OrderBy(i=>pairs.Contains(i)).ThenBy(i=>rom.GetSection(i,"A").Size)
                    .ThenBy(i=>rom.GetSection(i,"B").Size).DefaultIfEmpty(-1).First();
                if(slot<0)return false;
                open.Remove(slot);slots.Add(slot);
            }
            for(int i=0;i<entries.Count;i++){
                var e=entries[i];int slot=slots[i];
                e.Review.Result.Slot=slot;
                e.Small.Info.GeometryCapacity=rom.GetSection(slot,"A").Size;
                e.Small.Info.DataCapacity=rom.GetSection(slot,"B").Size;
            }
            return true;
        }
        internal bool Select(IList<LevelRecommendation> reviews,List<string> log){
            var targets=CampaignPlacement.Targets(reviews.Where(r=>r.Result!=null).Select(r=>r.Name),options.MapDestinations);
            foreach(var r in reviews.Where(r=>r.Result!=null)){
                int slot=MapNames.SourceSlot(r.Name);
                if(slot<0&&targets[r.Name]<27)slot=targets[r.Name];
                var e=new Entry{Review=r,Ordinal=entries.Count,Episode=slot<0?entries.Count%3:slot/9,
                    Priority=r.Edited?1000000:slot>=0&&slot%9==0?50000:slot>=0&&slot%9==7?20000:0};
                e.Small=PwadBatchFit.Restore(rom,r,options);e.Shapes.Add(e.Small);entries.Add(e);
            }
            if(entries.Count==0)return false;
            if(AssignOriginal()){NativePairs=true;return true;}
            Choice[] chosen=entries.Select(e=>e.Small).ToArray();
            if(chosen.Length>27||!Fits(chosen,120000)){
                if(GroupSectors())chosen=entries.Select(e=>e.Small).ToArray();
            }
            if(chosen.Length>27||!Fits(chosen,120000)){
                AddShapes();
                if(entries.Count>27||!Fits(entries.Select(e=>e.Small),120000))SmallerTrees();
                chosen=TryExtra(Largest(0));
                if(chosen==null){
                    if(!automatic)throw new InvalidDataException("This set of maps does not fit the available ROM banks. Use Simple or Enhanced optimization to try smaller selections, or choose 4 MiB. No maps were dropped.");
                    return false;
                }
                RestoreDetail(chosen);
                int extra=chosen.Count(c=>c.Profile>=15);
                if(extra>0)log.Add("Extra fitting was needed on "+extra+" maps. Check doors, movement, heights and textures. "+
                    "For less simplification, clear Fit more maps in 2 MiB under ROM space and optimize again, or choose 4 MiB.");
            }
            if(chosen.Any(c=>c.Row.Level.GroupSight)){
                // Keep the original target check if the final roster fits
                // with regular matrices, including on a later direct build.
                var raw=chosen.Select(c=>ChangeSight(c,false)).ToArray();
                if(Fits(raw,120000))chosen=raw;
                else{
                    chosen=raw.Select(c=>ChangeSight(c,true)).ToArray();
                    log.Add("Packed sector connectivity saves "+chosen.Sum(c=>PwadSectorGroups.Saved(c.Row.Level))+
                        " bytes. Native enemies compare connected groups. All generated sight decisions are preserved.");
                }
            }
            var accepted=chosen.ToDictionary(c=>c.Review);
            var storage=rom.Project.Maps.Select(m=>m.Slot).OrderBy(s=>s).Concat(Enumerable.Range(0,27)).Distinct().ToArray();
            int position=0;
            var presets=new Dictionary<string,int>();
            foreach(var e in entries){
                var r=e.Review;Choice choice;
                if(!accepted.TryGetValue(r,out choice)){
                    r.Issue="Left out to fit more maps across the selected episodes in 2 MiB. Compare 4 MiB or change the selection.";
                    r.Result=null;r.StorageLimited=true;
                    continue;
                }
                choice.Row.Level.Slot=storage[position++];
                PwadBatchFit.Apply(choice,log);
                if(choice.Profile!=0)presets.Add(r.Name,choice.Profile);
            }
            if(automatic)options.CompactLayouts=presets.Count==0?null:presets;
            if(drawing.Length>0)log.Add("Reserved "+drawing.Sum()+" bytes in two blocks for high-detail rendering.");
            log.Add("Storage checked geometry and object data separately across "+pool.Length+
                " bank-local regions. "+string.Join(", ",Enumerable.Range(0,3).Select(i=>"Episode "+(i+1)+": "+
                entries.Count(e=>e.Episode==i&&accepted.ContainsKey(e.Review))+" / "+entries.Count(e=>e.Episode==i)))+
                ". "+presets.Count+" compact layouts. Kept only the named levels.");
            return true;
        }
    }
}
