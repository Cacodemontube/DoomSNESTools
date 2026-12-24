using System;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // Even versions are active, odd versions retain their reserved space.
    // v2/v3 original panel, v4/v5 title overlay, v6/v7 standalone XBAND.
    public sealed class TitleMenuAllocation {
        public const int Kind=33,Prefix=32,Display=16+Prefix,Poll=Display+TitleMenuDisplayCode.Size,
            PollLength=2049,SizeBytes=Poll+PollLength,XbandSize=1536;
        static readonly byte[] tag=Encoding.ASCII.GetBytes("DSTTIT02");
        static readonly byte[] nativePoll={0xad,0xf4,6};
        public int Maps{get;private set;}
        internal int[] Order{get;private set;}
        internal bool Legacy{get;private set;}
        internal int Clock{get;private set;}
        internal int TextLayout{get;private set;}
        internal bool DirectStart{get;private set;}
        internal bool LinkedNames{get;private set;}
        internal bool PostTitle{get{return Enabled&&Clock>=0;}}
        internal bool Spins{get{return PostTitle&&XbandListCode.Spins(Maps,Clock);}}
        public int Address{get;private set;}
        public int Size{get;private set;}
        public int Visibility{get;private set;}
        public bool Enabled{get;private set;}

        public static byte[] Encode(int address,int visibility){return Encode(address,visibility,true);}
        public static byte[] Encode(int address,int visibility,bool enabled,int maps=0,int[] order=null){
            return EncodeVersion(address,visibility,enabled,maps,false,order);
        }
        internal static byte[] EncodeVersion(int address,int visibility,bool enabled,int maps,bool legacy,int[] order=null,int clock=-1,int layout=0,bool direct=false,bool linked=false){
            Bin.Require(!(direct||linked)||clock>=0&&enabled&&maps!=0,"Invalid XBAND start setting.");
            Bin.Require(layout==0||clock>=0&&enabled&&(layout==22||layout==24||layout==27),"Invalid XBAND text layout.");
            Bin.Require(maps>=0&&maps<0x8000000&&(maps==0||enabled&&!legacy),"Invalid title level selection.");
            Bin.Require(clock==-1||!legacy&&(!enabled||maps!=0)&&clock>=1&&clock<=255&&(clock&127)>0&&(clock&127)<=99,"Invalid XBAND countdown.");
            TitleMenuInputCode.Actions(visibility);
            int size=(clock>=0?XbandSize:SizeBytes)-16;
            Bin.Require(address>=0x1f0000&&address+16+size<=0x200000,"Title menu allocation must fit bank 5F.");
            var data=new byte[size];
            Buffer.BlockCopy(tag,0,data,0,8);
            Bin.W16(data,8,(clock>=0?6:legacy?2:4)+(enabled?0:1));
            Bin.W16(data,20,maps);Bin.W16(data,22,maps>>16);
            Bin.W16(data,10,visibility);Bin.W16(data,12,address+16);Bin.W16(data,14,size);
            uint hash=2166136261;
            foreach(byte v in data.Skip(8).Take(8))hash=unchecked((hash^v)*16777619);
            Bin.W16(data,16,(int)(hash&65535));Bin.W16(data,18,(int)(hash>>16));
            if(!legacy){
                var slots=order??Enumerable.Range(0,27).Where(s=>(maps&(1<<s))!=0).ToArray();
                Bin.Require(slots.Length<=27&&slots.Distinct().Count()==slots.Length&&slots.All(i=>i>=0&&i<27)
                    &&!slots.Skip(1).Contains(0)&&slots.Aggregate(0,(mask,i)=>mask|(1<<i))==maps,"Invalid title campaign route.");
                if(clock>=0){data[25]=(byte)clock;data[26]=(byte)layout;data[27]=(byte)(direct?1:0);data[28]=(byte)(linked?1:0);}
                var panel=clock>=0?(enabled?XbandListCode.Build(address+Display,slots,clock>=128?0:clock,layout,direct,linked):new byte[0])
                    :TitleMenuPanel.Build(address+Display,visibility,slots);
                Buffer.BlockCopy(panel,0,data,Prefix,panel.Length);
                if(XbandListCode.Spins(maps,clock))
                    XbandListCode.SeedCode.CopyTo(data,XbandListCode.SeedOffset-16);
                // Keep custom PWAD ordering, including a first level aliased to E1M1.
                if(!slots.SequenceEqual(slots.OrderBy(s=>s))){
                    data[24]=(byte)slots.Length;
                    for(int i=0;i<slots.Length;i++)data[size-27+i]=(byte)slots[i];
                }
            }else{
                byte[] display=TitleMenuDisplayCode.Build(address+Display,true,true,false),
                    poll=TitleMenuPollCode.Build(address+Poll,false,true,true,visibility);
                Buffer.BlockCopy(display,0,data,Prefix,display.Length);
                Bin.Require(poll.Skip(PollLength).All(v=>v==0xea),"Title poll grew beyond owned executable size.");
                Buffer.BlockCopy(poll,0,data,Prefix+display.Length,PollLength);
            }
            return EngineStorage.Wrap(data,Kind,31);
        }
        static int[] Route(byte[] source,int address,int size,int mask){
            int length=source[address+40];
            Bin.Require(length<=27,"Invalid XBAND route length.");
            return length==0?Enumerable.Range(0,27).Where(i=>(mask&(1<<i))!=0).ToArray():
                Enumerable.Range(0,length).Select(i=>(int)source[address+size-27+i]).ToArray();
        }
        public static TitleMenuAllocation ReadPayload(byte[] rom,int address){
            Bin.Require(rom!=null&&address>=0x1f0000&&address<=Math.Min(rom.Length,0x200000)-XbandSize,"Title menu metadata outside bank 5F.");
            int visibility=Bin.U16(rom,address+26),version=Bin.U16(rom,address+24);
            Bin.Require(version>=2&&version<=7,"Unsupported title ownership version.");
            int size=version>=6?XbandSize:SizeBytes;
            Bin.Require(address+size<=0x200000&&Bin.U16(rom,address+30)==size-16,"Invalid title allocation size.");
            bool enabled=(version&1)==0;
            int maps=Bin.U16(rom,address+36)|(Bin.U16(rom,address+38)<<16);
            int clock=version>=6?rom[address+41]:-1;
            var order=Route(rom,address,size,maps);
            int layout=version>=6?rom[address+42]:0;
            bool direct=version>=6&&rom[address+43]!=0,linked=version>=6&&rom[address+44]!=0;
            byte[] expected=EncodeVersion(address,visibility,enabled,maps,version<=3,order,clock,layout,direct,linked);
            Bin.Require(Bin.Matches(rom,address,expected),"Title menu metadata or executable differs.");
            return new TitleMenuAllocation{Address=address,Size=expected.Length,Visibility=visibility,Enabled=enabled,
                Legacy=version<=3,Maps=maps,Order=order,Clock=clock,TextLayout=layout,DirectStart=direct,LinkedNames=linked};
        }
        static byte[] DisplayBridge(int address){return new byte[]{0x22,(byte)(address+Display),(byte)((address+Display)>>8),0x5f};}
        static byte[] PollBridge(int address){return new byte[]{0x20,(byte)(address+Poll),(byte)((address+Poll)>>8)};}
        public static TitleMenuAllocation Read(byte[] rom,int address){
            var value=ReadPayload(rom,address);
            bool valid=value.Enabled&&!value.PostTitle?
                Bin.Matches(rom,TitleMenuDisplayCode.Hook,DisplayBridge(address))&&
                Bin.Matches(rom,TitleMenuPollCode.Hook,PollBridge(address))&&rom[TitleBehavior.Branch]==0x80:
                Bin.Matches(rom,TitleMenuDisplayCode.Hook,TitleMenuDisplayCode.NativeCall)&&
                Bin.Matches(rom,TitleMenuPollCode.Hook,nativePoll)&&(rom[TitleBehavior.Branch]==0x10||rom[TitleBehavior.Branch]==0x80);
            if(value.Maps!=0)valid&=Bin.Matches(rom,TitleMenuPanel.LevelStore,value.PostTitle?
                XbandListCode.Bridge(address):TitleMenuPanel.LevelBridge(address));
            if(value.Spins)valid&=Bin.Matches(rom,XbandListCode.Fade,XbandListCode.FadeBridge(address));
            Bin.Require(valid,"Title menu hooks differ.");
            return value;
        }
        public static TitleMenuAllocation Find(byte[] rom){
            rom=NativeDemoAllocation.UnwrapActive(rom);
            if(rom==null||rom.Length<0x200000)return null;
            if(rom[TitleMenuDisplayCode.Hook]==0x22&&rom[TitleMenuDisplayCode.Hook+3]==0x5f){
                int address=0x1f0000+Bin.U16(rom,TitleMenuDisplayCode.Hook+1)-Display;
                if(address<0x1f0000||address+24>0x200000||!Bin.Matches(rom,address+16,tag))return null;
                return Read(rom,address);
            }
            if(rom[TitleMenuPanel.LevelStore]==0x20){
                int address=0x1f0000+Bin.U16(rom,TitleMenuPanel.LevelStore+1)-Display;
                if(address>=0x1f0000&&address+24<=0x200000&&Bin.Matches(rom,address+16,tag))return Read(rom,address);
            }
            TitleMenuAllocation dormant=null;
            for(int p=0x1f0010;p<=0x200000-XbandSize+16;p++){
                if(rom[p]!=tag[0]||!Bin.Matches(rom,p,tag))continue;
                int version=Bin.U16(rom,p+8);
                if(version!=3&&version!=5&&version!=6&&version!=7)continue;
                // Compaction can leave a stale payload with a cleared header.
                if(Enumerable.Range(p-16,16).All(i=>rom[i]==0))continue;
                Bin.Require(dormant==null,"Duplicate title allocations.");
                dormant=Read(rom,p-16);p+=dormant.Size-1;
            }
            return dormant;
        }
        public EngineBlob Blob(){
            return new EngineBlob{InitialAddress=Address,RequiredBank=31,Kind=Kind,
                Data=EncodeVersion(Address,Visibility,Enabled,Maps,Legacy,Order,Clock,TextLayout,DirectStart,LinkedNames),
                Pointers=!Enabled?new int[0]:Spins?new[]{TitleMenuPanel.LevelStore+1,XbandListCode.Fade+1}:
                    PostTitle?new[]{TitleMenuPanel.LevelStore+1}:Maps==0?
                    new[]{TitleMenuDisplayCode.Hook+1,TitleMenuPollCode.Hook+1}:
                    new[]{TitleMenuDisplayCode.Hook+1,TitleMenuPollCode.Hook+1,TitleMenuPanel.LevelStore+1}};
        }
        internal static int Rebase(EngineBlob blob,Rom source,byte[] target,int address){
            int version=Bin.U16(blob.Data,24),maps=Bin.U16(blob.Data,36)|(Bin.U16(blob.Data,38)<<16);
            bool enabled=(version&1)==0;
            byte[] data=EncodeVersion(address,Bin.U16(blob.Data,26),enabled,maps,version<=3,Route(blob.Data,0,blob.Data.Length,maps),version>=6?blob.Data[41]:-1,version>=6?blob.Data[42]:0,version>=6&&blob.Data[43]!=0,version>=6&&blob.Data[44]!=0);
            Bin.Require(data.Length==blob.Data.Length,"Title menu relocation changed size.");
            Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);
            if(!enabled)return 0;
            int changed=0;
            Action<int,byte[]> write=(hook,bytes)=>{
                for(int i=0;i<bytes.Length;i++){
                    if(source.Bytes[hook+i]!=bytes[i])changed++;
                    target[hook+i]=bytes[i];
                }
            };
            if(maps!=0)write(TitleMenuPanel.LevelStore,version==6?XbandListCode.Bridge(address):TitleMenuPanel.LevelBridge(address));
            if(version==6&&XbandListCode.Spins(maps,data[41]))write(XbandListCode.Fade,XbandListCode.FadeBridge(address));
            if(version!=6){
                write(TitleMenuDisplayCode.Hook,DisplayBridge(address));
                write(TitleMenuPollCode.Hook,PollBridge(address));
                write(TitleBehavior.Branch,new byte[]{0x80});
            }
            return changed;
        }
        internal static void NativeTitle(byte[] rom,bool wait){
            Buffer.BlockCopy(TitleMenuDisplayCode.NativeCall,0,rom,TitleMenuDisplayCode.Hook,4);
            Buffer.BlockCopy(nativePoll,0,rom,TitleMenuPollCode.Hook,3);
            rom[TitleBehavior.Branch]=(byte)(wait?0x80:0x10);
        }
        internal static void Hooks(byte[] rom,int address,int maps=0,bool postTitle=false){
            if(maps!=0)Buffer.BlockCopy(postTitle?XbandListCode.Bridge(address):TitleMenuPanel.LevelBridge(address),0,rom,TitleMenuPanel.LevelStore,3);
            if(postTitle){
                if(XbandListCode.Spins(maps,rom[address+41]))XbandListCode.FadeBridge(address).CopyTo(rom,XbandListCode.Fade);
                return;
            }
            Buffer.BlockCopy(DisplayBridge(address),0,rom,TitleMenuDisplayCode.Hook,4);
            Buffer.BlockCopy(PollBridge(address),0,rom,TitleMenuPollCode.Hook,3);
            rom[TitleBehavior.Branch]=0x80;
        }
  public static TitleMenuAllocation InstallPrototype(byte[] rom,int address,int visibility){
   TitleBehavior.Read(rom);Bin.Require(Bin.Matches(rom,TitleMenuDisplayCode.Hook,TitleMenuDisplayCode.NativeCall),"Native title text call differs.");byte[] data=Encode(address,visibility);Bin.Require(address+data.Length<=rom.Length&&Enumerable.Range(address,data.Length).All(i=>rom[i]==255),"Title menu destination occupied.");var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,address,data.Length);Hooks(staged,address);var value=Read(staged,address);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return value;
  }
  public static TitleMenuAllocation RelocatePrototype(byte[] rom,int source,int destination){
   var current=Read(rom,source);if(source==destination)return current;byte[] data=EncodeVersion(destination,current.Visibility,current.Enabled,current.Maps,current.Legacy,current.Order,current.Clock,current.TextLayout,current.DirectStart,current.LinkedNames);Bin.Require(destination+data.Length<=source||destination>=source+current.Size,"Title menu relocation overlaps source.");Bin.Require(destination+data.Length<=rom.Length&&Enumerable.Range(destination,data.Length).All(i=>rom[i]==255),"Title menu destination occupied.");var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,destination,data.Length);if(current.Enabled)Hooks(staged,destination,current.Maps,current.PostTitle);for(int i=0;i<current.Size;i++)staged[source+i]=255;var value=Read(staged,destination);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return value;
  }
 }
}
