using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Clone the owned state graph while keeping native engine callbacks external.
 // Parse animation bytes explicitly: a sprite/tick pair can look like a bank5F
 // pointer and must never be guessed to be a relocation.
 public static class NativeActorTemplate {
  public static MarineActorProgram Build(byte[] source,EnemyDefinition enemy,int address,Func<int,int> sprite=null){
   EnemyEngine.Verify(source);var spriteCatalog=SpriteCatalogHooks.FindDirectory(source);int spriteCount=spriteCatalog==null?232:spriteCatalog.Count;Bin.Require(enemy!=null&&EnemyEngine.Enemies.Contains(enemy),"Choose a native enemy template.");
   int start=0x1f0000+Bin.U16(source,enemy.Address+4)-6,end=EnemyAnimation.Read(source,enemy,EnemyPose.Death).Last().Address+2;
   Bin.Require(start>=0x1fd000&&end>start&&end-start<2048&&address>=0x1f0000&&address<=0x200000-25-(end-start),"Native actor state extent differs or cannot fit bank5F.");
   var animation=new HashSet<int>();var frameOffsets=new HashSet<int>();var links=new SortedSet<int>();
   Action<int> link=p=>{int target=0x1f0000+Bin.U16(source,p);Bin.Require(target>=start&&target<end,"Actor state link escapes its independent program.");links.Add(p-start+25);};
   foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose))){
    int p=EnemyAnimation.Start(source,enemy,pose);bool deathAction=false,finished=false;
    for(int guard=0;guard<256&&!finished;guard++){
     int from=p;Bin.Require(p>=start&&p<end,"Actor animation escapes its independent program.");int op=source[p++];
     if(op==0x80){Bin.Require(p+2<=end,"Truncated animation jump.");link(p);p+=2;finished=true;}
     else if(op==0x81){Bin.Require(p+2<=end,"Truncated animation callback.");int action=Bin.U16(source,p);p+=2;
      if(pose==EnemyPose.Death)deathAction=true;
      else {Bin.Require(action==0x9092||action==0x90a5,"Unknown native attack callback.");p+=action==0x9092?2:4;}
     }else{Bin.Require(op>0&&op<128&&p<end,"Unknown animation command.");Bin.Require(source[p]<spriteCount,"Actor frame is outside the native sprite catalog.");frameOffsets.Add(p);p++;if(deathAction)finished=true;}
     Bin.Require(p<=end,"Animation record exceeds its independent program.");for(int b=from;b<p;b++)animation.Add(b);
    }
    Bin.Require(finished,"Actor animation did not terminate.");
   }
   // Every remaining run consists of complete state-table words. Animation
   // runs can have odd length, so alignment belongs to each run, not the bank.
   for(int p=start;p<end;){if(animation.Contains(p)){p++;continue;}int from=p;while(p<end&&!animation.Contains(p))p++;Bin.Require((p-from)%2==0,"Unaligned native actor state table.");for(int word=from;word<p;word+=2){int target=0x1f0000+Bin.U16(source,word);if(target>=start&&target<end)link(word);else Bin.Require(target<0x1fd000||target>=0x1ff000,"Actor state table references another actor's script.");}}
   int length=end-start;var data=new byte[25+length];Buffer.BlockCopy(source,enemy.Address,data,0,25);Buffer.BlockCopy(source,start,data,25,length);
   var relocations=new List<int>{4,6,9};relocations.AddRange(links);
   foreach(int offset in relocations){int old=offset<25?enemy.Address+offset:start+offset-25,target=0x1f0000+Bin.U16(source,old);Bin.Require(target>=start&&target<end,"Actor definition references an external state.");Bin.W16(data,offset,address+25+target-start);}
   if(sprite!=null)foreach(int frame in frameOffsets){int value=sprite(source[frame]);Bin.Require(value>=0&&value<spriteCount,"Actor frame is outside the native sprite catalog.");data[25+frame-start]=(byte)value;}
   return ActorDeathSafety.Safe(source,new MarineActorProgram{Address=address,OldScripts=start,NewScripts=address+25,ScriptLength=length,InternalPointers=links.Count,Bytes=data,Relocations=relocations.ToArray()});
  }
 }
}

