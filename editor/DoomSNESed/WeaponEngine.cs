using System;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
    public sealed class WeaponDefinition {
        public string Name;public int Index,First,Count;public string Key {get{return "weapon."+Index+".speed";}}
    }
    public static class WeaponEngine {
        public static readonly WeaponDefinition[] Weapons={
            new WeaponDefinition{Name="Fist",Index=0,First=0x7c6,Count=5},new WeaponDefinition{Name="Pistol",Index=1,First=0x7f6,Count=3},new WeaponDefinition{Name="Shotgun",Index=2,First=0x81a,Count=8},new WeaponDefinition{Name="Chainsaw",Index=3,First=0x862,Count=2},new WeaponDefinition{Name="Chaingun",Index=4,First=0x880,Count=2},new WeaponDefinition{Name="Rocket launcher",Index=5,First=0x89e,Count=6},new WeaponDefinition{Name="Plasma rifle",Index=6,First=0x8d4,Count=4},new WeaponDefinition{Name="BFG",Index=7,First=0x8fe,Count=4}};
        static readonly int[][] Codes={new[]{0x8bb9,0x8762,0x8762,0x8762,0x8762},new[]{0x8bf0,0x8762,0x875d},new[]{0x8762,0x8c11,0x8762,0x8762,0x875d,0x8762,0x8762,0x8762},new[]{0x8bd1,0x8658},new[]{0x8be0,0x8752},new[]{0x8762,0x8762,0x8762,0x8a07,0x875d,0x8762},new[]{0x8a1b,0x8762,0x86b1,0x875d},new[]{0x8762,0x8762,0x8a3f,0x875d}};
        static readonly int[][] Frames={new[]{4,8,12,8,4},new[]{4,8,0},new[]{4,8,12,16,20,16,12,0},new[]{8,12},new[]{4,8},new[]{4,8,12,16,20,0},new[]{4,8,12,12},new[]{0,4,8,0}};
        public static int OriginalFrame(WeaponDefinition w,int index){return Frames[w.Index][index];}
        public static int ReadyFrame(byte[] b,WeaponDefinition w){return b[w.First-(w.Index==3?12:6)+3];}
        public static bool Resolve(string key,out WeaponDefinition weapon){weapon=Weapons.FirstOrDefault(w=>w.Key==key);return weapon!=null;}
        public static void Verify(byte[] b,WeaponDefinition w){Bin.Require(!RomLayout.SourceBuilt(b),"Weapon mappings for this relocated engine are not verified yet.");Bin.Require(ReadyFrame(b,w)==0,"Unsupported weapon ready image mapping.");int ready=w.First-6;if(w.Index==3)ready=w.First-12;Bin.Require(Bin.U16(b,0x764+w.Index*10+6)==(w.First|0x8000),"Unsupported weapon use-state pointer.");for(int i=0;i<w.Count;i++){int p=w.First+i*6,next=(i+1==w.Count?ready:p+6)|0x8000;Bin.Require(Bin.U16(b,p)==Codes[w.Index][i]&&(b[p+3]==Frames[w.Index][i]||b[p+3]==ReadyFrame(b,w))&&Bin.U16(b,p+4)==next&&b[p+2]>=1&&b[p+2]<=127,"Unsupported weapon animation state for "+w.Name+".");}}
        public static int Get(EngineSettings s,byte[] b,WeaponDefinition w){Verify(b,w);int value;return s.Values!=null&&s.Values.TryGetValue(w.Key,out value)?value:100;}
        public static void Set(EngineSettings s,byte[] b,WeaponDefinition w,int value){Verify(b,w);Bin.Require(value>=25&&value<=400,"Firing speed must be 25..400 percent.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==100)s.Values.Remove(w.Key);else s.Values[w.Key]=value;}
        public static void Apply(Rom rom,byte[] target){foreach(var w in Weapons){int value;if(rom.Project.Engine.Values==null||!rom.Project.Engine.Values.TryGetValue(w.Key,out value))continue;Verify(rom.Bytes,w);Bin.Require(value>=25&&value<=400,"Invalid weapon firing speed.");for(int i=0;i<w.Count;i++){int p=w.First+i*6+2;byte ticks=(byte)Math.Max(1,Math.Min(127,(rom.Bytes[p]*100+value/2)/value));if(target[p]!=ticks)rom.Budget.EnginePatched++;target[p]=ticks;}}}
    }
    public class WeaponProperties {
        readonly EngineSettings settings;readonly byte[] bytes;readonly WeaponDefinition weapon;
        [Browsable(false)]public WeaponDefinition AnimationWeapon{get{return weapon;}}
        [Browsable(false)]public byte[] AnimationBytes{get{return bytes;}}
        [Category("Animation behavior"),DisplayName("Visible firing frames"),TypeConverter(typeof(WeaponAnimationMaskConverter)),Editor(typeof(WeaponAnimationEditor),typeof(System.Drawing.Design.UITypeEditor)),Description("Open the frame checklist to hide poses such as shotgun pumping or plasma recoil. Hidden poses show the ready image; native actions, refire and delays are retained. Uses existing ROM bytes. Firing speed changes the cycle timing separately.")]
        public int VisibleFrames{get{return WeaponAnimation.Get(settings,bytes,weapon);}set{WeaponAnimation.Set(settings,bytes,weapon,value);}}
        public WeaponProperties(EngineSettings settings,byte[] bytes,WeaponDefinition weapon){this.settings=settings;this.bytes=bytes;this.weapon=weapon;WeaponEngine.Verify(bytes,weapon);}
        [Category("Firing"),DisplayName("Firing speed (%)"),Description("25..400 percent relative to the loaded base ROM. Scales every firing animation delay together, preserving actions, frame order and refire behavior. Timing rounds to native engine ticks, minimum one tick. Raising, lowering and idle timing stay unchanged.")]
        public int Speed {get{return WeaponEngine.Get(settings,bytes,weapon);}set{WeaponEngine.Set(settings,bytes,weapon,value);}}
    }
}
