using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    public static partial class MapNames {
        // rllevels.a reads EMNames from bank 5F with 16-bit Y offsets.
        // Leave that code intact for an ordinary retail-sized list. A larger
        // PWAD list gets one bank-local, tagged allocation. Short readers in
        // the former table let both the automap and XBAND use the same bytes.
        const int Scan=0x1f320b,Copy=0x1f3217,Header=10;
        internal const int ReadX=Address+12,ReadNextX=ReadX+5,ReadAdvanceY=ReadNextX+5,ReadY=ReadAdvanceY+10;
        internal const int LongCapacity=(MaxLength+1)*27;
        static readonly byte[] LinkTag=Encoding.ASCII.GetBytes("DSTEMN01");
        static readonly byte[] NameTag=Encoding.ASCII.GetBytes("DSTNAM01");
        static readonly byte[] StockReader={0xc8,0xb9,0xb8,0x37,0xd0,0xfa,0xc8,0x80,0xf4,0xa2,0,0,0xb9,0xb8,0x37};
        static byte[] ScanCode(bool link){
            var bytes=(byte[])StockReader.Clone();
            // The original loop skips the first character before testing
            // for a zero terminator. For a cleared row, read Y-1 after INY
            // and omit the extra increment so the next row stays aligned.
            bytes[6]=0xea;
            if(!link){bytes[2]--;return bytes;}
            bytes[0]=0xea;bytes[1]=0x20;Bin.W16(bytes,2,ReadAdvanceY);
            bytes[Copy-Scan]=0x20;Bin.W16(bytes,Copy-Scan+1,ReadY);
            return bytes;
        }
        static byte[] Reader(int block,int size){
            var data=new byte[ReadY+9-Address];
            Buffer.BlockCopy(LinkTag,0,data,0,8);
            Bin.W16(data,8,size);
            foreach(int read in new[]{ReadX,ReadNextX}){
                int pos=read-Address,address=block+Header+(read==ReadNextX?1:0);
                data[pos]=0xbf;Bin.W16(data,pos+1,address);data[pos+3]=GraphicsAssets.CpuBank(address);data[pos+4]=0x60;
            }
            // PHX, TYX, JSR ReadX, PLX, optional INY, CMP #0, RTS.
            // Restore Z after pulling X, since both callers test it.
            foreach(int read in new[]{ReadAdvanceY,ReadY}){
                int at=read-Address;
                data[at++]=0xda;data[at++]=0xbb;data[at++]=0x20;Bin.W16(data,at,ReadX);at+=2;
                data[at++]=0xfa;if(read==ReadAdvanceY)data[at++]=0xc8;
                data[at++]=0xc9;data[at++]=0;data[at]=0x60;
            }
            return data;
        }
        internal static Section Linked(byte[] bytes){
            if(!Bin.Matches(bytes,Address,LinkTag))return null;
            int start=GraphicsAssets.Address(bytes,ReadX+1)-Header,size=Bin.U16(bytes,Address+8);
            Bin.Require(start>=0&&size>=Header+27&&size<=Header+LongCapacity&&start+size<=bytes.Length&&
                (start&65535)+size<=65536&&Bin.Matches(bytes,Scan,ScanCode(true))&&
                Bin.Matches(bytes,Address,Reader(start,size))&&Bin.Matches(bytes,start,NameTag)&&Bin.U16(bytes,start+8)==size,
                "The extended automap name table is damaged. Reload the previous ROM or project.");
            return new Section{Start=start,Size=size};
        }
        internal static void Relink(byte[] image,int address,int size){
            ScanCode(true).CopyTo(image,Scan);
            Reader(address,size).CopyTo(image,Address);
        }
        static void StoreTable(Rom rom,byte[] image,byte[] text,List<Section> free){
            Section current=Linked(image);
            if(current==null&&text.Length<=Capacity){
                if(text.Take(text.Length-1).Contains((byte)0)&&
                   (text[0]==0||Enumerable.Range(1,text.Length-1).Any(i=>text[i]==0&&text[i-1]==0))&&
                   Bin.Matches(image,Scan,StockReader)){
                    ScanCode(false).CopyTo(image,Scan);rom.Budget.EnginePatched+=2;
                }
                Write(rom,image,text);
                return;
            }
            Bin.Require(current!=null||Bin.Matches(image,Scan,StockReader)||Bin.Matches(image,Scan,ScanCode(false)),
                "This ROM has a different automap reader. Shorten the map names to use the original table.");
            int size=Header+text.Length;
            bool reuse=current!=null&&size<=current.Size;
            if(reuse)size=current.Size;
            var data=new byte[size];
            NameTag.CopyTo(data,0);Bin.W16(data,8,size);text.CopyTo(data,Header);
            int start;
            if(reuse){start=current.Start;data.CopyTo(image,start);}
            else{
                Bin.Require(free!=null&&free.Any(s=>s.Size>=size&&(s.Start&65535)+size<=65536),
                    "The full map names need one free block of "+size+" bytes. Shorten the names or free some ROM space.");
                int used=0;start=GraphicsAssets.Store(image,data,free,ref used);
                rom.Budget.Graphics+=used;
            }
            Array.Clear(image,Address,Capacity);Relink(image,start,size);
            Bin.Require(Linked(image).Start==start,"Could not verify the shared map names.");
        }
    }
}
