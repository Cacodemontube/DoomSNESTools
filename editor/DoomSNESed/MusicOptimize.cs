using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    public static class MusicOptimize {
        static int Room(MusicReplacement song){return 0xb490-song.Settings.Origin;}
        static int Over(MusicReplacement song){return song.Sequence.Length-Room(song);}
        static MusicReplacement Ready(MusicReplacement result,int v,int budget,ImportedMusic input){
            result.VoiceBudget=budget;
            result.Report+="\r\nAuto fit kept "+result.Seconds.ToString("0.00")+" of "+input.Seconds.ToString("0.00")+
                " seconds. "+(result.Seconds<input.Seconds?"Duration capped by the song limit.":"Full length retained.")+
                " Voice budget "+v+" / "+budget+". "+(-Over(result))+" sequence bytes free in SPC memory.";
            return result;
        }
        // Try the real encoder. Sample packing, pattern calls and voice
        // assignment all affect the result, so note count is a poor proxy.
        sealed class Trial {
            internal MusicClock Clock;
            internal MusicFullLength Plan;
            internal MusicReplacement Song;
            internal int Extra {get{return Over(Song);}}
        }
        static MusicReplacement Smaller(ImportedMusic input,string map,int voices,double duration,bool loop,
                                         MusicSettings settings,List<Trial> original,List<Trial> combined){
            // Shortlist complete, measured arrangements. Try the fewest
            // instrument families first. Match quality is more important
            // than unused space once every passage fits.
            var measured=original.Concat(combined).OrderBy(t=>t.Song.Sequence.Length).ToList();
            int need=measured.First().Song.Sequence.Length;
            BuildProgress.Step(66,"Comparing original SNES instruments","Checking smaller samples in the same family at original quality");
            foreach(var option in MusicSmallerInstruments.Options(input,settings)){
                var candidate=option.Settings;
                int capacity=0xb490-candidate.Origin;
                if(capacity+96<need)continue;
                foreach(var choice in measured.Where(t=>t.Song.Sequence.Length<=capacity+96)
                    .OrderBy(t=>t.Plan==null?0:1).ThenBy(t=>t.Song.Sequence.Length).Take(4)){
                    var result=MusicImport.Score(input,map,voices,duration,loop,candidate,choice.Clock,
                        choice.Plan==null?null:new MusicFullLength());
                    if(Over(result)>0)continue;
                    if(candidate.VelocitySteps==1){
                        foreach(int steps in new[]{8,4,2}){
                            candidate.VelocitySteps=steps;
                            var expressive=MusicImport.Score(input,map,voices,duration,loop,candidate,
                                choice.Clock,choice.Plan==null?null:new MusicFullLength());
                            if(Over(expressive)<=0){result=expressive;break;}
                            candidate.VelocitySteps=1;
                        }
                    }
                    result.Report+="\r\n"+option.Report;
                    return result;
                }
            }
            return null;
        }
        static MusicReplacement Arrange(ImportedMusic input,string map,int voices,double duration,bool loop,
                                         MusicSettings settings,List<Trial> original,bool smaller,bool allowThinning){
            var trials=new List<Trial>();
            Func<MusicClock,int,int[],Trial> test=(clock,percent,omit)=>{
                var filter=new MusicFullLength{Percent=percent,Omit=omit};
                BuildProgress.Step(66,"Fitting the entire score",percent+"% target per passage, "+
                    omit.Length+" optional samples left out, original note timeline and sample quality");
                var check=new Trial{Clock=clock,Plan=filter,
                    Song=MusicImport.Score(input,map,voices,duration,loop,settings,clock,filter)};
                trials.Add(check);return check;
            };
            var empty=new int[0];
            foreach(var item in original.OrderBy(x=>x.Extra)){
                var folded=test(item.Clock,100,empty);
                if(folded.Extra<=0)return folded.Song;
            }
            if(smaller){
                var adjusted=Smaller(input,map,voices,duration,loop,settings,original,trials);
                if(adjusted!=null)return adjusted;
            }
            if(!allowThinning)return null;
            // Consider infrequent parts before reducing note density. A few
            // quiet notes may be the only users of an entire BRR waveform.
            var basic=trials.OrderBy(t=>t.Extra).First();
            foreach(var omit in basic.Plan.Options){
                var option=test(basic.Clock,100,omit);
                if(option.Extra<=0&&option.Plan.Loss<.015)break;
            }
            Func<Trial,bool> acceptable=t=>t.Extra<=0&&t.Plan.Retained>=.30*(t.Plan.Admitted-t.Plan.Unisons);
            if(!trials.Any(acceptable)){
                var starts=trials.OrderBy(t=>t.Plan.Loss+Math.Max(0,t.Extra)*.72/t.Song.Sequence.Length).Take(2).ToList();
                foreach(var choice in starts){
                    int lo=30,hi=99;
                    for(int i=0;i<7&&lo<=hi;i++){
                        int percent=i==0?Math.Max(lo,Math.Min(hi,100*Room(choice.Song)/choice.Song.Sequence.Length)):(lo+hi)/2;
                        var trial=test(choice.Clock,percent,choice.Plan.Omit);
                        if(trial.Extra<=0)lo=percent+1;else hi=percent-1;
                    }
                }
            }
            return trials.Where(acceptable).OrderBy(t=>t.Plan.Loss).ThenByDescending(t=>t.Plan.Retained)
                .Select(t=>t.Song).FirstOrDefault();
        }
        public static MusicReplacement Fit(ImportedMusic input,string map,int voices,double seconds,bool loop,
                                           MusicSettings settings,bool allowVoiceReduction=false,bool keepEnding=true,bool smallerInstruments=false){
            var sourceRom=settings.SourceRom;var json=ProjectJson.Create();
            settings=json.Deserialize<MusicSettings>(json.Serialize(settings));settings.SourceRom=sourceRom;
            double duration=seconds>0?Math.Min(seconds,input.Seconds):input.Seconds;
            int minimum=allowVoiceReduction?1:voices;
            var primary=MusicClock.Choose(input,duration);
            var clocks=new[]{primary}.Concat(MusicClock.Alternatives(input,duration,primary))
                .Select(p=>Math.Abs(p.Rate-p.NativeRate)*duration>.5?p.Aligned():p).ToArray();
            var shortest=new List<Trial>();
            settings.Grid=50;
            bool single=input.Notes.Select(n=>n.Velocity).Distinct().Take(2).Count()<2;
            for(int v=voices;v>=minimum;v--){
                var original=new List<Trial>();
                foreach(int gain in single?new[]{8}:new[]{8,4,2,1}){
                    settings.VelocitySteps=gain;
                    foreach(var clock in clocks){
                        BuildProgress.Step(45,"Fitting music into SPC memory",v+" voices, "+gain+" velocity levels, "+
                            clock.NativeRate.ToString("0.###")+" Hz retail clock, full selected duration");
                        var song=MusicImport.Score(input,map,v,duration,loop,settings,clock);
                        if(Over(song)<=0)return Ready(song,v,voices,input);
                        if(gain==1||single){
                            var test=new Trial{Clock=clock,Song=song};
                            original.Add(test);
                            if(v==minimum)shortest.Add(test);
                        }
                    }
                }
                if(keepEnding){
                    var song=Arrange(input,map,v,duration,loop,settings,original,smallerInstruments,v==minimum);
                    if(song!=null)return Ready(song,v,voices,input);
                }
            }
            MusicReplacement best=null;
            foreach(var clock in shortest.OrderBy(t=>t.Extra).Take(2).Select(t=>t.Clock)){
                double lo=best==null?0:best.Seconds,hi=duration;
                for(int i=0;i<18&&hi-lo>.5/clock.Rate;i++){
                    BuildProgress.Step(70+i,"Finding a duration that fits","Size search "+(i+1)+" / 18, preserving note density");
                    double mid=(lo+hi)/2;
                    var song=MusicImport.Score(input,map,minimum,mid,loop,settings,clock);
                    if(Over(song)<=0){lo=mid;best=song;}else hi=mid;
                }
            }
            Bin.Require(best!=null&&best.Seconds>=1,"The score cannot fit the selected instrument bank. Try a shorter selection or fewer samples.");
            best.VoiceBudget=voices;
            best.Report+="\r\nAuto fit: "+minimum+" / "+voices+" voice budget; shortened from "+duration.ToString("0.0")+
                " to "+best.Seconds.ToString("0.0")+" seconds to fit SPC memory. "+
                (allowVoiceReduction?"Voice reduction was allowed.":"Requested voice budget retained.")+
                (keepEnding?" Keeping the entire timeline would lose too many notes.":" Whole-song simplification is off.")+
                " Ending loops/stops as selected.";
            return best;
        }
    }
}



