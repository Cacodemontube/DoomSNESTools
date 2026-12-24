using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    [TypeConverter(typeof(FriendlyEnumConverter))]
    public enum SoloPlayerStart { PlayerOne,ShuffleOncePerLevel,ShuffleOnEveryRespawn }

    internal sealed class SoloStartAllocation {
        internal const int Kind=72,Header=32,Table=Header+SoloStartCode.Size;
        internal const string Key="xband.start";
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTSPN01");
        internal int Address,Mode;
        internal byte[] Data;
        static uint Hash(byte[] data){return ActorObjectTables.Hash(data,Table,data.Length-Table);}
        internal static SoloPlayerStart Get(EngineSettings settings,byte[] image){
            int mode;
            if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out mode)){
                Bin.Require(mode>=0&&mode<=2,"Choose a supported solo player start.");return (SoloPlayerStart)mode;
            }
            var owner=Find(image);return owner==null?SoloPlayerStart.PlayerOne:(SoloPlayerStart)owner.Mode;
        }
        internal static void Set(EngineSettings settings,byte[] image,SoloPlayerStart mode){
            Bin.Require(Enum.IsDefined(typeof(SoloPlayerStart),mode),"Choose a supported solo player start.");
            if(settings.Values==null)settings.Values=new Dictionary<string,int>();
            if(mode==Get(null,image))settings.Values.Remove(Key);else settings.Values[Key]=(int)mode;
        }
        static byte[] Locations(Rom rom,byte[] image,int mode,out string report){
            var table=new List<byte>(new byte[54]);table.Add(128);
            var locations=Enumerable.Repeat(54,27).ToArray();
            int[] slots=XbandRoulette.Slots(rom);
            var notes=new List<string>();
            foreach(int slot in slots){
                Map map=rom.Project.Maps.First(m=>m.Slot==slot);
                var masks=new SoloStartChecks(map,image,rom.Project.Engine).Masks(mode);
                if(masks.Length!=0){
                    locations[slot]=table.Count;
                    table.AddRange(masks);table.Add(128);
                }
                var totals=new[]{1,2,4}.Select(bit=>masks.Count(m=>(m&bit)!=0)).ToArray();
                notes.Add("E"+(slot/9+1)+"M"+(slot%9+1)+"   "+String.Join(" / ",totals)+" usable of "+masks.Length+
                    (totals.Contains(0)?"   Player 1 fallback where zero":""));
            }
            if(slots.Length>0&&!slots.Contains(0))locations[0]=locations[slots[0]];
            for(int i=0;i<27;i++){table[i*2]=(byte)locations[i];table[i*2+1]=(byte)(locations[i]>>8);}
            table.Add(0); // Last 16-bit read at the end marker stays in bank.
            report="Deathmatch starts by skill (easy / medium / hard)\r\n"+String.Join("\r\n",notes)+"\r\n";
            return table.ToArray();
        }
        static byte[] Build(int address,int mode,byte[] records){
            Bin.Require(mode==1||mode==2,"Unsupported solo start mode.");
            int size=Table+records.Length;
            Bin.Require(address>=0&&address+size<=0x200000&&(address&65535)+size<=65536&&records.Length>=56,
                "Solo spawn selection must fit a single native ROM bank.");
            var b=EngineStorage.Wrap(new byte[size-16],Kind,address>>16);
            Tag.CopyTo(b,16);Bin.W16(b,24,1);Bin.W16(b,26,mode);
            SoloStartCode.Build(address+Header,mode).CopyTo(b,Header);
            records.CopyTo(b,Table);
            uint hash=Hash(b);Bin.W16(b,28,(int)(hash&65535));Bin.W16(b,30,(int)(hash>>16));
            return b;
        }
        static bool Match(byte[] image,byte[][] hooks){
            for(int i=0;i<hooks.Length;i++)if(!Bin.Matches(image,SoloStartCode.Hooks[i],hooks[i]))return false;
            return true;
        }
        static int Patch(byte[] image,byte[][] hooks){
            int changed=0;
            for(int i=0;i<hooks.Length;i++)for(int j=0;j<hooks[i].Length;j++){
                int p=SoloStartCode.Hooks[i]+j;if(image[p]!=hooks[i][j]){image[p]=hooks[i][j];changed++;}
            }
            return changed;
        }
        internal static SoloStartAllocation Find(byte[] image){
            if(image==null||image.Length<0x200000||RomLayout.SourceBuilt(image))return null;
            int p=SoloStartCode.Position;
            if(image[p]!=0x22||image[p+3]<0x40||image[p+3]>0x5f)return null;
            int address=((image[p+3]-0x40)<<16)+Bin.U16(image,p+1)-Header-SoloStartCode.Pick;
            if(address<0||address+Table>0x200000||(!Bin.Matches(image,address+16,Tag)&&Bin.U16(image,address+8)!=Kind))return null;
            int length=Bin.U16(image,address+10)+16,mode=Bin.U16(image,address+26);
            Bin.Require(length>=Table+56&&address+length<=0x200000&&Match(image,SoloStartCode.Bridges(address)),
                "Solo start hooks or size differ from a verified build.");
            var records=Bin.Slice(image,address+Table,length-Table);
            var data=Build(address,mode,records);
            Bin.Require(Bin.Matches(image,address,data),"Solo start code or map masks were modified outside the tools.");
            return new SoloStartAllocation{Address=address,Mode=mode,Data=data};
        }
        internal EngineBlob Blob(){
            return new EngineBlob{Kind=Kind,RequiredBank=-1,InitialAddress=Address,Data=Data,
                Pointers=new[]{SoloStartCode.Title+1,SoloStartCode.Init+1,SoloStartCode.Position+1}};
        }
        internal static int Rebase(EngineBlob blob,byte[] image,int address){
            var data=Build(address,Bin.U16(blob.Data,26),Bin.Slice(blob.Data,Table,blob.Data.Length-Table));
            data.CopyTo(blob.Data,0);data.CopyTo(image,address);
            return Patch(image,SoloStartCode.Bridges(address));
        }
        static void Validate(byte[] image){
            Bin.Require(!RomLayout.SourceBuilt(image)&&Match(image,SoloStartCode.Native)
                &&Bin.Matches(image,SoloStartCode.Position-3,new byte[]{0x9d,4,0})
                &&Bin.Matches(image,SoloStartCode.Angle-4,new byte[]{0xa0,6,0,0xb7})
                &&Bin.Matches(image,0x1f3bb4,new byte[]{1,1,2,4,4}),
                "Solo starts require the 1995 USA title, initialization and level object routines.");
        }
        internal static void Apply(Rom rom,byte[] image,List<Section> free){
            int mode=(int)Get(rom.Project.Engine,rom.Bytes);
            var old=Find(image);
            if(old==null&&mode==0)return;
            if(old==null)Validate(image);
            string report=null;
            var records=mode==0?null:Locations(rom,image,XbandPractice.Get(rom.Project.Engine,image),out report);
            int size=mode==0?0:Table+records.Length;
            if(old!=null){
                rom.EngineBlocks.RemoveAll(n=>n.Kind==Kind);
                if(old.Data.Length!=size){
                    rom.Budget.EnginePatched+=Patch(image,SoloStartCode.Native);
                    for(int i=old.Address;i<old.Address+old.Data.Length;i++)image[i]=255;
                    free.Add(new Section{Start=old.Address,Size=old.Data.Length});
                    old=null;
                }
            }
            if(mode==0)return;
            int address;
            if(old!=null)address=old.Address;
            else{
                Func<Section,bool> fits=s=>s.Start>=0&&s.Start+size<=0x200000&&(s.Start&65535)+size<=65536&&s.Size>=size;
                int[] need={size},banks={-1};
                if(!free.Any(fits))Bin.Require(EngineBankReservation.TryPack(rom,image,free,need,banks)||
                    EngineBankReservation.TryPackWorld(rom,image,free,need,banks),
                    "Solo start shuffle needs "+size+" bytes in a native ROM bank. "+rom.Budget.EnginePackingError);
                var section=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();
                Bin.Require(section!=null,"The solo start reservation cannot be placed in native ROM.");
                address=section.Start;section.Start+=size;section.Size-=size;
            }
            var owner=new SoloStartAllocation{Address=address,Mode=mode,Data=Build(address,mode,records)};
            owner.Data.CopyTo(image,address);
            rom.Budget.EnginePatched+=Patch(image,SoloStartCode.Bridges(address));
            rom.EngineBlocks.Add(owner.Blob());rom.Budget.EngineAllocated+=size;
            if(old!=null)rom.Budget.Capacity+=size;
            rom.Budget.XbandReport+=(mode==1?"Solo spawn shuffle once per level. ":"Solo spawn shuffle on each respawn. ")+report;
        }
    }
}
