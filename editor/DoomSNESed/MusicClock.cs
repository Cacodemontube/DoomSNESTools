using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
    public sealed class MusicClock {
        public double Rate=MusicImport.TickRate;public int Tempo=255;
        public double NativeRate {get{return 50.0*Tempo/256;}}
        internal bool AlignToNative;
        internal MusicClock Aligned(){
            return new MusicClock{Rate=Rate,Tempo=Tempo,AlignToNative=true};
        }
        // Keep repeated beats together. Correct fractional tempo rounding
        // on the cumulative grid, never separately on each interval. Mapping
        // tick numbers instead of seconds keeps equal events simultaneous
        // and cannot reverse adjacent notes, even for a negative correction.
        public int Tick(double seconds){
            double grid=Math.Round(seconds*Rate,MidpointRounding.AwayFromZero);
            return (int)(AlignToNative?Math.Round(grid*NativeRate/Rate,MidpointRounding.AwayFromZero):grid);
        }
        static double Error(double[] times,double rate){return Math.Sqrt(times.Sum(t=>{double e=Math.Round(t*rate)/rate-t;return e*e;})/times.Length);}
        // Use the retail FA tempo accumulator. A regular beat should span an
        // integer number of score ticks instead of alternating short/long gaps
        // on an unrelated 50 Hz grid. Irregular scores keep the finest clock.
        // A MIDI tempo header may describe only the first bar, and a MUS
        // file has no beats-per-minute field. Compare repeated onset gaps at
        // several distances, including longer phrases. Keep just a few good
        // alternatives. They all run on the stock tempo accumulator with the
        // same drift tolerance as the regular beat-alignment pass.
        internal static IEnumerable<MusicClock> Alternatives(ImportedMusic input,double duration,MusicClock primary){
            var times=input.Notes.Where(n=>n.Start<duration&&n.Velocity>0)
                .Select(n=>n.Start).Distinct().OrderBy(x=>x).ToArray();
            if(times.Length<12)yield break;
            var gaps=new List<double>();
            int skip=Math.Max(1,times.Length/256);
            for(int i=0;i<times.Length;i+=skip)foreach(int j in new[]{1,3,8,24,64,160}){
                if(i+j>=times.Length)break;
                double length=times[i+j]-times[i];
                if(length>.025&&length<24)gaps.Add(length);
            }
            if(gaps.Count==0)yield break;
            var candidates=new List<Tuple<double,MusicClock>>();
            for(int tempo=144;tempo<=255;tempo++){
                double native=50.0*tempo/256;
                for(int trial=-6;trial<=6;trial++){
                    double rate=native*(1+trial*.000249);
                    if(rate>MusicImport.TickRate)continue;
                    double error=0;
                    foreach(double gap in gaps){
                        double phase=gap*rate;
                        error+=Math.Abs(phase-Math.Round(phase));
                    }
                    // Favor a finer clock when the grid match is similar.
                    double value=error/gaps.Count+.00045*(50-rate)+.0001*Math.Abs(trial);
                    candidates.Add(Tuple.Create(value,new MusicClock{Tempo=tempo,Rate=rate}));
                }
            }
            var ordered=candidates.OrderBy(p=>p.Item1).ToList();
            var tried=new List<double>{primary.Rate};
            foreach(var pair in ordered){
                var clock=pair.Item2;
                if(tried.Any(r=>Math.Abs(clock.Rate-r)<2.5))continue;
                tried.Add(clock.Rate);yield return clock;
                if(tried.Count==4)yield break;
            }
        }
        public static MusicClock Choose(ImportedMusic input,double duration){var result=new MusicClock();var starts=input.Notes.Where(n=>n.Velocity>0&&n.Start<duration).Select(n=>n.Start).Distinct().OrderBy(t=>t).ToArray();if(starts.Length<8)return result;
            int stride=Math.Max(1,starts.Length/2048);var times=starts.Where((t,i)=>i%stride==0).Take(2048).ToArray();double baseline=Error(times,result.Rate),best=baseline;var candidates=new HashSet<double>();
            if(input.QuarterSeconds>0)for(int ticks=4;ticks<=96;ticks++)candidates.Add(ticks/input.QuarterSeconds);
            // Also recognizes old saved projects and MUS, which have event
            // times but no explicit BPM metadata. No notes are moved off their
            // original absolute timeline before choosing this single clock.
            foreach(double gap in starts.Skip(1).Zip(starts,(a,b)=>a-b).Where(t=>t>=.03&&t<=2).Select(t=>Math.Round(t,7)).Distinct().Take(128))for(int ticks=1;ticks<=64;ticks++)candidates.Add(ticks/gap);
            foreach(double rate in candidates.Where(r=>r>=32&&r<=MusicImport.TickRate).OrderByDescending(r=>r)){int tempo=(int)Math.Round(rate*256/50);double actual=50.0*tempo/256;if(Math.Abs(actual/rate-1)>.0015)continue;double error=Error(times,rate);if(error<best-.0001){best=error;result.Rate=rate;result.Tempo=tempo;}}
            // Reject weak guesses. Tempo maps/rubato retain high resolution;
            // musical-grid adaptation must substantially improve onset accuracy.
            if(best+.0005>=baseline*.75)return new MusicClock();return result;
        }
    }
}
