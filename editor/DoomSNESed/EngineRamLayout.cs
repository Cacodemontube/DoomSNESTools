using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public enum EngineRamLayoutKind {RetailUSA,HighDetailPrototype}
 // Source-derived short-page layouts. High detail is a code-generation
 // prototype, not a registered ROM/export profile or a claim of RAM ownership.
 public sealed partial class EngineRamLayout {
  readonly Dictionary<string,int> symbols;public EngineRamLayoutKind Kind{get;private set;}public int Bytes{get;private set;}public int PatchReserve{get;private set;}
  public bool SupportedForExport{get{return Kind==EngineRamLayoutKind.RetailUSA;}}
  EngineRamLayout(EngineRamLayoutKind kind,int reserve,int bytes,string[] names,int[] addresses){Bin.Require(names.Length==addresses.Length&&bytes<=512,"Invalid source RAM layout.");Kind=kind;Bytes=bytes;PatchReserve=reserve;symbols=new Dictionary<string,int>(StringComparer.Ordinal);for(int i=0;i<names.Length;i++){Bin.Require(addresses[i]>=0&&addresses[i]<=bytes&&!symbols.ContainsKey(names[i]),"Invalid source symbol.");symbols.Add(names[i],addresses[i]);}}
  public IEnumerable<string> Names{get{return symbols.Keys.OrderBy(n=>n,StringComparer.Ordinal);}}
  public int Address(string name){int address;Bin.Require(name!=null&&symbols.TryGetValue(name,out address),"Unknown engine RAM symbol: "+name);return symbols[name];}
  public byte ShortWord(string name){int address=Address(name);Bin.Require((address&1)==0&&address<=510,"Engine RAM symbol cannot use LMS/SMS: "+name);return (byte)(address/2);}
  public byte[] WordInstruction(bool store,int register,string name){Bin.Require(register>=0&&register<16,"Invalid GSU register.");return new byte[]{(byte)(store?0x3e:0x3d),(byte)(0xa0+register),ShortWord(name)};}
  public void RemapWordInstruction(byte[] code,int offset,EngineRamLayout original,bool store,int register,string name){Bin.Require(code!=null&&original!=null&&offset>=0&&offset+3<=code.Length,"Invalid symbolic instruction relocation.");byte[] expected=original.WordInstruction(store,register,name),replacement=WordInstruction(store,register,name);Bin.Require(Bin.Matches(code,offset,expected),"Symbolic instruction differs from its declared source: "+name);Buffer.BlockCopy(replacement,0,code,offset,3);}
 }
}
