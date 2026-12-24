using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
namespace DoomSNESed {
 internal sealed class MusicSampleVariant {
  internal int Patch,SourceBank,Wave;internal string Name,Fingerprint;internal bool Percussive;internal List<int> Banks=new List<int>();
  public int Token{get{return SourceBank*256+Patch;}}
  public string Display{get{return ToString();}}
  public override string ToString(){return Patch+" - "+Name+" [Bank "+string.Join(", ",Banks)+"]";}
 }
 // BSN numbers alone are not global identities. Compare the actual waveform
 // and normalized BSN/envelope content before merging entries across banks.
 internal static class MusicSampleCatalog {
  internal static byte[] Curve(byte[] apu,byte[] bsn,int kind){
   int flag=kind==0?1:kind==1?4:8;if((bsn[0]&flag)==0)return new byte[0];int slot=kind==0?1:kind==1?3:4,table=Bin.U16(apu,0x1ee4+kind*2),pointer=Bin.U16(apu,table+bsn[slot]*2);
   Bin.Require(pointer>=0&&pointer<=apu.Length-8,"Invalid native envelope pointer.");int length=8+apu[pointer+5]*apu[pointer+6];Bin.Require(pointer+length<=0xb490,"Native envelope exceeds sample memory.");return Bin.Slice(apu,pointer,length);
  }
  internal static string Fingerprint(byte[] apu,List<ApuBlock> blocks,int patch){
   int directory=Bin.U16(apu,0x1ee2),pointer=Bin.U16(apu,directory+patch*2);byte[] bsn=Bin.Slice(apu,pointer,6),sample=AudioRom.WaveBlock(apu,blocks,bsn[2]).Data;
   using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))using(var sha=SHA256.Create()){
    byte[] normalized=(byte[])bsn.Clone();normalized[1]=normalized[2]=normalized[3]=normalized[4]=0;writer.Write(normalized);writer.Write(sample.Length);writer.Write(sample);writer.Write(Bin.U16(apu,0x1f02+bsn[2]*4)-Bin.U16(apu,0x1f00+bsn[2]*4));
    for(int kind=0;kind<3;kind++){byte[] curve=Curve(apu,bsn,kind);writer.Write(curve.Length);writer.Write(curve);}writer.Flush();return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-","");
   }
  }
  internal static MusicSampleVariant[] All(byte[] rom,IEnumerable<NativeMusicBank> sourceBanks=null){
   var variants=new Dictionary<string,MusicSampleVariant>();foreach(var bank in sourceBanks??MusicBank.All(rom)){
    byte[] apu=AudioRom.Module(rom,bank.Module);var blocks=AudioRom.Blocks(rom,bank.Module);
    foreach(var instrument in bank.Instruments){string fingerprint=Fingerprint(apu,blocks,instrument.Id),key=instrument.Id+":"+fingerprint;MusicSampleVariant entry;
     if(!variants.TryGetValue(key,out entry)){entry=new MusicSampleVariant{Patch=instrument.Id,SourceBank=bank.Module,Wave=instrument.Wave,Name=instrument.Name,Percussive=instrument.Percussive,Fingerprint=fingerprint};variants.Add(key,entry);}entry.Banks.Add(bank.Module);
    }
   }
   foreach(var entry in variants.Values){entry.Banks=entry.Banks.Distinct().OrderBy(i=>i).ToList();entry.SourceBank=entry.Banks[0];}
   return variants.Values.OrderBy(v=>v.Patch).ThenBy(v=>v.SourceBank).ToArray();
  }
 }
}
