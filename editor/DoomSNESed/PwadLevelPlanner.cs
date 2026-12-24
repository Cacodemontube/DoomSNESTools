using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // Analysis, Auto configure, editor hand-off and ROM builds must make
    // the same decisions. Measure with the native encoder, including extra
    // vertices introduced by the BSP, before choosing storage.
    internal sealed class PwadLevelPlanner {
        readonly Rom rom;
        readonly ConversionOptions options;
        readonly List<int> available;
        readonly HashSet<int> paired;
        readonly ExpandedLevelSpace expanded;
        readonly int index,remaining;
        readonly List<string> report;
        string failure;
        public NativeBuildInfo Info;
        public bool Fitted,StorageLimited,SharedMatchingSectors;
        public int ReducedViewStrips,ViewMode;
        internal int GeometryLimit {get;set;}
        public PwadLevelPlanner(Rom source,ConversionOptions settings,List<int> slots,
                                int position,int after,List<string> log,ExpandedLevelSpace storage=null){
            expanded=storage;
            paired=storage==null&&settings.BestFit?CampaignDataSpace.Pairs(source,slots):new HashSet<int>();
            rom=source;options=settings;available=slots;index=position;remaining=after;report=log;
        }
        static string Counts(Map m){
            return m.Sectors.Count+" sectors, "+m.Walls.Count+" linedefs, "+m.Vertices.Count+" vertices";
        }
        static bool WithinLimits(Map m){
            return m.Sectors.Count<=205&&m.Walls.Count<=1118&&m.Vertices.Count<=1056;
        }
        IEnumerable<int> Order(){
            var candidates=available;
            if(!options.BestFit)return candidates;
            return candidates.OrderBy(s=>paired.Contains(s)).ThenBy(s=>rom.GetSection(s,"A").Size)
                             .ThenBy(s=>rom.GetSection(s,"B").Size);
        }
        bool Place(Map m,NativeBuildInfo info){
            // During a joint campaign search we need the real encoded size
            // before assigning either of the two independent bank pointers.
            if(GeometryLimit>0){
                if(info.GeometryBytes>GeometryLimit||info.DataBytes>65520){
                    StorageLimited=true;
                    failure="A bank can hold "+GeometryLimit+" geometry bytes. This layout uses "+info.GeometryBytes+
                        " geometry bytes and "+info.DataBytes+" bytes of object and collision data.";
                    return false;
                }
                info.GeometryCapacity=GeometryLimit;info.DataCapacity=65520;
                Info=info;return true;
            }
            // Prefer a complete original pair, then one or two spare blocks.
            // Never reserve a slot needed by another selected level.
            var candidates=Order().ToArray();
            if(expanded!=null&&expanded.Place(rom,m,info,candidates,index==0)){Info=info;return true;}
            // The joined layout spends its tail blocks on the preceding
            // map and cannot fall back to their original individual sizes.
            int spare=expanded!=null&&expanded.JoinBanks?-1:available.Count-remaining-1;
            for(int count=0;count<=2;count++)foreach(int slot in candidates){
                if(count>spare)continue;
                int a=rom.GetSection(slot,"A").Size,b=rom.GetSection(slot,"B").Size;
                if((info.GeometryBytes>a?1:0)+(info.DataBytes>b?1:0)!=count)continue;
                int extra=0,donor=0;
                if(info.GeometryBytes>a){
                    extra=CampaignDataSpace.Extension(rom,available,slot,info.GeometryBytes);
                    if(extra==0)continue;
                    a+=rom.GetSection(CampaignDataSpace.Block(extra),"A").Size;
                }
                if(info.DataBytes>b){
                    donor=CampaignDataSpace.Find(rom,available.Where(s=>s!=extra),slot,info.DataBytes,paired);
                    if(donor==0)continue;
                    b=rom.GetSection(donor,"A").Size;
                }
                info.GeometryCapacity=a;info.DataCapacity=b;
                m.Slot=slot;m.SpareDataSlot=donor;m.ExtraGeometrySlot=extra;
                Info=info;
                return true;
            }
            StorageLimited=true;
            failure="Remaining ROM slots cannot hold "+info.GeometryBytes+" geometry bytes and "+
                info.DataBytes+" bytes of sector, object and collision data.";
            return false;
        }
        // Before splitting a map over extra blocks, try the existing balanced
        // BSP pass when a single free pair is close to fitting. The alternate
        // only changes the partition, never the sectors, linedefs or objects.
        // Keep the choice in the project so every rebuild uses the same tree.
        bool TrySingleBlock(Map map,NativeBuildInfo info){
            if(expanded!=null||!options.BestFit||rom.IsModified||userEdited||
                map.PreferBalancedBsp||info.Balanced||info.Compacted)return false;
            int capacity=GeometryLimit>0?GeometryLimit:available.Where(s=>rom.GetSection(s,"B").Size>=info.DataBytes)
                .Select(s=>rom.GetSection(s,"A").Size).DefaultIfEmpty(0).Max();
            int gap=info.GeometryBytes-capacity;
            if(gap<=0||gap>info.GeometryBytes/32)return false;
            map.PreferBalancedBsp=true;
            bool accepted=false;
            try{
                var alternative=NativeCompiler.Measure(rom,map);
                if(alternative.Vertices>1056||alternative.Segments>2438||
                   alternative.RenderBytes>info.RenderBytes||alternative.GeometryBytes>capacity||
                   alternative.DataBytes!=info.DataBytes)return false;
                accepted=Place(map,alternative);
                return accepted;
            }catch(InvalidDataException){return false;}
            finally{if(!accepted)map.PreferBalancedBsp=false;}
        }
        bool Try(Map m){
            if(!WithinLimits(m)){
                failure="Reality Engine map capacity exceeded. "+Counts(m)+". Limits are 205 sectors, 1118 linedefs and 1056 vertices including BSP splits.";
                return false;
            }
            try{
                rom.Validate(m);
                PwadCompatibility.ValidateTeleports(m);
                var info=NativeCompiler.Measure(rom,m);
                if(info.Vertices>1056||info.Segments>2438){
                    failure="After BSP splitting the level needs "+info.Vertices+" / 1056 vertices and "+info.Segments+" / 2438 segments.";
                    return false;
                }
                if(info.RenderBytes>info.RenderBudget){failure=info.RenderLimit;return false;}
                return TrySingleBlock(m,info)||Place(m,info);
            }catch(InvalidDataException ex){failure=ex.Message;return false;}
        }
        bool userEdited;
        Map Accept(Map source,Map result,string detail){
            int mode=PwadViewTrim.Get(options.ReduceViewStrips,result.SourceMarker);
            if(mode>0){
                if(userEdited||options.FitScope==PwadFitScope.ObjectsOnly){
                    report.Add("FIT Kept the layout to preserve saved edits or the objects-only setting.");
                }else{
                    int count;
                    var reduced=PwadViewTrim.Preview(result,mode,out count);
                    if(reduced!=null){
                        var originalInfo=Info;
                        var limited=StorageLimited;
                        reduced.ExpandedGroups=reduced.SpareDataSlot=reduced.ExtraGeometrySlot=0;
                        if(Try(reduced)){
                            int removed=result.Walls.Count-reduced.Walls.Count;
                            result=reduced;Fitted=true;ReducedViewStrips=count;ViewMode=mode;
                            report.Add("FIT "+result.SourceMarker+" "+PwadViewTrim.Describe(mode,count)+". "+
                                "Removed "+removed+" internal boundaries. "+PwadViewTrim.Effect(mode));
                        }else{
                            Info=originalInfo;StorageLimited=limited;
                            report.Add("FIT Kept original surfaces because the alternative failed the native checks. "+failure);
                        }
                    }else report.Add("FIT No eligible surfaces found. Original surfaces kept.");
                }
            }
            if(!userEdited)PwadWallRepair.Apply(result,report);
            if(detail!=null){
                Fitted=true;
                report.Add("FIT "+source.Name+" before "+Counts(source)+". After "+Counts(result)+".");
                report.Add("FIT "+detail);
            }
            if(options.Has(PwadRomFixes.LongWalls)&&!rom.IsModified&&PwadProjection.Count(result)>0){
                if(!result.ExtendedProjection)Fitted=true;
                result.ExtendedProjection=true;
                report.Add("Storage requested one extended scale table for long sight lines, shared by the campaign.");
            }
            if((result.ExpandedGroups&1)!=0)report.Add("Storage placed geometry in an extra Super FX bank, keeping the other map slots available.");
            if((result.ExpandedGroups&2)!=0)report.Add("Storage placed sector, object and collision tables in an extra Super FX bank with "+ExpandedLevelSpace.ObjectsReserve+" bytes for future object edits.");
            if(result.ExtraGeometrySlot!=0)report.Add("Storage joined two unused geometry blocks in the same bank.");
            if(result.SpareDataSlot!=0)report.Add("Storage moved sector, object and collision tables into a separate free geometry block.");
            if(Info.Compacted)report.Add("Optimized the BSP display list by comparing alternative partitions before reducing any more geometry.");
            if(result.PreferBalancedBsp)report.Add("Storage used a balanced BSP to fit a single native slot without reducing the layout.");
            if(Info.Balanced)report.Add("Rebuilt the BSP with balanced splits. Depth "+Info.TreeDepth+" / 63.");
            return result;
        }
        Map Fit(Map source,Action<string> progress){
            if(progress!=null)progress("Sharing matching static sector records");
            var simple=PwadGeometryFit.Copy(source);
            PwadGeometryFit.Share(simple,0);
            if(Try(simple)){
                SharedMatchingSectors=true;
                return Accept(source,simple,"Shared matching static sectors. No height or color rounding.");
            }
            PwadGeometryFit.Share(simple,1);
            if(Try(simple))return Accept(source,simple,"Grouped matching static surfaces, including different light levels.");
            PwadGeometryFit.Share(simple,2);
            if(Try(simple))return Accept(source,simple,"Grouped static sectors of equal height. Lighting and flat colors may differ.");
            // Before relaxing the constraints on dynamic surfaces, try
            // closing high, unreachable decoration without filling ledges
            // that a player can reach by running over a gap.
            // High detail reserves two renderer contexts in map SRAM.
            // Only if every ordinary fit failed, try a shifted step grid
            // and progressively fold short edges on a fresh copy.
            bool high=NativeBuildInfo.Capacity(rom)<NativeBuildInfo.RenderCapacity;
            int[] stages=high?new[]{0,1,2,2,3,4,4}:new[]{0,1,2,2,3,4};
            for(int pass=0;pass<stages.Length;pass++){
                int stage=stages[pass];
                bool corners=pass==6;
                bool trimWindows=pass==3||stage==4;
                if(progress!=null)progress("Simplifying static detail and measuring native geometry, pass "+(pass+1)+" / "+stages.Length);
                var basis=PwadGeometryFit.Copy(source);
                if(stage==1)PwadGeometryFit.SolidTrim(basis,128);
                if(stage>=2)PwadGeometryFit.Islands(basis,trimWindows);
                if(stage>0)PwadGeometryFit.Steps(basis,stage==1?24:48,corners?16:0);
                int style=Math.Max(1,stage);
                PwadGeometryFit.Join(basis,0,65535,style);
                if(stage>0){
                    PwadGeometryFit.Join(basis,24,65535,style);
                    PwadGeometryFit.Join(basis,24,65535,style);
                }
                for(int i=0;i<3;i++)PwadGeometryFit.Share(basis,i);
                if(basis.Sectors.Count>205)continue;
                PwadGeometryFit.Straighten(basis,0,1);
                int[] limits=corners?new[]{16,48,80,96,112,128}:stage==0?new[]{0}:stage==1?new[]{0,8,16}:stage==2?new[]{0,12,16,24,32}:stage==3?new[]{16,24,32}:new[]{24,32,40,48,56,64,72,80,96,112,128};
                foreach(int tolerance in limits){
                    if(tolerance>80&&!high)break;
                    var next=tolerance==0?basis:PwadGeometryFit.Copy(basis);
                    if(tolerance!=0){
                        PwadGeometryFit.Weld(next,tolerance,stage==4?2:1);
                        PwadGeometryFit.Straighten(next,tolerance,stage==4?2:1);
                    }
                    if(corners){
                        basis=next;
                        if(tolerance<96)continue;
                        next.PreferCornerBsp=true;
                        if(progress!=null)progress("Fitting high-detail SRAM with corner dividers, "+tolerance+" unit limit");
                    }
                    if(!Try(next))continue;
                    int gaps=0;
                    if(stage>=2){
                        // This pass changes only vertex positions. The new
                        // BSP and block grid must still pass every budget.
                        var adjusted=PwadGeometryFit.Copy(next);
                        adjusted.ExpandedGroups=adjusted.SpareDataSlot=adjusted.ExtraGeometrySlot=0;
                        gaps=PwadRunGaps.Apply(adjusted);
                        if(gaps!=0){
                            if(Try(adjusted))next=adjusted;
                            else gaps=0; // keep the already measured version
                        }
                    }
                    string detail="Merged plain surfaces and aligned wall finishes. Heights, flats and lighting can differ.";
                    if(stage>0)detail+=" Simplified steps and decorative ledges.";
                    if(trimWindows)detail+=" Some unreachable high windows can become solid walls.";
                    if(tolerance>0)detail+=" Straightened corners and joined short edges (local tolerance "+tolerance+" units).";
                    if(corners)detail+=" Used a shifted step grid and successive edge passes. The BSP also tests dividers between existing corners.";
                    if(gaps!=0)detail+=" Shortened "+gaps+" running gaps between high ledges by up to 16 units to reduce frame-dependent falls.";
                    if(stage>=3)detail+=" Check moving floors and doors in play.";
                    if(stage==4)detail+=" Extensive simplification can open one-way drops or reshape moving surfaces. Check routes, lifts and staircases.";
                    return Accept(source,next,detail);
                }
            }
            return null;
        }
        public Map Plan(Map map,bool edited,bool draft,Action<string> progress){
            Info=null;Fitted=false;StorageLimited=false;SharedMatchingSectors=false;ViewMode=ReducedViewStrips=0;userEdited=edited;
            int first=Order().DefaultIfEmpty(-1).First();
            Bin.Require(first>=0,"No remaining ROM slot for "+map.Name+".");
            // Measure against a known row before assigning an empty one.
            map.Slot=expanded!=null&&expanded.JoinBanks?rom.Project.Maps[0].Slot:first;map.ExpandedGroups=map.SpareDataSlot=map.ExtraGeometrySlot=0;
            // A saved level edit supplies geometry, never permission to
            // enable a campaign-wide engine change in a new import.
            map.ExtendedProjection=false;map.GroupSight=false;
            bool allow=options.FitOversized&&!edited;
            if(!edited&&expanded!=null&&options.CompactExpandedGrids){
                map.CompactGrid=true;
                report.Add("Storage requested a compact collision grid for "+map.SourceMarker+".");
            }
            if(allow&&options.FitScope!=PwadFitScope.LayoutOnly){
                int before=report.Count;
                PwadObjectFit.Apply(map,report);
                Fitted=report.Count!=before;
            }
            if(allow&&options.FitScope!=PwadFitScope.ObjectsOnly)Fitted|=PwadCompatibility.CenterIfNeeded(map,report);
            if(Try(map))return Accept(map,map,null);
            string initial=failure;
            bool needsObjects=allow&&options.FitScope==PwadFitScope.LayoutOnly&&
                (PwadObjectFit.Peak(map,true)>PwadObjectFit.Mobile||PwadObjectFit.Peak(map,false)>PwadObjectFit.Fixed);
            if(allow&&!needsObjects&&options.FitScope!=PwadFitScope.ObjectsOnly){
                var result=Fit(map,progress);
                if(result!=null)return result;
            }
            if(draft&&WithinLimits(map)&&(expanded==null||!expanded.JoinBanks)){
                if(!userEdited)PwadWallRepair.Apply(map,report);
                GeometryTools.ValidateDraft(map);
                report.Add(map.Name+" saved as a draft. Resolve native build limits before exporting. "+initial);
                return map;
            }
            string advice=edited?" Saved editor geometry is never reduced automatically.":
                !allow?" Try Optimization > Concessions > Fit oversized maps or automatic optimization in Maps.":
                needsObjects?" Layout only keeps all objects. Allow object changes or edit the population.":
                options.FitScope==PwadFitScope.ObjectsOnly?" Objects only keeps the imported layout. Allow layout changes or simplify the map.":
                " Fit oversized maps could not meet all limits. "+(failure==initial?"":failure);
            throw new InvalidDataException(map.Name+" - "+initial+advice);
        }
        public void Reserve(Map map){
            if(expanded!=null&&Info!=null)expanded.Reserve(map,Info);
            available.Remove(map.Slot);
            if(map.SpareDataSlot>0)available.Remove(map.SpareDataSlot);
            if(map.ExtraGeometrySlot!=0)available.Remove(CampaignDataSpace.Block(map.ExtraGeometrySlot));
        }
    }
}
