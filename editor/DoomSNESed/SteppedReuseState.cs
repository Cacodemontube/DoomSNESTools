using System;using System.Linq;using System.Text;using System.Collections.Generic;using System.Security.Cryptography;
namespace DoomSNESed {
 // Tool-only allocation provenance. Never executed by the Reality Engine.
 // A full-ROM digest binds records to the exact export, excluding only the
 // digest itself and the SNES checksum pair. Modified foreign exports safely
 // retain the actor code but lose permission to reclaim these recorded spans.
 internal static class SteppedReuseState {
  internal const int Size=128,Maximum=13,HashOffset=96;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTFREE1");
  internal static byte[] Empty(){var data=new byte[Size];Buffer.BlockCopy(Magic,0,data,0,8);Bin.W16(data,10,1);return data;}
  static int U24(byte[] d,int p){return d[p]|d[p+1]<<8|d[p+2]<<16;}
  static void W24(byte[] d,int p,int v){d[p]=(byte)v;d[p+1]=(byte)(v>>8);d[p+2]=(byte)(v>>16);}
  internal static Section[] Decode(byte[] data){
   Bin.Require(data!=null&&data.Length==Size&&Bin.Matches(data,0,Magic)&&Bin.U16(data,10)==1,"Unknown reusable-space record.");int count=Bin.U16(data,8);Bin.Require(count<=Maximum&&data.Skip(12).Take(4).All(b=>b==0)&&data.Skip(16+count*6).Take(HashOffset-16-count*6).All(b=>b==0),"Invalid reusable-space record layout.");var spans=new List<Section>();int end=0;for(int i=0;i<count;i++){int p=16+i*6,start=U24(data,p),length=U24(data,p+3);Bin.Require(length>0&&start>=end&&start+length<=0x200000&&(start>>16)==((start+length-1)>>16),"Invalid reusable-space extent.");spans.Add(new Section{Start=start,Size=length});end=start+length;}return spans.ToArray();
  }
  static byte[] Digest(byte[] rom,int footer){var image=(byte[])rom.Clone();Array.Clear(image,footer+HashOffset,32);Array.Clear(image,0x7fdc,4);using(var hash=SHA256.Create())return hash.ComputeHash(image);}
  internal static Section[] Trusted(byte[] rom){var owner=SteppedEnemyMotionAllocation.Find(rom);if(owner==null||owner.Version<4||rom.Length!=0x200000)return new Section[0];var spans=Decode(owner.ReuseFooter);int footer=owner.Address+owner.Size-Size;if(!Digest(rom,footer).SequenceEqual(owner.ReuseFooter.Skip(HashOffset)))return new Section[0];Bin.Require(spans.All(s=>s.Start+s.Size<=owner.Address||s.Start>=owner.Address+owner.Size),"Reusable-space record overlaps its actor helper.");return spans;}
  internal static void Seal(byte[] rom,IEnumerable<Section> free){var owner=SteppedEnemyMotionAllocation.Find(rom);if(owner==null||owner.Version<4)return;var available=free.Where(s=>s.Size>0).ToArray();foreach(var span in available){Bin.Require(span.Start>=0&&span.Start+span.Size<=rom.Length&&(span.Start+span.Size<=owner.Address||span.Start>=owner.Address+owner.Size),"Reusable-space record overlaps its actor helper.");for(int p=span.Start;p<span.Start+span.Size;p++)rom[p]=255;}var selected=available.OrderByDescending(s=>s.Size).ThenBy(s=>s.Start).Take(Maximum).OrderBy(s=>s.Start).ToArray();var data=Empty();Bin.W16(data,8,selected.Length);for(int i=0;i<selected.Length;i++){W24(data,16+i*6,selected[i].Start);W24(data,19+i*6,selected[i].Size);}Decode(data);int footer=owner.Address+owner.Size-Size;Buffer.BlockCopy(data,0,rom,footer,Size);var digest=Digest(rom,footer);Buffer.BlockCopy(digest,0,rom,footer+HashOffset,32);}
 }
}
