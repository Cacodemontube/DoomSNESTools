using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace DoomSNESed {
    // All candidates have passed the native map checks. Try a smaller
    // version only when a whole selection cannot be placed unchanged.
    internal static class PwadBatchFit {
        internal sealed class Choice {
            public LevelRecommendation Review;
            public PwadBankLayout.Row Row;
            public NativeBuildInfo Info;
            public int Profile;
            public Choice(LevelRecommendation review,Map map,NativeBuildInfo info,int profile=0){
                Review=review;Profile=profile;Info=info;Row=new PwadBankLayout.Row(map,info);
            }
        }
        // Only used to try to fit another map after ordinary layouts
        // have been measured. Rebuild from the unsimplified candidate so
        // failed trials and previous optimizations cannot accumulate loss.
        static void Condense(Map m,int detail){
            PwadGeometryFit.SolidTrim(m,128);
            PwadGeometryFit.Steps(m,48,16);
            int style=detail==5?2:3;
            PwadGeometryFit.Join(m,0,65535,style,true);
            PwadGeometryFit.Join(m,24,65535,style,true);
            PwadGeometryFit.Join(m,24,65535,style,true);
            PwadGeometryFit.Share(m,0);
            PwadGeometryFit.Straighten(m,0,1);
            int[] distances=detail==5?new[]{12,48}:detail==6?new[]{12,32,64}:new[]{12,32,48,64,80,96};
            foreach(int n in distances){
                PwadGeometryFit.Weld(m,n,1);
                PwadGeometryFit.Straighten(m,n,1);
            }
        }
        internal static Choice Alternative(Rom rom,LevelRecommendation review,int profile){
            int detail=profile%10;
            bool storage=profile>=10;
            if(profile<=0||profile>17||profile<10&&detail>4||review.Edited||review.ViewMode>0)return null;
            var source=review.Result;
            var m=PwadGeometryFit.Copy(source);
            m.PreferBalancedBsp=false;m.PreferStorageBsp=storage;
            if(storage)m.CompactGrid=true;
            if(detail>=5)m.PreferCornerBsp=true;
            if(detail>=1&&detail<=4){
                if(detail>=2){
                    PwadGeometryFit.SolidTrim(m,128);
                    PwadGeometryFit.Steps(m,24,0);
                }
                if(detail>=3){
                    PwadGeometryFit.Join(m,0,65535,1);
                    PwadGeometryFit.Join(m,24,65535,1);
                }
                PwadGeometryFit.Share(m,0);
                int tolerance=detail==1?0:detail==2?8:detail==3?16:32;
                if(tolerance!=0)PwadGeometryFit.Weld(m,tolerance,1);
                PwadGeometryFit.Straighten(m,tolerance,1);
            }else if(detail>=5)Condense(m,detail);
            if(detail!=0){
                if(m.Walls.Count>=source.Walls.Count&&m.Sectors.Count>=source.Sectors.Count&&
                    m.Vertices.Count>=source.Vertices.Count)return null;
                if(detail>=3)PwadRunGaps.Apply(m);
                if(m.Things.Count!=source.Things.Count||m.Walls.Count(w=>w.Type!=0)!=source.Walls.Count(w=>w.Type!=0))return null;
                PwadWallRepair.Apply(m,new List<string>());
            }
            rom.Validate(m);PwadCompatibility.ValidateTeleports(m);
            var info=NativeCompiler.Measure(rom,m);
            if(info.Vertices>1056||info.Segments>2438||info.RenderBytes>info.RenderBudget||
                info.GeometryBytes>65520||info.DataBytes+PwadBankLayout.ObjectsReserve>65520)return null;
            if(PwadProjection.Count(m)==0)m.ExtendedProjection=false;
            return new Choice(review,m,info,profile);
        }
        internal static void Apply(Choice c,List<string> log){
            var review=c.Review;
            if(c.Profile>0){
                var old=review.Info;
                int detail=c.Profile%10;
                review.CompactLayout=c.Profile;
                review.StorageLimited=true;review.GeometryChanged=true;
                review.ViewSurvey=null;
                log.Add("FIT "+review.Name+" uses a compact layout to retain more maps: "+
                    (old.GeometryBytes+old.DataBytes)+" to "+(c.Info.GeometryBytes+c.Info.DataBytes)+" bytes. "+
                    (c.Profile>=10?"Used a smaller BSP. ":"")+
                    (detail==0?"No authored geometry removed.":detail==1?"Shared identical sectors and straightened matching lines.":
                    detail==2?"Simplified steps, shelves and short edges.":
                    detail<5?"Combined plain surfaces, steps and short edges. Check heights, lighting and textures.":
                    "Extra campaign fitting merged surfaces and reshaped static edges up to "+
                    (detail==5?48:detail==6?64:96)+" units per pass. Check stairs, doors, sight lines and textures.")+
                    " Object counts and actions retained. Check movement, exits and combat in game.");
            }
            review.Info=c.Info;review.Result=c.Row.Level;
            c.Info.GeometryCapacity=c.Row.GeometryBytes-PwadBankLayout.Header;
            c.Info.DataCapacity=c.Row.DataBytes-PwadBankLayout.Header;
        }
        internal static Choice Restore(Rom rom,LevelRecommendation review,ConversionOptions options){
            int profile;
            if(!review.Edited&&review.ViewMode==0&&options.FitOversized&&options.FitScope!=PwadFitScope.ObjectsOnly&&
                options.CompactLayouts!=null&&options.CompactLayouts.TryGetValue(review.Name,out profile)&&
                (!options.PreferMapDetail||profile<=14)){
                var candidate=Alternative(rom,review,profile);
                Bin.Require(candidate!=null,"The compact layout for "+review.Name+" changed. Optimize this selection again.");
                return candidate;
            }
            return new Choice(review,review.Result,review.Info);
        }
    }
}
