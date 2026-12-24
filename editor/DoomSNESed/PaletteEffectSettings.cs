using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
namespace DoomSNESed {
    public static class PaletteEffectSettings {
        public const int Palette=0x1c1358,Table=0x1c2f58,Animations=0x1c2f7c,PalettePointer=0x3358;
        public static readonly string[] Keys={"palette.damageBerserk","palette.pickup","palette.radiation"};
        static readonly int[] First={1,9,13},Last={8,12,13};
        static readonly int[] Offsets={0,6,12,0,6,20,26,32,42,56,74,80,90,104,122,144,170,200};
        static readonly int[][] Times={new[]{15},new[]{8,7},new[]{6,6,3},new[]{5,3,3,3},new[]{4,3,3,3,2},new[]{4,3,3,2,2,2},new[]{4,3,2,2,2,2,2},new[]{3,2,2,2,2,2,2,2}};
        public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
        static byte[] Expected(){
            var bytes=new List<byte>();Action<int> word=value=>{bytes.Add((byte)value);bytes.Add((byte)(value>>8));};
            Action<int,int> entry=(index,count)=>{word(PalettePointer+index*512);word(count);};
            entry(0,32767);word(0);entry(13,32767);word(0);entry(4,5);entry(3,5);entry(2,32767);word(0);
            for(int i=1;i<=4;i++){for(int step=0;step<i;step++)entry(8+i-step,Times[i-1][step]);word(0);}
            for(int i=1;i<=8;i++){for(int step=0;step<i;step++)entry(i-step,Times[i-1][step]);word(0);}
            return bytes.ToArray();
        }
        public static void Verify(byte[] rom){
            Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom),"Palette-effect mappings require a supported retail-layout Doom SNES ROM.");
            NativePaletteAnimations.Validate(rom);
            for(int i=0;i<14*256;i++)Bin.Require(Bin.U16(rom,Palette+i*2)<32768,"Native gameplay palette contains an unsupported color word.");
        }
        public static int Get(EngineSettings settings,byte[] rom,int group){Verify(rom);Bin.Require(group>=0&&group<Keys.Length,"Choose a palette effect.");int value;return settings.Values!=null&&settings.Values.TryGetValue(Keys[group],out value)?Checked(value):100;}
        static int Checked(int value){Bin.Require(value>=0&&value<=100,"Palette-effect strength must be 0..100 percent.");return value;}
        public static void Set(EngineSettings settings,byte[] rom,int group,int value){Get(settings,rom,group);Checked(value);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==100)settings.Values.Remove(Keys[group]);else settings.Values[Keys[group]]=value;}
        public static int Blend(int baseline,int effect,int strength){Checked(strength);int result=0;for(int component=0;component<3;component++){int shift=component*5,a=(baseline>>shift)&31,b=(effect>>shift)&31;result|=((a*(100-strength)+b*strength+50)/100)<<shift;}return result;}
        public static void Apply(Rom rom,byte[] target){
            var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;
            Verify(rom.Bytes);Verify(target);
            for(int group=0;group<Keys.Length;group++){
                int strength;if(!settings.Values.TryGetValue(Keys[group],out strength))continue;Checked(strength);
                for(int palette=First[group];palette<=Last[group];palette++)for(int color=0;color<256;color++){
                    int at=Palette+palette*512+color*2,value=Blend(Bin.U16(rom.Bytes,Palette+color*2),Bin.U16(rom.Bytes,at),strength);
                    for(int i=0;i<2;i++)if(target[at+i]!=(byte)(value>>(i*8)))rom.Budget.EnginePatched++;
                    Bin.W16(target,at,value);
                }
            }
        }
    }
    public sealed class PaletteEffectProperties {
        readonly EngineSettings settings;readonly byte[] rom;
        public PaletteEffectProperties(EngineSettings settings,byte[] rom){PaletteEffectSettings.Verify(rom);this.settings=settings;this.rom=rom;}
        [Category("Palette effects"),DisplayName("Damage and berserk tint (%)"),Description("0..100 percent of the loaded ROM's red palettes, blended toward its normal palette. Damage and berserk share native palettes and change together. 0 removes their tint; 100 preserves the loaded ROM. Native timing, damage and power-up behavior remain unchanged. Uses existing palette bytes, with no added allocation.")]
        public int DamageBerserk {get{return PaletteEffectSettings.Get(settings,rom,0);}set{PaletteEffectSettings.Set(settings,rom,0,value);}}
        [Category("Palette effects"),DisplayName("Pickup tint (%)"),Description("0..100 percent of the loaded ROM's yellow pickup palettes. 0 removes the tint; timing and item effects remain native. No additional ROM allocation.")]
        public int Pickup {get{return PaletteEffectSettings.Get(settings,rom,1);}set{PaletteEffectSettings.Set(settings,rom,1,value);}}
        [Category("Palette effects"),DisplayName("Radiation-suit tint (%)"),Description("0..100 percent of the loaded ROM's green suit palette. 0 removes the tint while retaining suit protection and duration. No additional ROM allocation.")]
        public int Radiation {get{return PaletteEffectSettings.Get(settings,rom,2);}set{PaletteEffectSettings.Set(settings,rom,2,value);}}
    }
}
