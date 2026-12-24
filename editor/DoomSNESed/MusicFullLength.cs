using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // Optional last resort after the timing and pattern passes. Work only
    // on admitted tick copies, so applying new priorities starts from the
    // original file again. No sample rate, pitch or assignment edits.
    internal sealed class MusicFullLength {
        sealed class Event {
            internal MusicNote Note;
            internal int Sound,Key,Priority;
            internal double Weight;
            internal bool Pitched,Protected,Unison;
        }
        internal int Percent=100,Admitted,Unisons,Retained;
        internal int[] Omit=new int[0];
        internal double Loss;
        internal List<int[]> Options=new List<int[]>();
        internal string Detail;
        static bool Core(MusicNote n){
            return n.Channel==9?(n.Key==35||n.Key==36||n.Key==38||n.Key==40):n.Program>=32&&n.Program<40;
        }
        static Event Describe(MusicNote n,MusicSettings settings,HashSet<int> sensitive,double rate){
            var a=settings.Assignments.FirstOrDefault(x=>x.Channel==n.Channel&&x.Program==n.Program&&(x.Key<0||x.Key==n.Key));
            int patch=a==null?-1:MusicVariantPacking.Patch(settings,a);
            int key=a==null?n.Key:Math.Max(0,Math.Min(127,NativeVoicing.Pitch(n,a.Patch)+a.Transpose));
            double length=(n.End-n.Start)/rate;
            int priority=a==null?0:a.Priority;
            return new Event{Note=n,Sound=patch,Key=key,Priority=priority,Pitched=sensitive.Contains(n.Channel),
                Weight=60+priority*36+Math.Min(.8,length)*58+n.Velocity*.75+
                    (Core(n)?42:n.Channel==9?-14:12)+(sensitive.Contains(n.Channel)?25:0)};
        }
        // Keep the strongest rendition of a pitch. With independently
        // controlled bends or stop events, equal note numbers alone are
        // insufficient to prove that the two sounds follow one another.
        static void Doubles(Event[] events){
            var live=new Dictionary<int,Event>();
            foreach(var e in events){
                var n=e.Note;
                if(e.Sound<0||e.Pitched||n.HardStop)continue;
                int id=n.Channel==9?65536+e.Sound*128+n.Key:e.Sound*128+e.Key;
                Event previous;
                if(live.TryGetValue(id,out previous)&&n.Start-previous.Note.Start<=1&&n.Start<previous.Note.End&&
                   (Math.Abs(n.End-previous.Note.End)<=1||n.End-n.Start<=1||previous.Note.End-previous.Note.Start<=1)){
                    var weaker=e.Weight<=previous.Weight?e:previous;
                    if(!weaker.Protected&&weaker.Priority<=0){
                        weaker.Unison=true;
                        if(weaker==e)continue;
                    }
                }
                live[id]=e;
            }
        }
        internal int CombinedBefore;
        internal IEnumerable<MusicNote> DistinctAttacks(ImportedMusic input,MusicSettings settings,
                                                         IEnumerable<MusicNote> notes,double rate){
            var sensitive=new HashSet<int>((input.PitchBends??new List<MusicPitchBend>()).Select(x=>x.Channel));
            foreach(var stop in MusicSoundStops.Read(input))sensitive.Add(stop.Channel);
            var events=notes.Select(n=>Describe(n,settings,sensitive,rate)).ToArray();
            if(events.Length==0)return events.Select(x=>x.Note);
            events[0].Protected=true;
            events.OrderByDescending(x=>x.Note.End).ThenByDescending(x=>x.Weight).First().Protected=true;
            events.First(x=>x.Note.Start==events[events.Length-1].Note.Start).Protected=true;
            Doubles(events);
            CombinedBefore=events.Count(x=>x.Unison);
            return events.Where(x=>!x.Unison).Select(x=>x.Note);
        }
        static string Patches(IEnumerable<int> patches){
            return string.Join(", ",patches.OrderBy(p=>p).Select(p=>p.ToString()).ToArray());
        }
        internal List<MusicNote>[] Choose(ImportedMusic input,MusicSettings settings,List<MusicNote>[] voices,double rate){
            var sensitive=new HashSet<int>((input.PitchBends??new List<MusicPitchBend>()).Select(x=>x.Channel));
            foreach(var stop in MusicSoundStops.Read(input))sensitive.Add(stop.Channel);
            var events=voices.SelectMany(x=>x).Select(n=>Describe(n,settings,sensitive,rate))
                .OrderBy(x=>x.Note.Start).ThenByDescending(x=>x.Weight).ToArray();
            Admitted=events.Length;
            if(Admitted==0)return voices;
            events[0].Protected=true;
            events.OrderByDescending(x=>x.Note.End).ThenByDescending(x=>x.Weight).First().Protected=true;
            events.First(x=>x.Note.Start==events[events.Length-1].Note.Start).Protected=true;
            Doubles(events);
            var single=events.Where(x=>!x.Unison).ToArray();
            Unisons=Admitted-single.Length;
            // Keep the contour of a chord and at least one attack in every
            // occupied second. Never keep a long duration by padding silence.
            foreach(var chord in single.Where(x=>x.Note.Channel!=9).GroupBy(x=>x.Note.Start)){
                chord.OrderByDescending(x=>x.Note.Key).First().Weight+=36;
                chord.OrderBy(x=>x.Note.Key).First().Weight+=20;
            }
            var slices=single.GroupBy(x=>(int)(x.Note.Start/rate)).Select(g=>g.ToList()).ToList();
            var candidates=single.GroupBy(x=>x.Sound)
                .Where(g=>g.Key>=0&&g.Count()<=single.Length*.16&&
                    !g.Any(x=>x.Protected||x.Priority>0||Core(x.Note)||x.Pitched||
                        (x.Note.Channel!=9&&g.Count()>single.Length*.035)))
                .OrderBy(g=>g.Sum(x=>Math.Max(1,x.Weight))).Select(g=>g.Key).Take(4).ToArray();
            if(settings.SourceRom!=null&&settings.CompactSamples){
                // Try combinations too. The sparsest patch can be tiny
                // while another patch with a few more attacks owns 3 KiB.
                for(int bit=1;bit<1<<candidates.Length;bit++){
                    int[] skip=candidates.Where((id,i)=>(bit&(1<<i))!=0).ToArray();
                    if(slices.All(set=>set.Any(x=>!skip.Contains(x.Sound))))Options.Add(skip);
                }
            }
            // Protect a representative attack for each remaining source
            // part, including parts the user marked as high priority.
            foreach(var part in single.Where(x=>!Omit.Contains(x.Sound)).GroupBy(x=>new{
                x.Note.Channel,x.Note.Program,Drum=x.Note.Channel==9?x.Note.Key:-1})){
                part.OrderByDescending(x=>x.Weight).First().Protected=true;
            }
            var kept=new HashSet<MusicNote>();
            foreach(var part in slices){
                var ranked=part.Where(x=>!Omit.Contains(x.Sound)).OrderByDescending(x=>x.Protected)
                    .ThenByDescending(x=>x.Weight).ToList();
                int count=Math.Max(Math.Max(1,ranked.Count(x=>x.Protected)),(ranked.Count*Percent+50)/100);
                for(int i=0;i<count;i++)kept.Add(ranked[i].Note);
            }
            Retained=kept.Count;
            Loss=single.Where(x=>!kept.Contains(x.Note)).Sum(x=>Math.Max(1,x.Weight))/
                 single.Sum(x=>Math.Max(1,x.Weight));
            string silent=Patches(single.Where(x=>x.Sound>=0).Select(x=>x.Sound).Except(single.Where(x=>kept.Contains(x.Note)).Select(x=>x.Sound)));
            Detail="Whole-song fit combined "+CombinedBefore+" doubled notes before allocating voices. Kept "+Retained+" / "+Admitted+" admitted notes. Combined "+Unisons+
                   " doubled notes and omitted "+(single.Length-Retained)+" lower-priority notes."+
                   (silent.Length==0?"":" Omitted sample IDs: "+silent+".")+
                   " Source notes and assignments remain editable. Sample quality unchanged.";
            return voices.Select(v=>v.Where(kept.Contains).ToList()).Where(v=>v.Count>0).ToArray();
        }
    }
}
