using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development selector: R0=surface color or256, R6=current global friction.
 // Overrides only configured colors; -1 means inherit. No ROMBR or RAM use.
 // Adjacent equal rules become ranges; repeated coefficients share one body.
 public static class SurfaceFrictionRulesCode {
  public static byte[] Build(int address,int[] coefficients,int continuation=-1){
   Bin.Require(address>=0&&address<=65535&&coefficients!=null&&coefficients.Length==256,"Expected256 surface friction rules.");
   foreach(int value in coefficients)Bin.Require(value>=-1&&value<=32767,"Surface retention must be inherit or0..32767.");
   var ranges=new List<int[]>();for(int color=0;color<256;){int value=coefficients[color],first=color++;while(color<256&&coefficients[color]==value)color++;if(value>=0)ranges.Add(new[]{first,color-1,value});}
   var labels=new Dictionary<int,string>();foreach(var range in ranges)if(!labels.ContainsKey(range[2]))labels.Add(range[2],"coefficient"+labels.Count);
   var c=new AutomapSectorPolygonCode.Code(address);int id=0;
   foreach(var range in ranges){string next="next"+id++;if(range[0]==range[1]){c.Word(1,range[0]);c.Emit(0x3f,0x61);c.If(9,labels[range[2]]);}else{
    if(range[0]!=0){c.Word(1,range[0]);c.Emit(0x3f,0x61);c.If(12,next);}
    c.Word(1,range[1]+1);c.Emit(0x3f,0x61);c.If(12,labels[range[2]]);
   }c.Mark(next);}
   c.Jump("return");foreach(var pair in labels){c.Mark(pair.Value);c.Word(6,pair.Key);c.Jump("return");}c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{Bin.Require(continuation<=65535,"Invalid surface friction continuation.");c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(address+c.Bytes.Count<=65536,"Surface friction rules exceed their code bank.");return c.Bytes.ToArray();
  }
 }
}
