using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class ActorAttackTiming {
  // Addresses here are offsets within the independently owned actor program.
  public static List<EnemyAnimationFrame> Frames(byte[] source,MarineActorProgram program){
   ActorAttackProgram.Calls(source,program);int p=ActorAttackProgram.Start(source,program);var frames=new List<EnemyAnimationFrame>();
   for(int guard=0;guard<256;guard++){
    int op=program.Bytes[p++];if(op==0x80){Bin.Require(frames.Count>0,"Attack has no timed frames.");return frames;}
    if(op<128){frames.Add(new EnemyAnimationFrame{Address=p-1,Ticks=op,Sprite=program.Bytes[p++]});continue;}
    int queue=Bin.U16(program.Bytes,p);p+=2+(queue==0x90a5?4:2);
   }
   throw new System.IO.InvalidDataException("Attack timing did not terminate.");
  }
  public static int Duration(byte[] source,MarineActorProgram program){return Frames(source,program).Sum(f=>f.Ticks);}
  public static void SetDuration(byte[] source,MarineActorProgram program,int ticks){
   var frames=Frames(source,program);Bin.Require(ticks>=frames.Count&&ticks<=frames.Count*127,"Attack cycle must be "+frames.Count+".."+(frames.Count*127)+" native ticks.");
   // Bounded proportional allocation keeps frame/event order and every delay
   // in1..127. Largest residuals distribute rounding without duration drift.
   int original=frames.Sum(f=>f.Ticks);double[] ideal=frames.Select(f=>(double)ticks*f.Ticks/original).ToArray();int[] durations=ideal.Select(v=>Math.Max(1,Math.Min(127,(int)Math.Floor(v)))).ToArray();
   int remaining=ticks-durations.Sum();while(remaining!=0){int selected=-1;double best=double.NegativeInfinity;for(int i=0;i<durations.Length;i++){if(remaining>0?durations[i]>=127:durations[i]<=1)continue;double score=remaining>0?ideal[i]-durations[i]:durations[i]-ideal[i];if(score>best){best=score;selected=i;}}Bin.Require(selected>=0,"Attack timing allocation failed.");durations[selected]+=remaining>0?1:-1;remaining+=remaining>0?-1:1;}
   var bytes=(byte[])program.Bytes.Clone();for(int i=0;i<frames.Count;i++){int p=frames[i].Address;Bin.Require(!program.Relocations.Any(r=>r<=p&&r+1>=p),"Attack delay overlaps a state link.");bytes[p]=(byte)durations[i];}
   program.Bytes=bytes;
  }
 }
}
