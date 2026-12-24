using System;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Address-independent snapshot for the general blast owned format. Sparse
 // actor rows share target bitmaps; no live ROM or draft arrays are retained.
 public sealed class ActorBlastPolicy {
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTABP01");
  readonly ActorBehaviorState state;
  public ActorBlastPolicy(ActorBehaviorState value){Bin.Require(value!=null,"Missing actor blast policy.");state=value.Clone();}
  public ActorBehaviorState State{get{return state.Clone();}}
  public byte[] Data(){
   var rows=new List<int>();var sets=new List<byte[]>();var indices=new List<int>();
   for(int type=0;type<256;type++)if(state.Modes[type]!=0||state.Targets[type].Any(v=>v!=0)){
    rows.Add(type);int index=sets.FindIndex(b=>b.SequenceEqual(state.Targets[type]));if(index<0){index=sets.Count;sets.Add(state.Targets[type]);}indices.Add(index);
   }
   byte[] data=new byte[16+rows.Count*4+sets.Count*32];Buffer.BlockCopy(Tag,0,data,0,8);Bin.W16(data,8,1);Bin.W16(data,10,rows.Count);Bin.W16(data,12,sets.Count);Bin.W16(data,14,state.OriginalLedges);
   for(int i=0;i<rows.Count;i++){int p=16+i*4;data[p]=(byte)rows[i];data[p+1]=state.Modes[rows[i]];Bin.W16(data,p+2,indices[i]);}
   for(int i=0;i<sets.Count;i++)Buffer.BlockCopy(sets[i],0,data,16+rows.Count*4+i*32,32);return data;
  }
  public static ActorBlastPolicy Read(byte[] data,int offset,int length){
   Bin.Require(data!=null&&offset>=0&&length>=16&&offset<=data.Length-length,"Truncated actor blast policy.");
   Bin.Require(Bin.Matches(data,offset,Tag)&&Bin.U16(data,offset+8)==1,"Unknown actor blast policy format.");
   int rows=Bin.U16(data,offset+10),sets=Bin.U16(data,offset+12);Bin.Require(rows<=256&&sets<=rows&&length==16+rows*4+sets*32,"Invalid actor blast policy extent.");
   var value=new ActorBehaviorState{OriginalLedges=Bin.U16(data,offset+14)};int previous=-1;
   for(int i=0;i<rows;i++){int p=offset+16+i*4,type=data[p],index=Bin.U16(data,p+2);Bin.Require(type>previous&&index<sets,"Invalid actor blast policy row.");previous=type;value.Modes[type]=data[p+1];Buffer.BlockCopy(data,offset+16+rows*4+index*32,value.Targets[type],0,32);}
   var result=new ActorBlastPolicy(value);Bin.Require(result.Data().SequenceEqual(Bin.Slice(data,offset,length)),"Noncanonical actor blast policy data.");return result;
  }
 }
}
