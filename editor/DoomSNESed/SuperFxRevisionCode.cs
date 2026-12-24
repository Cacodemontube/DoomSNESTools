using System;
namespace DoomSNESed {
 // Source GSUREV1/GSUREV1A object-list workaround: execute LDW before BRA,
 // then use a NOP delay slot. Revision2 executes LDW in the branch delay slot.
 // Graph adapter only; no hardware identity or ROM UI setting is installed here.
 public static class SuperFxRevisionCode {
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] LegacyObjectList(byte[] graph,int pc,int loop){
   Bin.Require(graph!=null&&pc>=0&&pc+graph.Length+1<=65536&&loop>=0&&loop+4<=graph.Length,"Invalid GSU compatibility graph.");
   Bin.Require(graph[loop]==0x14&&graph[loop+1]==5&&graph[loop+3]==0x44,"Unmapped revision2 object-list branch.");
   int split=loop+4;
   Func<int,int> moved=offset=>offset>=split?offset+1:offset;
   var result=new byte[graph.Length+1];
   Buffer.BlockCopy(graph,0,result,0,split);
   Buffer.BlockCopy(graph,split,result,split+1,graph.Length-split);
   result[loop]=0x14;result[loop+1]=0x44;result[loop+2]=5;result[loop+4]=1;
   for(int p=0;p<graph.Length;){
    int op=graph[p],length=Length(op);Bin.Require(p+length<=graph.Length,"Partial compatibility graph instruction.");
    if(op>=5&&op<=15){
     int target=p+2+(sbyte)graph[p+1];
     Bin.Require(target>=0&&target<graph.Length&&!(target>loop&&target<split),"Compatibility branch enters an instruction/delay slot.");
     int at=p==loop+1?loop+2:moved(p),delta=moved(target)-at-2;
     Bin.Require(delta>=-128&&delta<=127,"Compatibility branch exceeds native range.");
     result[at+1]=unchecked((byte)(sbyte)delta);
    }else if(op==0xff){
     int target=Bin.U16(graph,p+1)-pc;
     if(target>=0&&target<graph.Length){
      Bin.Require(!(target>loop&&target<split),"Compatibility jump enters an instruction/delay slot.");
      Bin.W16(result,moved(p)+1,pc+moved(target));
     }
    }
    p+=length;
   }
   return result;
  }
 }
}
