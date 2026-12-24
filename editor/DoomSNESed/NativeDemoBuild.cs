using System;
using System.Linq;
using System.Collections.Generic;

namespace DoomSNESed {
    public static class NativeDemoBuild {
        static NativeDemoProject Resolve(Rom rom){
            return NativeDemoLevel.Bind(rom,NativeDemoOptions.Current(rom.Project.Engine,rom.Bytes));
        }
        public static bool Needs(Rom rom){
            var project=Resolve(rom);
            if(project==null)return false;
            if(project.Removed)return NativeDemoProject.Import(rom.Bytes)!=null;
            return project.Enabled||project.Data!=null;
        }
        static bool DemoBlock(EngineBlob blob){
            return blob.Kind==NativeDemoReservation.Kind||blob.Kind==NativeDemoAllocation.Kind||blob.Kind==NativeDemoStreams.Kind;
        }
        static void Free(byte[] target,List<Section> free,int address,int length){
            for(int i=0;i<length;i++)target[address+i]=255;
            free.Add(new Section{Start=address,Size=length});
        }
        static int Store(byte[] target,List<Section> free,byte[] data,ref int used,int original=-1){
            // Preserve a validated bank-local allocation when its size is unchanged.
            // Removing the complete extent from 'free' prevents a later asset from
            // claiming it between the staging and hook-installation passes.
            if(original>=0){
                var previous=free.FirstOrDefault(s=>s.Start==original&&s.Size==data.Length);
                if(previous!=null){
                    free.Remove(previous);Buffer.BlockCopy(data,0,target,original,data.Length);
                    used+=data.Length;return original;
                }
            }
            var choices=free.Where(s=>s.Start>=0x200000&&s.Size>=data.Length).ToList();
            Bin.Require(choices.Count>0,"Native demo compilation needs staging space. Remove a recording or reduce other imports.");
            return GraphicsAssets.Store(target,data,choices,ref used);
        }
        public static void Prepare(Rom rom,byte[] target,List<Section> free){
            var project=Resolve(rom);
            if(project==null||!project.Removed&&!project.Enabled&&project.Data==null)return;
            var settings=rom.Project.Engine??new EngineSettings();
            Bin.Require(!project.Enabled||!TitleBehavior.Get(settings,rom.Bytes),"Automatic demo playback requires title timeout. Disable Wait for button or the title-screen menu first.");
            Bin.Require(!project.Enabled||NativeStartupFlow.Get(settings,rom.Bytes,1)!=0,"Demo playback needs a visible title screen.");
            var owner=NativeDemoAllocation.Find(target);
            if(owner!=null){
                var streams=owner.StreamBlobs(target).ToList();
                byte[] predecessor=owner.PredecessorView(target);
                Buffer.BlockCopy(predecessor,0,target,0,target.Length);
                Free(target,free,owner.Address,owner.Size);
                foreach(var stream in streams)Free(target,free,stream.InitialAddress,stream.Data.Length);
            }
            var pending=EngineStorage.Owned(target).Where(DemoBlock).ToArray();
            Bin.Require(pending.Count(b=>b.Kind==NativeDemoReservation.Kind)<=1,"Duplicate native demo staging reservation.");
            foreach(var old in pending)Free(target,free,old.InitialAddress,old.Data.Length);
            rom.EngineBlocks.RemoveAll(DemoBlock);
            if(project.Removed)return;

            bool mouse=MouseLoaderFormat.Find(target)!=null||NativeDemoOptions.UsesMouse(settings,rom.Bytes);
            int used=0;
            if(project.UsesPlaylist()){
                var entries=project.Entries();
                for(int i=0;i<entries.Count;i++){
                    var entry=entries[i];
                    BuildProgress.Step(39,"Staging title demo "+(i+1)+" of "+entries.Count,NativeDemoLevel.MapId(entry.Slot)+"  /  "+entry.Data.Length+" input bytes");
                    int previous=owner!=null&&owner.Streams!=null&&i<owner.Streams.Length?owner.Streams[i]:-1;
                    int clip=Store(target,free,NativeDemoStreams.Encode(entry,i),ref used,previous);
                    rom.EngineBlocks.Add(NativeDemoStreams.Blob(target,clip));
                }
            }
            byte[] data=NativeDemoReservation.Encode(project,mouse);
            int address=Store(target,free,data,ref used,owner==null?-1:owner.Address);
            rom.EngineBlocks.Add(NativeDemoReservation.Read(target,address));
            rom.Budget.EngineAllocated+=used;
        }
        public static byte[] Finish(Rom rom,byte[] result){
            var reservations=EngineStorage.Owned(result).Where(b=>b.Kind==NativeDemoReservation.Kind).ToArray();
            if(reservations.Length==0){
                if(Needs(rom)){
                    var completed=NativeDemoAllocation.Find(result);var wanted=Resolve(rom);
                    Bin.Require(wanted.Removed?completed==null:completed!=null&&completed.Project.SamePlayback(wanted),"Compilation lost the requested native demo list or playback state.");
                }
                return result;
            }
            Bin.Require(reservations.Length==1,"Duplicate native demo staging reservations.");
            if(result.Length>0x200000||reservations[0].InitialAddress>>16!=31){
                byte[] packed;
                BuildProgress.Step(86,"Packing native demos","Fitting the player in bank 5F and locating controller recordings in available ROM banks");
                if(RomCompactor.TryCompactWithDiagnostics(rom,result,out packed,null))result=packed;
                else Bin.Require(rom.Project.AllowExpandedAssets&&reservations[0].InitialAddress>>16==31,
                    "Native demos do not fit. Remove or shorten a recording, or reduce other imports. "+rom.Budget.EnginePackingError);
                reservations=EngineStorage.Owned(result).Where(b=>b.Kind==NativeDemoReservation.Kind).ToArray();
                Bin.Require(reservations.Length==1&&reservations[0].InitialAddress>>16==31,"Packing lost the native demo reservation or left it outside bank 5F.");
            }
            var reservation=reservations[0];
            int[] addresses;
            var project=NativeDemoReservation.Project(result,reservation.InitialAddress,out addresses);
            Bin.Require(project.SamePlayback(Resolve(rom)),"The staged demo list differs from the requested recordings.");
            byte[] encoded=NativeDemoAllocation.EncodeProject(result,reservation.InitialAddress,project,addresses);
            Bin.Require(encoded.Length<=reservation.Data.Length,"Native demo input helpers outgrew their reservation.");
            for(int i=0;i<reservation.Data.Length;i++)result[reservation.InitialAddress+i]=255;
            var owner=NativeDemoAllocation.InstallProject(result,reservation.InitialAddress,project,addresses);
            rom.EngineBlocks.RemoveAll(DemoBlock);rom.EngineBlocks.Add(owner.Blob(result));rom.EngineBlocks.AddRange(owner.StreamBlobs(result));
            EngineStorage.AccountRetained(rom,result);WadConverter.Checksum(result);
            rom.Budget.OutputBytes=result.Length;
            rom.Budget.ReusableFree=Math.Max(0,rom.Budget.Capacity-rom.Budget.Maps-rom.Budget.Graphics-rom.Budget.Music-rom.Budget.Sounds-rom.Budget.EngineAllocated);
            return result;
        }
    }
}