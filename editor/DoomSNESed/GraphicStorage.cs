using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
    public static class GraphicStorage {
        // Packed ROMs may share a short graphic stream with CPU-uploaded data.
        // Replacing every visual reference does not make those bytes free while
        // another asset still reads them (notably small SPC initialization chunks).
        static void ProtectShared(byte[] bytes,bool[] mask){
            Action<int,int> keep=(address,size)=>{Bin.Require(address>=0&&size>=0&&address<=bytes.Length-size,"Shared asset range exceeds ROM.");for(int p=address;p<Math.Min(mask.Length,address+size);p++)mask[p]=true;};
            int table=AudioRom.ChunkAddress(bytes),count=AudioRom.ChunkCount(bytes),lists=AudioRom.ListAddress(bytes),turbo=AudioRom.TurboAddress(bytes);
            keep(table,count*5);keep(lists,AudioRom.ListEnd(bytes)-lists);keep(RomLayout.At(bytes,AudioRom.Index),96);keep(turbo,NativeCompression.EncodedSize(bytes,turbo));
            for(int id=0;id<count;id++){int entry=table+id*5,encoded=Bin.U16(bytes,entry+3);keep(GraphicsAssets.Address(bytes,entry),(encoded&32768)!=0?(encoded&32767)+2:encoded);}
            byte[] sounds=NativeCompression.Decode(bytes,turbo);for(int effect=0;effect<sounds.Length/6;effect++)if(sounds[effect*6]!=0)keep(GraphicsAssets.Address(sounds,effect*6+1),Bin.U16(sounds,effect*6+4));
            foreach(int original in ScreenAssets.Tables.Skip(1)){int root=RomLayout.At(bytes,original),rows=original==ScreenAssets.Tables[1]?3:4;keep(root,rows*16);for(int row=0;row<rows;row++){int entry=root+row*16,p=GraphicsAssets.Address(bytes,entry+2);keep(p,(Bin.U16(bytes,entry)&0x4000)!=0?Bin.U16(bytes,entry+10):NativeCompression.EncodedSize(bytes,p));}}
            foreach(int original in new[]{0x1f5d84,0x1ff08f,0x1ff5f3,0x1fa3cc,0x1fa3ec,0x1fa1a0,0x1fa1c0,0x1fa1b0}){int entry=RomLayout.At(bytes,original),p=GraphicsAssets.Address(bytes,entry);keep(entry,3);keep(p,NativeCompression.EncodedSize(bytes,p));}
            var linkedNames=MapNames.Linked(bytes);if(linkedNames!=null)keep(linkedNames.Start,linkedNames.Size);
            for(int i=0;i<TextAssets.CreditCount;i++){int entry=RomLayout.At(bytes,TextAssets.Credits)+i*6;keep(entry,6);keep(GraphicsAssets.Address(bytes,entry+2),bytes[entry+5]);}
            foreach(var line in CopyrightAssets.Read(bytes)){int entry=RomLayout.At(bytes,CopyrightAssets.Table)+line.Record*6;keep(entry,6);keep(GraphicsAssets.Address(bytes,entry+2),bytes[entry+5]);}
            for(int weapon=0;weapon<8;weapon++){int owner=WeaponCutStorage.Find(bytes,weapon);if(owner>=0)keep(owner,Bin.U16(bytes,owner+18));for(int part=0;part<4;part++)keep(WeaponCutStorage.Part(bytes,weapon,part),WeaponCutStorage.Length(bytes,weapon,part));}
            foreach(var range in AddedSoundProtection.Ranges(bytes))keep(range.Start,range.Size);keep(RomLayout.At(bytes,PickupFont.Address),PickupFont.Bytes);foreach(var owner in EngineStorage.Owned(bytes))keep(owner.InitialAddress,owner.Data.Length);
        }
        public static void ReserveWindow(Rom rom,byte[] target,List<Section> free,ref int used,bool force=false){
            if(target.Length<0x400000||!force&&!rom.Project.Graphics.Any(a=>a.Screen==0&&(a.Sprite||a.Id>=4)))return;
            // Catalog-owned tables must move and be re-sealed together. The
            // caller's reservation/compactor fallback handles that graph.
            if(AddedSoundCatalog.Find(target)!=null)return;
            int oldTable=AudioRom.ChunkAddress(rom.Bytes);byte[] table=new byte[512*5];Buffer.BlockCopy(rom.Bytes,oldTable,table,0,(oldTable==AudioRom.Chunks?371:512)*5);
            // Move a few large CPU-uploaded sample chunks, byte for byte, out
            // of the Super FX window. Their SPC destinations stay unchanged.
            var chunks=Enumerable.Range(0,371).Select(i=>new{Id=i,Address=GraphicsAssets.Address(rom.Bytes,oldTable+i*5),Encoded=Bin.U16(rom.Bytes,oldTable+i*5+3)}).Select(c=>new{c.Id,c.Address,c.Encoded,Size=(c.Encoded&32768)!=0?(c.Encoded&32767)+2:c.Encoded}).Where(c=>(c.Encoded&32768)!=0&&c.Size>=4096&&c.Address>=0x10000&&c.Address+c.Size<0xed652).OrderByDescending(c=>c.Size).Take(3).ToArray();
            var reclaimed=new List<Section>();foreach(var c in chunks){int address=GraphicsAssets.Store(target,rom.Bytes.Skip(c.Address).Take(c.Size).ToArray(),free,ref used);Bin.W16(table,c.Id*5,address);table[c.Id*5+2]=GraphicsAssets.CpuBank(address);reclaimed.Add(new Section{Start=c.Address,Size=c.Size});}
            int tableAddress=GraphicsAssets.Store(target,table,free,ref used);foreach(int operand in new[]{0xefe0f,0xefe14,0xefe1c}){int offset=GraphicsAssets.Address(rom.Bytes,operand)-oldTable;Bin.W16(target,operand,tableAddress+offset);target[operand+2]=GraphicsAssets.CpuBank(tableAddress+offset);}int oldLists=AudioRom.ListAddress(rom.Bytes);int listAddress=GraphicsAssets.Store(target,rom.Bytes.Skip(oldLists).Take(AudioRom.ListEnd(rom.Bytes)-oldLists).ToArray(),free,ref used);foreach(int operand in new[]{0xefdd7,0xefdec,0xefe01}){Bin.W16(target,operand,listAddress);target[operand+2]=GraphicsAssets.CpuBank(listAddress);}var held=new bool[0x200000];ProtectShared(target,held);foreach(var asset in GraphicsAssets.World(target)){for(int x=0;x<asset.Width;x++){int start=GraphicsAssets.Address(target,asset.Header+2+x*3),end=End(target,asset,start);for(int p=start;p<Math.Min(held.Length,end);p++)held[p]=true;}for(int p=asset.Header;p<Math.Min(held.Length,asset.Header+2+asset.Width*3);p++)held[p]=true;}foreach(var span in free)for(int p=span.Start;p<Math.Min(held.Length,span.Start+span.Size);p++)held[p]=true;var available=new bool[held.Length];foreach(var span in reclaimed)for(int p=span.Start;p<Math.Min(available.Length,span.Start+span.Size);p++)available[p]=true;reclaimed.Clear();for(int p=0;p<available.Length;){if(!available[p]||held[p]){p++;continue;}int start=p;while(p<available.Length&&available[p]&&!held[p]&&(p==start||(p&65535)!=0))p++;reclaimed.Add(new Section{Start=start,Size=p-start});}free.AddRange(reclaimed);rom.Budget.Capacity+=reclaimed.Sum(s=>s.Size);
        }
        // Super FX wall/sprite reads address the original 2 MiB ROM window.
        // Expanded banks remain available for CPU-loaded screens and audio.
        internal static int End(byte[] bytes,NativeGraphic asset,int p){int y=0;while(y<asset.Height){Bin.Require(p+2<bytes.Length,"Invalid native graphic column.");int value=bytes[p++];if(asset.Sprite){if(value!=0){y++;continue;}int run=(sbyte)bytes[p++];if(run==0)break;y+=Math.Abs(run);if(run<0)p++;}else{int run=(sbyte)value;Bin.Require(run!=0,"Invalid wall column.");y+=Math.Abs(run);p+=run<0?1:run;}}if(asset.Sprite&&y>=asset.Height&&p+1<bytes.Length&&bytes[p]==0&&bytes[p+1]==0)p+=2;return p;}
        public static List<Section> Reclaim(Rom rom,List<GraphicReplacement> replacements=null,List<Section> retained=null){replacements=replacements??rom.Project.Graphics;var available=new bool[0x200000];var protectedBytes=new bool[0x200000];foreach(var asset in GraphicsAssets.World(rom.Bytes)){bool replaced=replacements.Any(a=>a.Screen==0&&a.Sprite==asset.Sprite&&a.Id==asset.Id)||asset.Sprite&&asset.Id>=232&&rom.Project.CustomSprites!=null;if(rom.CustomSpriteColumnsPending&&asset.Sprite&&asset.Id>=232)replaced=false;
            for(int x=0;x<asset.Width;x++){int start=GraphicsAssets.Address(rom.Bytes,asset.Header+2+x*3),end=End(rom.Bytes,asset,start);for(int p=start;p<Math.Min(end,available.Length);p++)if(replaced)available[p]=true;else protectedBytes[p]=true;}
        }
        ProtectShared(rom.Bytes,protectedBytes);foreach(var asset in GraphicsAssets.World(rom.Bytes))for(int p=asset.Header;p<Math.Min(protectedBytes.Length,asset.Header+2+asset.Width*3);p++)protectedBytes[p]=true;
        if(retained!=null)foreach(var keep in retained)for(int p=keep.Start;p<Math.Min(protectedBytes.Length,keep.Start+keep.Size);p++)protectedBytes[p]=true;
        var result=new List<Section>();for(int p=0;p<available.Length;){if(!available[p]||protectedBytes[p]){p++;continue;}int start=p;while(p<available.Length&&available[p]&&!protectedBytes[p]&&(p==start||(p&65535)!=0))p++;result.Add(new Section{Start=start,Size=p-start});}return result;}
    }
}








