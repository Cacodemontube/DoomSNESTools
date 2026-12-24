using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    public static class XbandRoulette {
        public const string Key="xband.roulette";
        public const string TimerKey="xband.timer",SecondsKey="xband.seconds";
        internal static bool Resolve(string key){return key==Key||key==TimerKey||key==SecondsKey;}
        // Preserve the configured time while the timer is switched off.
        // Bit 7 means manual selection, bits 0..6 hold the duration.
        static int Baseline(byte[] rom){
            var owner=TitleMenuAllocation.Find(rom);
            return owner!=null&&owner.Clock>=0?owner.Clock:15;
        }
        internal static int Clock(EngineSettings settings,byte[] image){
            int baseline=Baseline(image),v;
            var values=settings==null?null:settings.Values;
            int timer=values!=null&&values.TryGetValue(TimerKey,out v)?v:(baseline<128?1:0);
            int seconds=values!=null&&values.TryGetValue(SecondsKey,out v)?v:baseline&127;
            Bin.Require(timer==0||timer==1,"Choose timed or manual XBAND selection.");
            Bin.Require(seconds>=1&&seconds<=99,"XBAND countdown must be 1 to 99 seconds.");
            return seconds|(timer==1?0:128);
        }
        internal static void SetTimer(EngineSettings settings,byte[] image,bool timed){
            SetField(settings,TimerKey,timed?1:0,Baseline(image)<128?1:0);
        }
        internal static void SetSeconds(EngineSettings settings,byte[] image,int seconds){
            Bin.Require(seconds>=1&&seconds<=99,"XBAND countdown must be 1 to 99 seconds.");
            SetField(settings,SecondsKey,seconds,Baseline(image)&127);
        }
        static void SetField(EngineSettings settings,string key,int value,int original){
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(value==original)settings.Values.Remove(key);else settings.Values[key]=value;
        }
        public static bool Get(EngineSettings settings,byte[] image){
            int value;
            if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){
                Bin.Require(value==0||value==1,"XBAND roulette must be on or off.");
                return value==1;
            }
            var owner=TitleMenuAllocation.Find(image);
            return owner!=null&&owner.Enabled&&owner.Maps!=0;
        }
        public static void Set(EngineSettings settings,byte[] image,bool enabled){
            bool original=Get(null,image);
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(original==enabled)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;
            if(enabled){
                TitleMenuSettings.Set(settings,image,false);
                if(NativeStartupFlow.Get(settings,image,1)==0)NativeStartupFlow.Set(settings,image,1,1);
                TitleBehavior.Set(settings,image,false);
                NativeDemoOptions.DisableForTitle(settings,image);
            }
        }
        internal static int[] Slots(Rom rom){
            if(rom.Project.CampaignSlots!=null)return rom.Project.CampaignSlots;
            int[] all=rom.Project.Maps.Select(m=>m.Slot).Distinct().OrderBy(i=>i).ToArray();
            // Recover the route in a standalone PWAD conversion. Older ROMs may
            // still have placeholder rooms. Large first maps share the storage
            // of their actual slot with the mandatory start pointer at zero.
            var bytes=rom.Bytes;
            if(bytes[0x1ffb4e]==255&&bytes[0x1ffb55]==255){
                var route=new List<int>();int slot=all.Contains(0)?0:all.FirstOrDefault(i=>
                    rom.Far(0x32a8,i)==rom.Far(0x32a8,0)&&rom.Far(0x3566,i)==rom.Far(0x3566,0));
                while(all.Contains(slot)&&!route.Contains(slot)){
                    route.Add(slot);slot=bytes[0x1ffbc6+slot];
                }
                if(slot==27){
                    int alias=all.FirstOrDefault(i=>i!=0&&!route.Contains(i)&&rom.Far(0x32a8,i)==rom.Far(0x32a8,0)
                        &&rom.Far(0x3566,i)==rom.Far(0x3566,0));
                    if(alias!=0)route[0]=alias;
                    return route.ToArray();
                }
            }
            return all;
        }
        internal static int Mask(Rom rom){
            int mask=0;
            foreach(int slot in Slots(rom)){
                Bin.Require(slot>=0&&slot<27&&rom.Project.Maps.Any(m=>m.Slot==slot),"XBAND roulette references a missing level.");
                mask|=1<<slot;
            }
            Bin.Require(mask!=0,"XBAND roulette needs at least one playable level.");
            return mask;
        }
    }
}
