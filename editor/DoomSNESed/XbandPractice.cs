using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace DoomSNESed {
    // Solo variations on _RILO2100 in DoomFX rlobjects.a. No modem, network
    // packets or dummy players. Leave the multiplayer bits on disk so reopening
    // the ROM and switching this off restores the original filtering policy.
    public static class XbandPractice {
        public const string Items="xband.items",Enemies="xband.enemies",Quiet="xband.deathmatch";
        public const int Hook=0x1f3a45;
        public static bool Resolve(string key){return key==Items||key==Enemies||key==Quiet;}
        static readonly byte[] Retail={
            0x89,0x10,0,0xd0,7,0x24,0x1e,0xd0,7,0x4c,0x98,0x3b,0x4c,0x98,0x3b,0xea,
            0x48,0x89,0x40,0,0xf0,9,0xa6,0x0a,0xe0,6,0x67,0xd0,13,0x80,7,
            0xa6,8,0xe0,6,0x6f,0xd0,4,0x68,0x4c,0x98,0x3b
        };
        // A16 = type:flags, DP $1e = skill mask. Postpone PHA until after
        // both capacity checks so all rejections share the same JMP. This
        // leaves room for the two type comparisons with no extra ROM.
        static byte[] Filter(int mode){
            if(mode==0)return Retail;
            if((mode&4)!=0){
                // xbpatches.a _XBRILO2600 discards movers in deathmatch.
                // Keep exactly Player 1 and fixed level objects. There can be
                // only one eligible mover here, checked again by Finish below.
                // Preserve both object lists on disk and the 180 fixed limit.
                return new byte[]{
                    0x24,0x1e,0xf0,12,                         // skip on missing skill
                    0x89,0x40,0,0xf0,10,                     // fixed -> $3a58
                    0xa6,10,0xc9,0,1,0x90,25,                 // movable: Player 1 only
                    0x4c,0x98,0x3b,                           // discard
                    0x89,0x10,0,0xf0,10,                      // ordinary fixed -> capacity
                    0xc9,0,(byte)((mode&1)!=0?15:49),0x90,0xf3,
                    0xc9,0,49,0xb0,0xee,                      // only flagged pickups
                    0xa6,8,0xe0,6,0x6f,0xf0,0xe7,
                    0x48
                };
            }
            return new byte[]{
                0x24,0x1e,0xf0,0x1b,                    // missing skill -> skip
                0x89,0x10,0,0xf0,10,                    // ordinary -> capacity
                0xc9,0,(byte)((mode&2)!=0?6:15),0x90,17,
                0xc9,0,(byte)((mode&1)!=0?49:15),0xb0,12,
                0x89,0x40,0,0xf0,10,                    // fixed -> $3a67
                0xa6,10,0xe0,6,0x67,0xd0,10,            // 84 movable
                0x4c,0x98,0x3b,                         // skip -> _RILO8000
                0xa6,8,0xe0,6,0x6f,0xf0,0xf6,           // 180 fixed
                0x48                                    // _RILO2600 expects A on stack
            };
        }
        static readonly byte[][] Filters={Retail,Filter(1),Filter(2),Filter(3),Filter(4),Filter(5)};
        static int Bit(string key){return key==Items?1:key==Enemies?2:4;}
        static int Read(byte[] image){
            if(image==null||image.Length<0x200000||RomLayout.SourceBuilt(image))return -1;
            return Array.FindIndex(Filters,x=>Bin.Matches(image,Hook,x));
        }
        public static bool Active(byte[] image){return Read(image)>0;}
        public static bool Includes(int mode,int type){
            return type>=6 && type<=48 && (mode&(type<15?2:1))!=0;
        }
        public static int Get(EngineSettings settings,byte[] image){
            int mode=Math.Max(0,Read(image));
            if(settings==null||settings.Values==null)return mode;
            foreach(string key in new[]{Items,Enemies,Quiet}){
                int value;if(!settings.Values.TryGetValue(key,out value))continue;
                Bin.Require(value==0||value==1,"XBAND practice switches must be on or off.");
                int bit=Bit(key);
                mode=value!=0?mode|bit:mode&~bit;
            }
            Bin.Require(mode<=5,"Choose either multiplayer enemies or enemy-free XBAND practice.");
            return mode;
        }
        public static void Set(EngineSettings settings,byte[] image,string key,bool value){
            int mode=Read(image);
            Bin.Require(Resolve(key)&&mode>=0,"XBAND practice needs the original 1995 USA object loader or a recognized practice patch.");
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(value&&key==Quiet)Set(settings,image,Enemies,false);
            if(value&&key==Enemies)Set(settings,image,Quiet,false);
            if(((mode&Bit(key))!=0)==value)settings.Values.Remove(key);else settings.Values[key]=value?1:0;
        }
        internal static void Apply(Rom rom,byte[] image){
            var settings=rom.Project.Engine;
            if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;
            int mode=Get(settings,image);
            Bin.Require(Read(image)>=0&&Bin.Matches(image,Hook-7,new byte[]{0xa7,0x18,0xd0,3,0x4c,0xb2,0x3b})
                &&Bin.Matches(image,Hook+Retail.Length,new byte[]{0x29,0xe8,0xff,0x85,4,0xa3,1,0xda})
                &&Bin.Matches(image,0x1f3bb4,new byte[]{1,1,2,4,4}),
                "XBAND practice found a different object loader. Your existing object code was left intact.");
            var next=Filters[mode];
            for(int i=0;i<next.Length;i++)if(image[Hook+i]!=next[i]){image[Hook+i]=next[i];rom.Budget.EnginePatched++;}
        }

        // One list serves all skills. Reorder only when extras run out of
        // slots on at least one of them. The editor uses the same decision
        // to report the actual in-memory slot for each object.
        internal static int[] ExtraOverflow(IEnumerable<int> flags){
            var regular=new int[6];var extras=new int[6];
            foreach(int f in flags){
                int first=(f&64)==0?0:3;
                var counts=(f&16)!=0?extras:regular;
                for(int s=0;s<3;s++)if((f&(1<<s))!=0)counts[first+s]++;
            }
            var skipped=new int[3];
            for(int i=0;i<6;i++){
                int limit=i<3?SpawnRoster.FixedLimit:SpawnRoster.MovableLimit;
                skipped[i%3]+=Math.Max(0,extras[i]-Math.Max(0,limit-regular[i]));
            }
            return skipped;
        }

        // Some retail lists are already longer than the object arrays. When
        // an extra object would displace a regular one, give the existing list
        // priority. Preserve every record, position, flag and within-group order.
        internal static void Finish(Rom rom,byte[] image){
            int mode=Read(image);if(mode<=0)return;
            var seen=new HashSet<int>();
            var notes=new List<string>();
            int pickups=0,enemies=0;
            bool changed=false;
            foreach(int slot in XbandRoulette.Slots(rom)){
                if(Bin.U16(image,Rom.TableBank+0x33b6+slot*2)==0)continue;
                int start=MapObjectStorage.Pointer(image,slot);
                if(!seen.Add(start))continue;
                int end=start+MapObjectStorage.Capacity(image,slot),at=start;
                var regular=new List<int>();var extras=new List<int>();
                Bin.Require(start>=0&&end<=image.Length,"XBAND object list exceeds the ROM.");
                while(at+2<=end&&Bin.U16(image,at)!=0){
                    int type=image[at+1];
                    if((image[at]&16)!=0&&Includes(mode,type)){
                        extras.Add(at);
                        if(type<15)enemies++;else pickups++;
                    }else regular.Add(at);
                    at+=type<6?8:6;
                }
                Bin.Require(at+2<=end,"XBAND object list has no terminator.");
                if((mode&4)!=0){
                    for(int bit=1;bit<=4;bit*=2){
                        int skillMask=bit;
                        Bin.Require(regular.Count(i=>image[i+1]==0&&(image[i]&(64|skillMask))==(64|skillMask))==1,
                            "Enemy-free practice needs exactly one Player 1 start per skill.");
                    }
                }
                if(extras.Count==0)continue;
                var omitted=ExtraOverflow(regular.Where(i=>(image[i]&16)==0).Concat(extras).Select(i=>(int)image[i]));
                if(omitted.Sum()==0)continue;
                notes.Add("E"+(slot/9+1)+"M"+(slot%9+1)+" keeps regular objects first. Extra spawns skipped at the native limit on easy / medium / hard: "+String.Join(" / ",omitted)+".");
                if(regular.Count==0||regular.Last()<extras.First())continue;
                var body=new byte[at+2-start];int pos=0;
                foreach(int i in regular.Concat(extras)){
                    int size=image[i+1]<6?8:6;
                    Buffer.BlockCopy(image,i,body,pos,size);pos+=size;
                }
                MapObjectStorage.Reorder(image,slot,body);
                changed=true;
            }
            rom.Budget.XbandReport+="XBAND solo practice. Multiplayer-only pickups "+((mode&1)!=0?pickups.ToString():"off")+
                ", enemies "+((mode&2)!=0?enemies.ToString():"off")+". Skill flags apply. No extra players are spawned.\r\n";
            if((mode&4)!=0)rom.Budget.XbandReport+="XBAND deathmatch rules hide enemies and other movable actors. Maps that need a boss kill may require a different exit.\r\n";
            if((mode&2)!=0&&enemies==0)rom.Budget.XbandReport+="No enemies are marked multiplayer-only in these maps. Use the object properties in DoomSNESed to mark enemies.\r\n";
            foreach(string note in notes)rom.Budget.XbandReport+=note+"\r\n";
            if(changed)WadConverter.Checksum(image);
        }
    }

    public sealed class XbandPracticeProperties {
        readonly EngineSettings settings;
        readonly byte[] image;
        public XbandPracticeProperties(EngineSettings settings,byte[] image){this.settings=settings;this.image=image;}
        [Category("Level selection"),DisplayName("XBAND level select"),RefreshProperties(RefreshProperties.All),
         Description("After the normal title fades, show the zooming map list and play intermission music. Move with Up or Down. Start or A, B, X or Y confirms. Uses 1,536 bytes in bank 1F. Disables the title overlay and idle demo.")]
        public bool Roulette{get{return XbandRoulette.Get(settings,image);}set{XbandRoulette.Set(settings,image,value);}}
        [Category("Level selection"),DisplayName("Timer and roulette"),RefreshProperties(RefreshProperties.All),
         Description("When time runs out the skull spins and picks a level. Select starts the spin early. Turn off to choose at your own pace with no clock or automatic selection.")]
        public bool Timer{get{return XbandRoulette.Clock(settings,image)<128;}set{XbandRoulette.SetTimer(settings,image,value);}}
        [Category("Level selection"),DisplayName("Countdown (seconds)"),
         Description("Wait 1 to 99 seconds after the list finishes zooming in. The original countdown is 15 seconds. Ignored for manual selection.")]
        public int Seconds{get{return XbandRoulette.Clock(settings,image)&127;}set{XbandRoulette.SetSeconds(settings,image,value);}}
        [Category("Single-player spawns"),DisplayName("Player start"),RefreshProperties(RefreshProperties.All),
         Description("Choose a usable deathmatch start for each level or reshuffle on death and restart. Checks skill, walls, height, damage and solid actors. Falls back to Player 1 when no spot is usable. PWAD imports keep deathmatch markers while shuffle is enabled.")]
        public SoloPlayerStart PlayerStart{get{return SoloStartAllocation.Get(settings,image);}set{SoloStartAllocation.Set(settings,image,value);}}
        [Category("Single-player spawns"),DisplayName("Multiplayer items"),
         Description("Include multiplayer-only weapons, keys, ammo, health and powerups on their normal skill levels. Existing objects take priority if a map is full.")]
        public bool ExtraItems{get{return (XbandPractice.Get(settings,image)&1)!=0;}set{XbandPractice.Set(settings,image,XbandPractice.Items,value);}}
        [Category("Single-player spawns"),DisplayName("Multiplayer enemies"),RefreshProperties(RefreshProperties.All),
         Description("Include multiplayer-only monsters on their normal skill levels. Use a PWAD with flagged monsters or mark them in DoomSNESed. The USA maps have no extra monsters marked this way.")]
        public bool ExtraEnemies{get{return (XbandPractice.Get(settings,image)&2)!=0;}set{XbandPractice.Set(settings,image,XbandPractice.Enemies,value);}}
        [Category("Single-player spawns"),DisplayName("Hide enemies (XBAND rules)"),RefreshProperties(RefreshProperties.All),
         Description("Hide all movable actors except Player 1, as in XBAND deathmatch practice. Turns off Multiplayer enemies. Boss exits may become unreachable. Fixed pickups and scenery remain.")]
        public bool HideEnemies{get{return (XbandPractice.Get(settings,image)&4)!=0;}set{XbandPractice.Set(settings,image,XbandPractice.Quiet,value);}}
    }
}
