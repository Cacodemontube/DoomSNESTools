using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomSNESed {
    public static class TitleMenuSettings {
        public const string Key="screens.title.menu";
        public static bool Get(EngineSettings settings,byte[] bytes){
            TitleBehavior.Read(bytes);
            // Old projects also set the overlay bit when enabling XBAND.
            if(XbandRoulette.Get(settings,bytes))return false;
            int value;
            if(settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){
                Bin.Require(value==0||value==1,"Invalid title-menu setting.");
                return value!=0;
            }
            var owner=TitleMenuAllocation.Find(bytes);
            return owner!=null&&owner.Enabled&&owner.Maps==0;
        }
        public static void Set(EngineSettings settings,byte[] bytes,bool value){
            bool original=Get(new EngineSettings(),bytes);
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(value==original)settings.Values.Remove(Key);else settings.Values[Key]=value?1:0;
            if(value){
                XbandRoulette.Set(settings,bytes,false);
                if(NativeStartupFlow.Get(settings,bytes,1)==0)NativeStartupFlow.Set(settings,bytes,1,1);
            }
        }
        static bool Active(byte[] image){
            return image[TitleMenuDisplayCode.Hook+3]==0x5f||image[TitleMenuPanel.LevelStore]==0x20;
        }
        internal static void Refresh(Rom rom,byte[] image,List<Section> free){
            if(!Active(image))return;
            var current=TitleMenuAllocation.Find(image);
            if(current!=null&&current.Enabled&&(current.Legacy||current.Maps!=0&&
                (!current.PostTitle||!current.Order.SequenceEqual(XbandRoulette.Slots(rom))||rom.Project.Placement!=null||rom.Project.Texts!=null&&rom.Project.Texts.Any(t=>t.Id==MapNames.TextId))))Apply(rom,image,free);
        }
        static void RestoreStart(byte[] image,TitleMenuAllocation current){
            if(current!=null&&current.Maps!=0)Buffer.BlockCopy(TitleMenuPanel.NativeStore,0,image,TitleMenuPanel.LevelStore,3);
            if(current!=null&&current.Spins)XbandListCode.NativeFade.CopyTo(image,XbandListCode.Fade);
        }
        public static void Apply(Rom rom,byte[] target,List<Section> free){
            var settings=rom.Project.Engine??new EngineSettings();
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            bool change=settings.Values.ContainsKey(Key)||settings.Values.ContainsKey(MenuVisibility.Key)||settings.Values.Keys.Any(XbandRoulette.Resolve);
            if(!change&&!Active(target))return;
            var current=TitleMenuAllocation.Find(target);
            if(!change&&(current==null||!current.Enabled||!current.Legacy&&current.Maps==0))return;
            bool list=XbandRoulette.Get(settings,rom.Bytes);
            bool enabled=list||Get(settings,rom.Bytes);
            Bin.Require(!list||NativeStartupFlow.Get(settings,rom.Bytes,1)!=0,"XBAND level selection requires the title screen.");
            int clock=list?XbandRoulette.Clock(settings,rom.Bytes):-1;
            int maps=list?XbandRoulette.Mask(rom):0;
            int[] order=list?XbandRoulette.Slots(rom):new int[0];
            if(!enabled&&current==null)return;
            if(!enabled){
                var staged=(byte[])target.Clone();
                RestoreStart(staged,current);
                TitleMenuAllocation.NativeTitle(staged,TitleBehavior.Get(settings,rom.Bytes));
                byte[] dormant=TitleMenuAllocation.EncodeVersion(current.Address,current.Visibility,false,0,false,null,current.Clock);
                Bin.Require(dormant.Length==current.Size,"Title reservation changed size while disabling it.");
                Buffer.BlockCopy(dormant,0,staged,current.Address,dormant.Length);
                TitleBehavior.Read(staged);
                Commit(rom,target,staged,current.Address);
                return;
            }
            bool linked=list&&MapNames.Linked(target)!=null;
            bool direct=list&&order.Length!=0&&order[0]!=0&&
                (rom.Project.Placement!=null||current!=null&&current.DirectStart||
                Bin.U16(target,NativeStartupFlow.StartMap)==order[0]);
            int layout=0;
            if(list){
                XbandListCode.Verify(target);
                string[] titles=MapNames.Read(target);
                layout=XbandListCode.Layout(order.Select(i=>titles[i]).ToArray(),clock<128);
            }
            int visibility=settings.Values.ContainsKey(MenuVisibility.Key)||current==null?MenuVisibility.Get(settings,rom.Bytes):current.Visibility;
            if(current!=null&&current.Enabled&&current.Visibility==visibility&&!current.Legacy&&current.Maps==maps&&
                current.Clock==clock&&current.TextLayout==layout&&current.DirectStart==direct&&current.LinkedNames==linked&&current.Order.SequenceEqual(order))return;
            int size=list?TitleMenuAllocation.XbandSize:TitleMenuAllocation.SizeBytes;
            if(current!=null&&current.Size<size){
                // Changing from the standalone list to the larger optional panel
                // requires a fresh allocation. Release only the verified owner.
                RestoreStart(target,current);
                TitleMenuAllocation.NativeTitle(target,TitleBehavior.Get(settings,rom.Bytes));
                for(int p=current.Address;p<current.Address+current.Size;p++)target[p]=255;
                free.Add(new Section{Start=current.Address,Size=current.Size});
                rom.EngineBlocks.RemoveAll(b=>b.Kind==TitleMenuAllocation.Kind);
                current=null;
            }
            Func<Section,bool> fit=s=>s.Start>=0x1f0000&&s.Start+size<=0x200000&&s.Size>=size;
            if(EngineStorage.RequiresPacking(rom)||(current==null&&!free.Any(fit))){
                var pending=new List<int>();
                if(current==null)pending.Add(size);
                // Chord code is rebuilt at the end of the transaction. Preserve
                // its bank-local room even when a repack consumes its old slot.
                if(WeaponChordAllocation.Get(settings,rom.Bytes)&&WeaponChordAllocation.Find(target)==null){
                    pending.Add(WeaponChordAllocation.Size);
                    if(ControllerPollAllocation.Find(target)==null)pending.Add(ControllerPollAllocation.Size+16);
                }
                int[] sizes=pending.ToArray(),banks=Enumerable.Repeat(31,sizes.Length).ToArray();
                if(!EngineBankReservation.TryPack(rom,target,free,sizes,banks))
                    EngineBankReservation.TryPackWorld(rom,target,free,sizes,banks);
                current=TitleMenuAllocation.Find(target);
            }
            Bin.Require(!EngineStorage.RequiresPacking(rom),"Enable compact asset packing or free campaign space before adding the title or XBAND screen. "+rom.Budget.EnginePackingError);
            Section space=null;
            int destination;
            if(current!=null)destination=current.Address;
            else{
                space=free.Where(fit).OrderBy(s=>s.Size).FirstOrDefault();
                Bin.Require(space!=null,"The title or XBAND screen needs "+size+" contiguous bytes in ROM bank 1F. Enable compact asset packing or free campaign space. "+rom.Budget.EnginePackingError);
                destination=space.Start;
            }
            byte[] data=TitleMenuAllocation.EncodeVersion(destination,visibility,true,maps,false,order,clock,layout,direct,linked);
            var result=(byte[])target.Clone();
            RestoreStart(result,current);
            if(list)Bin.Require(Bin.Matches(result,TitleMenuPanel.LevelStore,TitleMenuPanel.NativeStore),"The new-game level store is already in use.");
            if(XbandListCode.Spins(maps,clock))Bin.Require(Bin.Matches(result,XbandListCode.Fade,XbandListCode.NativeFade),
                "Timed XBAND selection requires the original title fade. Turn off Timer and roulette for manual selection.");
            if(current==null){
                TitleBehavior.Read(result);
                Bin.Require(Bin.Matches(result,TitleMenuDisplayCode.Hook,TitleMenuDisplayCode.NativeCall)&&
                    Enumerable.Range(destination,size).All(i=>result[i]==255),"Title menu hook or destination occupied.");
            }
            if(current!=null&&current.Size>size){
                int tail=destination+size,bytes=current.Size-size;
                for(int p=tail;p<tail+bytes;p++)result[p]=255;
                free.Add(new Section{Start=tail,Size=bytes});
            }
            Buffer.BlockCopy(data,0,result,destination,data.Length);
            if(list)TitleMenuAllocation.NativeTitle(result,TitleBehavior.Get(settings,rom.Bytes));
            TitleMenuAllocation.Hooks(result,destination,maps,list);
            EngineStorage.Owned(result);
            Commit(rom,target,result,destination);
            if(space!=null){space.Start+=size;space.Size-=size;}
        }
        static void Commit(Rom rom,byte[] target,byte[] result,int address){
            var owner=TitleMenuAllocation.Read(result,address);
            rom.EngineBlocks.RemoveAll(b=>b.Kind==TitleMenuAllocation.Kind);
            rom.EngineBlocks.Add(owner.Blob());
            for(int i=0;i<target.Length;i++)if(target[i]!=result[i])rom.Budget.EnginePatched++;
            Buffer.BlockCopy(result,0,target,0,result.Length);
        }
    }
}
