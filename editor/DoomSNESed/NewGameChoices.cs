using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    // rlmenus.a / vars.a, USA layout. MenuItem and MenuSkillLevel are row
    // numbers. SkillLevel and the high byte of ExitLevel keep their native IDs.
    internal static class NewGameChoices {
        internal const string Key="screens.newGame.choices";
        internal const int AllSkills=31, AllEpisodes=7, All=255, Continuous=256;
        const byte ContinuousMarker=0xd6;
        const int SkillGate=0x1ffb4b,EpisodeReset=0x1ffbaa;
        static readonly byte[] NativeEpisodeReset={0xc9,9};
        static readonly byte[] KeepInventory={0x80,8};
        internal const int Open=0x1fa477, Code=0x1fa812, Select=0x1fa841;
        internal const int Skill=0x1fa944, Episode=0x1fa97c, DefaultSkill=0x10ffc3;
        const int Header=14, Row=8;
        const byte Marker=0xd5;
        const int Inverse=Code+11, Forward=Inverse+5, SkillMask=Forward+5, EpisodeMask=SkillMask+15;
        static readonly byte[] LoadSkill={0xad,0x36,0x07}, LoadRow={0x20,0x12,0xa8};
        static readonly byte[] NativeLogic={
            0xe2,0x20,0xa9,1,0xa0,0x5f,0x48,0xae,0xee,6,0xe0,2,0,0x90,0x0d,0x1a,
            0xa0,0x6f,0x38,0xe0,3,0,0x90,4,0x1a,0xa0,0x7f,0x28,0x85,0x8a,0xc2,0x20,
            0x98,0xe2,0x20,0x8f,0x60,0xb5,0x7f,0xeb,0x8f,0x62,0xb5,0x7f,0xc2,0x20,0x60,
            0xad,0xee,6,0x8d,0x36,7,0xa5,0x86,0x0a,0x0a,0x0a,0x65,0x86,0xeb,9,0x52,0,
            0x8d,0x16,7,0x38,0x60
        };
        static readonly byte[] NativeSkills={
            4,0x6e,0x40,0x6f,0x6e,0x40,0x87,0x7f,0x40,0xfa,0xa7,9,0xa8,5,
            0xfb,0xa7,0,0,0,0,44,71, 0xfb,0xa7,0,0,0,0,44,86, 0xfb,0xa7,0,0,0,0,44,101,
            0xfb,0xa7,0,0,0,0,44,116, 0xfb,0xa7,0,0,0,0,44,132, 0,0
        };
        static readonly byte[] NativeEpisodes={
            0xf5,0x88,0x5f,0x49,0x89,0x5f,0xe7,0x93,0x5f,0x11,0xa8,0xca,0xa7,3,
            0x40,0xa8,0,0,0,0,36,80, 0x40,0xa8,0,0,0,0,36,97, 0x40,0xa8,0,0,0,0,36,114, 0,0
        };
        internal static readonly string[] Skills={"I'm too young to die","Hey, not too rough","Hurt me plenty","Ultra-Violence","Nightmare!"};
        internal static readonly string[] Episodes={"Knee-Deep in the Dead","The Shores of Hell","Inferno"};

        // The prompt reuses the hidden episode records. Its artwork is still
        // at the original addresses and is needed when switching modes back.
        internal static int Artwork(byte[] image,bool skill,int offset){
            if(!skill&&NewGamePrompt.Matches(image))return GraphicsAssets.Address(NativeEpisodes,offset);
            return GraphicsAssets.Address(image,(skill?Skill:Episode)+offset);
        }
        internal static int Check(int value){
            Bin.Require(value==0||(value>0&&value<=(All|Continuous)&&(value&AllSkills)!=0&&(value&224)!=0),
                "New Game needs at least one difficulty and one episode. Check Engine > Screens and menus > Difficulties and episodes.");
            return value;
        }
        internal static bool IsContinuous(int value){return (value&Continuous)!=0;}
        internal static int[] SkillIds(int value){
            return Enumerable.Range(0,5).Where(i=>(value&(1<<i))!=0).ToArray();
        }
        // Use the first included slot in campaign order, ignoring the engine's
        // E1M1 pointer alias and the unused rooms in older short conversions.
        internal static int[] Starts(int value,IEnumerable<int> slots){
            if(IsContinuous(value))return slots.Where(i=>i>=0&&i<27).Take(1).ToArray();
            return slots.Where(i=>i>=0&&i<27&&(value&(32<<(i/9)))!=0)
                .GroupBy(i=>i/9).OrderBy(g=>g.Key).Select(g=>g.First()).ToArray();
        }
        internal static int Preferred(int[] skills,int baseline){
            return skills.Contains(baseline)?baseline:skills[0];
        }
        internal static int FirstMap(int[] starts,int[] slots,int baseline){
            return slots.Contains(baseline)&&starts.Any(i=>i/9==baseline/9)?baseline:
                slots.First(s=>starts.Contains(s));
        }
        // HDMA controls only BG2 visibility. The skull keeps each retained
        // label's original Y and the game behind the missing lines stays lit.
        static void Display(byte[] logic,int offset,int stop,int enabled,int[] edges){
            var states=Enumerable.Repeat((byte)0x13,168).ToArray();
            for(int i=0;i<edges.Length;i++){
                if(i!=edges.Length-1&&(enabled&(1<<i))!=0)continue;
                for(int y=edges[i];y<(i+1<edges.Length?edges[i+1]:167);y++)states[y]=0x11;
            }
            int p=offset-Code;
            for(int y=0;y<states.Length;){
                int end=y+1;
                while(end<states.Length&&states[end]==states[y]&&end-y<127)end++;
                Bin.Require(p+2<stop-Code,"New Game display table is too long.");
                logic[p++]=(byte)(end-y);
                logic[p++]=states[y];
                y=end;
            }
            logic[p]=0;
        }
        static byte[] Rows(byte[] original,int display,int[] ids){
            // Preserve the artwork and native Back action. Both pages use
            // the original no-op skill initializer and the new record count.
            var result=new byte[original.Length];
            Buffer.BlockCopy(original,0,result,0,Header);
            Bin.W16(result,6,display);
            result[8]=0x5f;
            Bin.W16(result,9,0xa7fa);
            result[13]=(byte)ids.Length;
            for(int i=0;i<ids.Length;i++)
                Buffer.BlockCopy(original,Header+Row*ids[i],result,Header+Row*i,Row);
            // Zero word after the last row terminates the native shortcut scan.
            return result;
        }
        sealed class Layout {
            internal byte[] OpenCode=LoadSkill, Logic=NativeLogic, SkillRows=NativeSkills, EpisodeRows=NativeEpisodes;
            internal int SkillOnBoot;
            internal Layout(int value,int[] starts,int initialSkill,int initialMap,bool prompt){
                Check(value);
                Bin.Require(initialSkill>=0&&initialSkill<5&&initialMap>=0&&initialMap<27,"Invalid New Game defaults.");
                SkillOnBoot=initialSkill;
                if(value==0)return;
                if(IsContinuous(value))Bin.Require(starts.Length==1,"Continuous campaign needs a playable starting map.");
                Bin.Require(starts.Length>=1&&starts.Length<=3&&starts.SequenceEqual(Starts(value,starts)),
                    "No checked episode contains an included map. Enable an episode with maps in Engine > Screens and menus > Difficulties and episodes, or change the campaign selection.");
                int[] ids=SkillIds(value);
                SkillOnBoot=Preferred(ids,initialSkill);
                OpenCode=LoadRow;
                Logic=new byte[NativeLogic.Length];
                // At menu open translate the current skill to its visible row.
                new byte[]{
                    0xae,0x36,0x07,                              // LDX SkillLevel
                    0xbf,(byte)(Inverse&255),0xa8,0x5f,          // LDA.l inverse,X
                    0x29,0xff,0x00,0x60                          // AND #$00ff / RTS
                }.CopyTo(Logic,0);
                for(int i=0;i<5;i++){
                    int row=Array.IndexOf(ids,i);
                    Logic[Inverse-Code+i]=(byte)(row<0?Array.IndexOf(ids,SkillOnBoot):row);
                }
                for(int i=0;i<ids.Length;i++)Logic[Forward-Code+i]=(byte)ids[i];
                int episodes=starts.Sum(s=>1<<(s/9));
                Display(Logic,SkillMask,EpisodeMask,value&AllSkills,new[]{71,86,101,116,132,151});
                Display(Logic,EpisodeMask,Select,episodes,new[]{79,95,111,127});
                SkillRows=Rows(NativeSkills,SkillMask,ids);
                if(IsContinuous(value)){
                    // Dispatch each difficulty directly to the confirm action.
                    // MenuItem is the visible row, since the episode page has
                    // not copied it into MenuSkillLevel. Keep Back untouched.
                    for(int i=0;i<ids.Length;i++)Bin.W16(SkillRows,Header+i*Row,(Select&65535)-1);
                    new byte[]{
                        0xa6,0x86,                                   // LDX MenuItem
                        0xbf,(byte)(Forward&255),0xa8,0x5f,          // LDA.l forward,X
                        0x29,0xff,0x00,0x8d,0x36,0x07,               // AND #$00ff / STA SkillLevel
                        0xa9,0x52,(byte)starts[0],                   // LDA #<map>:52
                        0x8d,0x16,0x07,0x38,0x60                     // STA ExitLevel / SEC / RTS
                    }.CopyTo(Logic,Select-Code);
                }else{
                    // rlmenus dispatches with Y pointing to the active record.
                    // The first argument is the exact native exit word.
                    new byte[]{
                        0xae,0xee,0x06,                              // LDX MenuSkillLevel
                        0xbf,(byte)(Forward&255),0xa8,0x5f,          // LDA.l forward,X
                        0x29,0xff,0x00,0x8d,0x36,0x07,               // AND #$00ff / STA SkillLevel
                        0xc8,0xc8,0xb7,0x82,                         // INY / INY / LDA [MenuData],Y
                        0x8d,0x16,0x07,0x38,0x60                     // STA ExitLevel / SEC / RTS
                    }.CopyTo(Logic,Select-Code);
                }
                EpisodeRows=Rows(NativeEpisodes,EpisodeMask,starts.Select(s=>s/9).ToArray());
                for(int i=0;i<starts.Length;i++)Bin.W16(EpisodeRows,Header+i*Row+2,0x52|(starts[i]<<8));
                // Unused skill arguments preserve requested choices (including
                // temporarily empty episodes) and the pre-filter startup values.
                SkillRows[Header+2]=(byte)value;
                SkillRows[Header+3]=IsContinuous(value)?ContinuousMarker:Marker;
                SkillRows[Header+4]=(byte)initialSkill;
                SkillRows[Header+5]=(byte)initialMap;
                if(prompt){
                    Bin.Require(IsContinuous(value)&&NewGamePrompt.Program.Length==NativeEpisodes.Length,"Invalid startup prompt layout.");
                    SkillRows[Header+3]=NewGamePrompt.Marker;
                    OpenCode=NewGamePrompt.Open;
                    EpisodeRows=NewGamePrompt.Program;
                }
            }
            internal bool Matches(byte[] image){
                return Bin.Matches(image,Open,OpenCode)&&Bin.Matches(image,Code,Logic)
                    &&Bin.Matches(image,Skill,SkillRows)&&Bin.Matches(image,Episode,EpisodeRows)
                    &&Bin.U16(image,DefaultSkill)==SkillOnBoot;
            }
        }
        static bool Marked(byte[] image){
            return image!=null&&image.Length>Skill+Header+3&&
                (((image[Skill+Header+3]==Marker||image[Skill+Header+3]==ContinuousMarker)&&Bin.Matches(image,Open,LoadRow))
                    ||image[Skill+Header+3]==NewGamePrompt.Marker&&Bin.Matches(image,Open,NewGamePrompt.Open));
        }
        // rage.a RAGE7800 and RAGE8000. Skip the two easy-skill cutoffs
        // and branch to the ordinary next-map path after the ending check.
        // RAGE5000 clears keys. Keep the route, secret exits and story intact.
        static void ValidateGate(byte[] image,bool continuous){
            byte branch=(byte)(continuous?0x80:0xb0);
            bool routed=CampaignStorage.Routed(image);
            Bin.Require(Bin.Matches(image,SkillGate-5,new byte[]{0xad,0x36,7,0xc9,2,branch,11,
                0xc0,(byte)(routed?255:18),0xf0,0x69,0x3a,0xf0,4,0xc0,(byte)(routed?255:9),0xf0,0x62,0xc2,0x20}),
                "Unrecognized episode progression code. Continuous campaign requires the supported difficulty gate.");
            Bin.Require(Bin.Matches(image,EpisodeReset-8,new byte[]{0xad,0xd1,6,0xc9,27,0,0xf0,16})
                &&Bin.Matches(image,EpisodeReset,continuous?KeepInventory:NativeEpisodeReset)
                &&Bin.Matches(image,EpisodeReset+2,new byte[]{0,0xf0,8,0xc9,18,0,0xf0,3,0x4c,0xe9,0xfa,0x4c,0xbf,0xfa}),
                "Unrecognized episode inventory reset. Continuous campaign requires the supported next-map code.");
        }
        internal static int Read(byte[] image){
            Bin.Require(image!=null&&image.Length>=0x200000&&!RomLayout.SourceBuilt(image),
                "Difficulties and episodes require a supported USA-layout menu.");
            Bin.Require(Bin.Matches(image,DefaultSkill-7,new byte[]{0x9c,0x38,7,0x9c,0x3a,7,0xa9})
                &&Bin.Matches(image,DefaultSkill+2,new byte[]{0x8d,0x36,7})
                &&Bin.Matches(image,Open+3,new byte[]{0x8d,0xee,6,0xa9,0x5f,0,0x85,0x84,0xa9,0x10,0xa9,0x64,0x86,0x85,0x82})
                &&Bin.Matches(image,0x1fa5e1,new byte[]{0xa5,0x86,0x0a,0x0a,0x0a,0x69,0x0e,0,0xa8,0xf4,0xf0,0xa5,0xb7,0x82,0x48,0x60})
                &&Bin.Matches(image,0x1fa7ca,new byte[]{0x68,0xad,0xee,6,0x85,0x86,0xa9,0x44,0xa9,0x4c,0x87,0xa4})
                &&Bin.Matches(image,0x1fa7fb,new byte[]{0x60,0x68,0xa5,0x86,0x8d,0xee,6,0x64,0x86,0xa9,0x7c,0xa9,0x4c,0x87,0xa4,0x64,0x86,0xa9,0x10,0xa9,0x4c,0x87,0xa4}),
                "The New Game input or startup code has an unknown layout. The menu cannot safely be changed.");
            int value=0,skill=Bin.U16(image,DefaultSkill),map=Bin.U16(image,NativeStartupFlow.StartMap);
            int[] starts=null;
            bool prompt=image[Skill+Header+3]==NewGamePrompt.Marker;
            if(prompt)Bin.Require(NewGamePrompt.Matches(image),"Unrecognized startup difficulty code. The menu cannot safely be changed.");
            if(Marked(image)){
                value=image[Skill+Header+2];
                if(prompt||image[Skill+Header+3]==ContinuousMarker){
                    value|=Continuous;
                    ValidateGate(image,true);
                }
                skill=image[Skill+Header+4];
                map=image[Skill+Header+5];
                if(prompt)starts=new int[]{image[Select+14]};
                else{
                    int n=image[Episode+13];
                    Bin.Require(value!=0&&n>=1&&n<=3,"Invalid New Game settings in this ROM.");
                    starts=Enumerable.Range(0,n).Select(i=>(int)image[Episode+Header+Row*i+3]).ToArray();
                }
            }
            Bin.Require(new Layout(value,starts,skill,map,prompt).Matches(image),
                "Unrecognized difficulty or episode records. The menu cannot safely be changed.");
            return value;
        }
        internal static bool Custom(EngineSettings settings,byte[] image){
            return (Marked(image)||settings!=null&&settings.Values!=null&&settings.Values.ContainsKey(Key))
                &&Get(settings,image)!=0;
        }
        internal static int Get(EngineSettings settings,byte[] image){
            int baseline=Read(image),requested;
            return settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out requested)?Check(requested):baseline;
        }
        internal static void Set(EngineSettings settings,byte[] image,int value){
            int baseline=Read(image);
            Check(value);
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(value==baseline)settings.Values.Remove(Key);
            else settings.Values[Key]=value;
        }
        internal static int InitialSkill(byte[] image){
            return Marked(image)?image[Skill+Header+4]:Bin.U16(image,DefaultSkill);
        }
        internal static int InitialMap(byte[] image){
            return Marked(image)?image[Skill+Header+5]:Bin.U16(image,NativeStartupFlow.StartMap);
        }
        internal static void Write(Rom rom,byte[] target,int address,byte[] data){
            for(int i=0;i<data.Length;i++){
                if(target[address+i]!=data[i])rom.Budget.EnginePatched++;
                target[address+i]=data[i];
            }
        }
        internal static void Apply(Rom rom,byte[] target){
            var settings=rom.Project.Engine;
            var values=settings==null?null:settings.Values;
            if((values==null||!values.ContainsKey(Key))&&!Marked(rom.Bytes))return;
            int value=Get(settings,rom.Bytes);
            // Validate the staged bytes too, before any write to the menu.
            int previous=Read(target);
            bool continuous=IsContinuous(value);
            if(continuous!=IsContinuous(previous))ValidateGate(target,!continuous);
            int[] slots=XbandRoulette.Slots(rom);
            int[] starts=Starts(value,slots);
            int liveMap=Bin.U16(target,NativeStartupFlow.StartMap);
            int initialMap=Marked(rom.Bytes)&&(values==null||!values.ContainsKey(NativeStartupFlow.Keys[2]))?
                InitialMap(rom.Bytes):liveMap;
            bool hadPrompt=NewGamePrompt.Matches(target);
            bool prompt=continuous&&NewGamePrompt.Allowed(settings,rom.Bytes);
            var layout=new Layout(value,starts,InitialSkill(rom.Bytes),initialMap,prompt);
            int map=continuous?starts[0]:value!=0?FirstMap(starts,slots,initialMap):
                slots.Contains(initialMap)?initialMap:slots.First();
            if(map!=liveMap){
                NativeStartupFlow.Validate(target);
                Write(rom,target,NativeStartupFlow.StartMap,new[]{(byte)map,(byte)0});
            }
            if(prompt!=hadPrompt)NewGamePrompt.Change(rom,target,prompt);
            if(continuous!=IsContinuous(previous)){
                Write(rom,target,SkillGate,new[]{(byte)(continuous?0x80:0xb0)});
                Write(rom,target,EpisodeReset,continuous?KeepInventory:NativeEpisodeReset);
            }
            Write(rom,target,Open,layout.OpenCode);
            Write(rom,target,Code,layout.Logic);
            Write(rom,target,Skill,layout.SkillRows);
            Write(rom,target,Episode,layout.EpisodeRows);
            Write(rom,target,DefaultSkill,new[]{(byte)layout.SkillOnBoot,(byte)0});
            Bin.Require(Read(target)==value,"Could not verify the New Game settings.");
            if(value==0){
                rom.Budget.MapReport+="New Game   Original difficulty and episode rules restored.\r\n";
                return;
            }
            rom.Budget.MapReport+="NEW GAME   /   DIFFICULTIES AND EPISODES\r\n"
                +"Difficulties   "+string.Join(" / ",SkillIds(value).Select(i=>Skills[i]))+"\r\n"
                +(continuous?"Continuous campaign   Difficulty selection starts the first included map. All difficulties continue across episodes with health, armor, weapons and ammo. Keys reset on each map.":
                    "Episode starts   "+string.Join(" / ",starts.Select(MapNames.Slot)))+"\r\n"
                +"Normal start   "+MapNames.Slot(map)+"   "+Skills[layout.SkillOnBoot]+"\r\n";
            if(continuous){
                rom.Budget.MapReport+=prompt?"Startup   Choose a difficulty after the title.\r\n":
                    "Startup   XBAND practice or demo playback keeps its own start. Choose New Game during play for difficulty selection.\r\n";
                return;
            }
            for(int i=0;i<3;i++)if((value&(32<<i))!=0&&!starts.Any(s=>s/9==i))
                rom.Budget.MapReport+="Episode "+(i+1)+" hidden because it has no included maps.\r\n";
        }
    }
}
