using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // Separate bank-local streams keep most of the recording outside 5F.
    // Publish their final pointers only after the compiler has packed the ROM.
    internal static class NativeDemoStreams {
        internal const int Kind=110,HeaderSize=32;
        static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTDMS02");
        static readonly byte[] Owner=Encoding.ASCII.GetBytes("DSTENG01");

        internal static uint Hash(byte[] bytes){
            uint h=2166136261;
            foreach(byte b in bytes)h=unchecked((h^b)*16777619);
            return h;
        }
        internal static void Describe(byte[] bytes,int at,NativeDemoEntry entry){
            uint hash=Hash(entry.Data);
            Bin.W16(bytes,at,entry.Slot);Bin.W16(bytes,at+2,entry.Data.Length);
            Bin.W16(bytes,at+4,(int)hash);Bin.W16(bytes,at+6,(int)(hash>>16));
        }
        internal static byte[] Encode(NativeDemoEntry entry,int index){
            Bin.Require(index>=0&&index<NativeDemoProject.Limit&&entry.Slot>=0&&entry.Slot<27,"Invalid demo level or list position.");
            var payload=new byte[HeaderSize-16+entry.Data.Length];
            Tag.CopyTo(payload,0);Bin.W16(payload,8,index);Bin.W16(payload,10,entry.Slot);
            uint hash=Hash(entry.Data);
            Bin.W16(payload,12,(int)hash);Bin.W16(payload,14,(int)(hash>>16));
            entry.Data.CopyTo(payload,HeaderSize-16);
            return EngineStorage.Wrap(payload,Kind,0);
        }
        static NativeDemoEntry Read(byte[] rom,int address,int index){
            Bin.Require(address>=0&&address+HeaderSize<=rom.Length&&Bin.Matches(rom,address,Owner)&&Bin.Matches(rom,address+16,Tag),"Missing native demo stream "+(index+1)+".");
            int size=Bin.U16(rom,address+10)+16;
            Bin.Require(size>=HeaderSize+4&&size<=HeaderSize+NativeDemoRecording.MaximumBytes&&address+size<=rom.Length
                &&(address&65535)+size<=65536,"Invalid size or bank for demo "+(index+1)+".");
            var value=new NativeDemoEntry{Name="ROM demo "+(index+1),Slot=Bin.U16(rom,address+26),Data=Bin.Slice(rom,address+HeaderSize,size-HeaderSize)};
            value.Read();
            Bin.Require(Bin.Matches(rom,address,Encode(value,index)),"Demo "+(index+1)+" is damaged or out of order.");
            return value;
        }
        internal static EngineBlob Blob(byte[] rom,int address){
            return new EngineBlob{Kind=Kind,RequiredBank=-1,InitialAddress=address,Data=Bin.Slice(rom,address,16+Bin.U16(rom,address+10)),Pointers=new int[0]};
        }
        internal static NativeDemoProject Pending(byte[] rom,int count,bool enabled,bool shuffle,out int[] addresses){
            Bin.Require(count>0&&count<=NativeDemoProject.Limit,"Invalid staged demo count.");
            addresses=Enumerable.Repeat(-1,count).ToArray();
            var items=new NativeDemoEntry[count];
            int at=0;
            while((at=Array.IndexOf(rom,Owner[0],at))>=0&&at+HeaderSize<=rom.Length){
                if(!Bin.Matches(rom,at,Owner)||Bin.U16(rom,at+8)!=Kind||!Bin.Matches(rom,at+16,Tag)){at++;continue;}
                int index=Bin.U16(rom,at+24);
                Bin.Require(index<count&&items[index]==null,"Duplicate or invalid staged demo stream.");
                items[index]=Read(rom,at,index);addresses[index]=at;
                at+=HeaderSize+items[index].Data.Length;
            }
            Bin.Require(items.All(v=>v!=null),"A demo stream was lost during packing.");
            return NativeDemoProject.From(items,enabled,shuffle);
        }
        internal static NativeDemoProject ReadDirectory(byte[] rom,int at,int count,bool enabled,bool shuffle,out int[] addresses){
            Bin.Require(count>0&&count<=NativeDemoProject.Limit&&at>=0&&at+count*8<=Math.Min(0x200000,rom.Length),"Invalid native demo directory.");
            var items=new List<NativeDemoEntry>();
            addresses=new int[count];
            for(int i=0;i<count;i++,at+=8){
                int address=Bin.U16(rom,at)+((rom[at+3]-0x40)<<16)-HeaderSize;
                Bin.Require(rom[at+2]==0&&address>=0&&address+HeaderSize+Bin.U16(rom,at+4)<=0x200000,"A demo pointer exceeds the native ROM.");
                var entry=Read(rom,address,i);
                Bin.Require(entry.Data.Length==Bin.U16(rom,at+4)&&entry.Slot==Bin.U16(rom,at+6),"Demo directory and recording disagree.");
                addresses[i]=address;items.Add(entry);
            }
            return NativeDemoProject.From(items,enabled,shuffle);
        }
        internal static void WriteDirectory(byte[] rom,int at,NativeDemoProject project,int[] addresses){
            var entries=project.Entries();
            Bin.Require(addresses!=null&&addresses.Length==entries.Count,"Missing native demo stream locations.");
            for(int i=0;i<addresses.Length;i++,at+=8){
                int offset=addresses[i]+HeaderSize;
                Bin.Require(addresses[i]>=0&&offset+entries[i].Data.Length<=0x200000&&
                    (addresses[i]&65535)+HeaderSize+entries[i].Data.Length<=65536,"A demo recording does not fit its final bank.");
                Bin.W16(rom,at,offset);rom[at+2]=0;rom[at+3]=(byte)(0x40+(offset>>16));
                Bin.W16(rom,at+4,entries[i].Data.Length);Bin.W16(rom,at+6,entries[i].Slot);
            }
        }
        internal static void CheckRanges(int root,int rootSize,int[] addresses,NativeDemoProject project){
            var entries=project.Entries();
            for(int i=0;i<addresses.Length;i++){
                int start=addresses[i],end=start+HeaderSize+entries[i].Data.Length;
                Bin.Require(end<=root||start>=root+rootSize,"Demo stream overlaps playback code.");
                for(int j=0;j<i;j++)
                    Bin.Require(end<=addresses[j]||start>=addresses[j]+HeaderSize+entries[j].Data.Length,"Demo streams overlap.");
            }
        }
    }
}