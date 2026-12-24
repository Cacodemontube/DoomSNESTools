using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DoomSNESed {
    // Candidate replacements within a sound family for newly matched parts.
    // These are intact, retail BRR samples. Never change a drum assignment,
    // a bank-local variant, a muted part or an explicitly prioritized part.
    internal static class MusicSmallerInstruments {
        static int Related(int patch){
            switch(patch){
                case 52:case 57:case 61:case 73:case 74:case 87:case 93:return 90; // strings -> violin
                case 44:case 72:case 78:case 96:case 97:return 51; // electric guitars
                case 53:case 58:case 62:return 45; // bass
                case 54:case 80:return 92; // synth leads
                case 59:case 89:return 66; // struck/plucked
                default:return 0;
            }
        }
        internal sealed class Choice {
            internal MusicSettings Settings;
            internal string Report;
            internal int Count;
        }
        internal static IEnumerable<Choice> Options(ImportedMusic input,MusicSettings settings){
            if(settings.SourceRom==null||settings.SampleQuality!=0||!settings.CompactSamples||
               settings.PatchAliases!=null||settings.Assignments.Any(x=>x.SourceBank!=0))yield break;
            var available=new HashSet<int>(MusicLibrary.All(settings.SourceRom).Select(instrument=>instrument.Id));
            var sources=settings.Assignments.Where(x=>!x.Mute).GroupBy(x=>x.Patch)
                .Where(g=>Related(g.Key)!=0&&available.Contains(Related(g.Key))&&
                    g.All(x=>x.Channel!=9&&x.Priority==0&&x.Transpose==0))
                .Select(g=>g.Key).OrderBy(n=>n).ToArray();
            if(sources.Length==0)yield break;
            var families=sources.Select(x=>Related(x)).Distinct().ToArray();
            var json=ProjectJson.Create();
            string pristine=json.Serialize(settings);
            foreach(int mask in Enumerable.Range(1,(1<<families.Length)-1)
                .OrderBy(value=>families.Where((id,i)=>(value&(1<<i))!=0).Count())){
                var family=families.Where((id,i)=>(mask&(1<<i))!=0).ToArray();
                var change=sources.Where(x=>family.Contains(Related(x))).ToArray();
                var mapping=json.Deserialize<MusicSettings>(pristine);
                foreach(var a in mapping.Assignments)if(!a.Mute&&change.Contains(a.Patch))a.Patch=Related(a.Patch);
                MusicSampleQuality.PrepareLimits(input,mapping);
                try{MusicLibrary.Prepare(settings.SourceRom,mapping);}
                catch(InvalidDataException){continue;} // An optional bank may be absent from a modified ROM.
                if(mapping.Origin>=settings.Origin)continue;
                MusicPitchCalibration.Prepare(settings.SourceRom,input,mapping);
                string replacements=string.Join(", ",change.Select(x=>x+" "+NativeVoicing.Name(x)+" -> "+
                    Related(x)+" "+NativeVoicing.Name(Related(x))).ToArray());
                yield return new Choice{Settings=mapping,Count=family.Length,
                    Report="Smaller native instruments: "+replacements+". Recovered "+
                        (settings.Origin-mapping.Origin)+" SPC bytes at original BRR quality. See Instruments for the resulting assignments."};
            }
        }
    }
}
