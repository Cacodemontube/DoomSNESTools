using System;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
    // DoomFX rlsound3.a: these are GSU sound-program pointers, not SPC sample
    // numbers. Each program retains the far/medium/near effect and envelope.
    [TypeConverter(typeof(EnemySoundConverter))]
    public enum EnemySound {
        Unused=0,NativeFlag=1,
        DoorOpening=0xd78c,DoorClosing=0xd792,PlatformStart=0xd798,PlatformStop=0xd79e,MovingStone=0xd7a4,Teleport=0xd7aa,
        FormerHumanAlert=0xd7b0,Pistol=0xd7b6,Shotgun=0xd7bc,FormerHumanPain=0xd7c2,FormerHumanDeath=0xd7c8,
        ImpAlert=0xd7ce,DemonAlert=0xd7d4,ImpDemonDeath=0xd7da,CacodemonAlert=0xd7e0,ClawAttack=0xd7e6,CacodemonDeath=0xd7ec,
        DemonActivity=0xd7f2,LostSoulAttack=0xd7f8,LostSoulDeath=0xd7fe,BaronAlert=0xd804,CyberdemonAlert=0xd80a,
        SpiderAlert=0xd810,SpiderPistol=0xd816,MonsterPain=0xd81c,BaronBossDeath=0xd822,FireballLaunch=0xd828,FireballExplosion=0xd82e
    }
    public sealed class EnemySoundConverter:EnumConverter {
        public EnemySoundConverter():base(typeof(EnemySound)){}
        static SoundChoiceCatalog Choices(ITypeDescriptorContext context){var owner=context==null?null:context.Instance as ISoundChoiceContext;return owner==null?null:owner.SoundChoices;}
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var choices=Choices(context);return new StandardValuesCollection(Enum.GetValues(typeof(EnemySound)).Cast<EnemySound>().Where(s=>EnemySounds.IsProgram((int)s)).Concat(choices==null?new EnemySound[0]:Enumerable.Range(0,choices.Count).Select(i=>(EnemySound)(0xfe00+i))).ToArray());}
        public override object ConvertTo(ITypeDescriptorContext context,System.Globalization.CultureInfo culture,object value,Type type){var choices=Choices(context);if(choices!=null&&type==typeof(string)&&value is EnemySound&&ActorSounds.Direct((int)value,choices.Count))return "Sample - "+choices.Label((int)value-0xfe00);return base.ConvertTo(context,culture,value,type);}
        public override object ConvertFrom(ITypeDescriptorContext context,System.Globalization.CultureInfo culture,object value){var choices=Choices(context);var text=value as string;if(choices!=null&&text!=null)for(int i=0;i<choices.Count;i++)if(String.Equals(text,"Sample - "+choices.Label(i),StringComparison.OrdinalIgnoreCase))return (EnemySound)(0xfe00+i);return base.ConvertFrom(context,culture,value);}
        public override bool IsValid(ITypeDescriptorContext context,object value){var choices=Choices(context);return value is EnemySound&&(EnemySounds.IsProgram((int)value)||choices!=null&&ActorSounds.Direct((int)value,choices.Count));}
    }
    public static class EnemySounds {
        public static bool IsProgram(int pointer){return pointer>=0xd78c&&pointer<=0xd82e&&(pointer-0xd78c)%6==0;}
        public static int Effect(byte[] rom,int pointer,int volume){
            Bin.Require(IsProgram(pointer)&&volume>=0&&volume<=255,"Choose a native distance-based sound program.");int p=pointer&0x7fff;var catalog=AddedSoundCatalog.Find(rom);int count=catalog==null?107:107+catalog.Sounds.Length;
            DistanceSound.Validate(rom,pointer,count);
            return rom[p+(volume<=rom[p]?1:volume<=rom[p+2]?3:5)];
        }
        public static byte[] Preview(Rom rom,int pointer,int volume,AudioProject staged,double seconds=1){
            bool direct=ActorSounds.Direct(pointer,SoundChoiceCatalog.For(rom.Bytes,staged==null?null:staged.Added).Count);int effect=direct?pointer-0xfe00:Effect(rom.Bytes,pointer,volume);
            if(!direct&&staged!=null&&staged.Added!=null){staged.Added.ValidateSource(rom);effect=staged.Added.MapSourceEffect(effect);}
            return WeaponSounds.Preview(rom,effect,staged,seconds);
        }
    }
}
