using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace DoomSNESed {
    // rlsound2.a _RLSE4200 scans pairs (maximum volume, effect). rlsound3.a
    // provides 28 live programs. The last threshold is always the sentinel FF.
    internal static class DistanceSound {
        internal const int First=0xd78c,Last=0xd82e,Scale=0x19865b;
        internal static readonly int[] Fields={0,1,2,3,5};
        internal static readonly int[] Programs=Enumerable.Range(0,(Last-First)/6+1).Select(i=>First+6*i).ToArray();
        const string Prefix="sound.distance.";
        static readonly HashSet<string> Keys=new HashSet<string>(Programs.SelectMany(p=>Fields.Select(f=>Key(p,f))));
        internal static string Key(int program,int field){return Prefix+program+"."+field;}
        internal static bool Resolve(string key){return key!=null&&key.StartsWith(Prefix,StringComparison.Ordinal)&&Keys.Contains(key);}
        internal static bool IsEffect(string key){return Resolve(key)&&(key[key.Length-1]&1)!=0;}
        internal static bool Installed(byte[] image){
            // Signature of all 28 unmodified six-byte rlsound3 programs.
            // A sample-only change can leave every threshold at its default.
            if(ActorObjectTables.Hash(image,First&32767,Programs.Length*6)==0xeaca77bbu)return false;
            try{Verify(image);return true;}
            catch(System.IO.InvalidDataException){return false;}
        }
        internal static void Verify(byte[] data){
            NativeSoundRulesSettings.Validate(data);
            Bin.Require(Bin.Matches(data,0x573c,new byte[]{0xa0,0,0x3f,0xdf,0x23,0x1e,0xde,0xef,0xde,0x61,0x07,0xfa,0x13,0xef}),
                "The world sound selector differs from the supported USA routine.");
        }
        internal static void Validate(byte[] data,int pointer,int count){
            Bin.Require(EnemySounds.IsProgram(pointer),"Choose a world sound event.");
            int p=pointer&32767;
            Bin.Require(data[p]<data[p+2]&&data[p+2]<255&&data[p+4]==255&&
                data[p+1]<count&&data[p+3]<count&&data[p+5]<count,
                "Invalid sound ranges or missing effect in "+(EnemySound)pointer+".");
        }
        internal static int Get(EngineSettings settings,byte[] data,int pointer,int field,AddedSoundProject draft=null){
            int value=0;
            bool pending=settings.Values!=null&&settings.Values.TryGetValue(Key(pointer,field),out value);
            if(!pending)value=data[(pointer&32767)+field];
            if((field&1)!=0&&draft!=null)return pending?draft.MapReferenceEffect(value):draft.MapSourceEffect(value);
            return value;
        }
        internal static void Set(EngineSettings settings,byte[] data,int pointer,int field,int value,AddedSoundProject draft=null){
            Bin.Require(EnemySounds.IsProgram(pointer)&&Fields.Contains(field),"Choose a range or sample for this sound.");
            int baseline=data[(pointer&32767)+field];
            if((field&1)!=0){
                int count=draft==null?SoundChoiceCatalog.For(data).Count:107+draft.Slots.Count;
                Bin.Require(value>=0&&value<count,"Choose an installed or staged sound.");
                Bin.Require(draft==null||draft.ReferenceKeys==null||draft.ReferenceKeys.SequenceEqual(draft.Slots.Select(x=>x.Key)),
                    "Apply the sound slot changes before assigning effects.");
                if(draft!=null)baseline=draft.MapSourceEffect(baseline);
            }else{
                int low=field==0?value:Get(settings,data,pointer,0);
                int high=field==2?value:Get(settings,data,pointer,2);
                Bin.Require(low>=0&&low<high&&high<=254,"Far ends below Middle. Use increasing volume thresholds between 0 and 254.");
            }
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            string key=Key(pointer,field);
            if(value==baseline)settings.Values.Remove(key);else settings.Values[key]=value;
        }
        internal static int Volume(byte[] rom,int distance,int cutoff,int gain){
            if(distance>=cutoff)return -1;
            if(distance<254)return gain;
            int volume=(gain*2*(short)Bin.U16(rom,Scale+distance/2*3))>>16;
            Bin.Require(volume>=0&&volume<=255,"The native distance scaling table is outside its supported range.");
            return volume;
        }
        internal static void Apply(Rom rom,byte[] target){
            var settings=rom.Project.Engine;
            if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;
            Verify(rom.Bytes);Verify(target);
            int count=SoundChoiceCatalog.For(rom.Bytes).Count;
            var catalog=AddedSoundCatalog.Find(target);
            int available=catalog==null?107:107+catalog.Sounds.Length;
            var writes=new Dictionary<int,byte>();
            foreach(int pointer in Programs){
                if(!Fields.Any(f=>settings.Values.ContainsKey(Key(pointer,f))))continue;
                Validate(rom.Bytes,pointer,count);Validate(target,pointer,available);
                int p=pointer&32767;
                var row=Bin.Slice(target,p,6);
                foreach(int f in Fields){
                    int value;
                    if(!settings.Values.TryGetValue(Key(pointer,f),out value))continue;
                    Bin.Require(value>=0&&value<((f&1)!=0?available:255),"Invalid volume threshold or sound sample for "+(EnemySound)pointer+".");
                    row[f]=(byte)value;
                    writes[p+f]=(byte)value;
                }
                Bin.Require(row[0]<row[2],"Far volume must end below Middle for "+(EnemySound)pointer+".");
            }
            foreach(var pair in writes)if(target[pair.Key]!=pair.Value){target[pair.Key]=pair.Value;rom.Budget.EnginePatched++;}
        }
    }

    internal sealed class DistanceSoundProperties : ISoundChoiceContext {
        readonly EngineSettings settings;
        internal readonly Rom Source;
        readonly AddedSoundProject draft;
        readonly SoundChoiceCatalog choices;
        SoundChoiceCatalog ISoundChoiceContext.SoundChoices{get{return choices;}}
        internal int Pointer;
        internal DistanceSoundProperties(EngineSettings changes,Rom rom,AddedSoundProject added,int pointer){
            settings=changes;Source=rom;draft=added;choices=SoundChoiceCatalog.For(rom.Bytes,added);
            DistanceSound.Verify(rom.Bytes);
            Pointer=pointer;
            DistanceSound.Validate(rom.Bytes,pointer,SoundChoiceCatalog.For(rom.Bytes).Count);
        }
        internal int Get(int field){return DistanceSound.Get(settings,Source.Bytes,Pointer,field,draft);}
        void Set(int field,int value){DistanceSound.Set(settings,Source.Bytes,Pointer,field,value,draft);}
        internal string Label(int id){return choices.Label(id);}
        internal int Cutoff{get{return NativeSoundRulesSettings.Get(settings,Source.Bytes,0);}}
        internal int Gain{get{return NativeSoundRulesSettings.Get(settings,Source.Bytes,1);}}
        internal void Restore(){if(settings.Values!=null)foreach(int f in DistanceSound.Fields)settings.Values.Remove(DistanceSound.Key(Pointer,f));}
        [Category("Distance samples"),DisplayName("Near"),TypeConverter(typeof(SoundChoiceConverter)),
         Description("Plays above the middle threshold. Replacing a shared event changes every caller of that program.")]
        public WeaponEffect Near{get{return (WeaponEffect)Get(5);}set{Set(5,(int)value);}}
        [Category("Distance samples"),DisplayName("Middle"),TypeConverter(typeof(SoundChoiceConverter)),
         Description("Plays above the far threshold and up to the middle threshold.")]
        public WeaponEffect Middle{get{return (WeaponEffect)Get(3);}set{Set(3,(int)value);}}
        [Category("Distance samples"),DisplayName("Far"),TypeConverter(typeof(SoundChoiceConverter)),
         Description("Plays at or below the far threshold until the world hearing cutoff.")]
        public WeaponEffect Far{get{return (WeaponEffect)Get(1);}set{Set(1,(int)value);}}
        [Category("Volume thresholds"),DisplayName("Far maximum"),
         Description("Inclusive native volume. Default 128. Smaller values move the transition farther from the source.")]
        public int FarMax{get{return Get(0);}set{Set(0,value);}}
        [Category("Volume thresholds"),DisplayName("Middle maximum"),
         Description("Inclusive native volume. Default 208. Must be above Far maximum and below 255.")]
        public int MidMax{get{return Get(2);}set{Set(2,value);}}
    }
}
