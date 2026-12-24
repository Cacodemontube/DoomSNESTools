using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Retail F6 calls an absolute start/end span, then returns. No driver patch,
 // nested calls, infinite repeats, transposition or gain scaling is emitted.
 // A one-entry FF patch-remap list is mandatory: zero entries still cause the
 // retail F5 handler to read the following byte as an instrument override.
 public static partial class NativeMusicPatterns {
  sealed class Token {internal byte[] Bytes;internal int Id,Pattern=-1;internal bool Blocked{get{return Pattern>=0||Bytes[0]==0xf0||Bytes[0]==0xf9||Bytes[0]==0xfa||Bytes[0]==0xe9;}}}
  static int Size(byte[] b,int at,int end,bool call){Bin.Require(at>=0&&at<end&&end<=b.Length,"Invalid native score range.");int op=b[at];if(op==0xeb)return NativeCompactBendCode.PackedSize(b,at,end);int n=op<=127?1:op<=191?2:op==0xef||op==0xe0?3:op==0xe9||op==0xf3||op==0xed||op==0xfa||op==0xf5||op==0xf2?2:op==0xf6&&call?12:1;
   Bin.Require(op<=0xdf||op>=0xfd||op==0xef||op==0xe0||op==0xf4||op==0xe9||op==0xf3||op==0xed||op==0xfa||op==0xf5||op==0xf2||op==0xe8||op==0xea||op==0xe6||op==0xf9||op==0xf0||op==0xf6&&call,"Invalid native music command.");Bin.Require(at+n<=end,"Truncated native score command.");if(op>=128&&op<=191)Bin.Require(b[at+1]>0,"Invalid compact note length.");if(op==0xef)Bin.Require(b[at+1]<128&&b[at+2]>0,"Invalid native note.");if(op==0xf5)Bin.Require(b[at+1]>=39&&b[at+1]<100,"Unsupported native music instrument.");return n;}
  public static void VerifyDriver(byte[] rom){byte[] driver=NativeMusicGate.Driver(rom);Bin.Require(Bin.U16(driver,0x1c37-0x700+22*2)==0x1ae7&&Bin.U16(driver,0x1c37-0x700+21*2)==0x1aac&&Bin.Matches(driver,0x1aac-0x700,Convert.FromBase64String("Pw0a1dcF9U4CaAXwKz+3F/Zo/cQA9gT9xAH2BPyNCXcAkALoALzrAtYE/GCICf33AGj/8APV1wVfOhj1TgKc1U4CP7cX9I3WaP30odYE/egA1mj8Pw0aLT8SGi0/Eho/Eho/Eho/Ehr9PxIaLd1glTsG1TsGrpVPBtVPBvXDBesC1gD+P2Ua1cMF6wLoANYE/K7Uoa7UjV86GOsC9mj8vNZo/I0E9wDwB+sCdmj88A+NAPcA1I2NAfcA1KFfYRj1OwaAjQW3ANU7BvVPBo0GtwDVTwbrAvYA/tXDBeQAYIgK1I3kAYgA1KGNCfcAYJSN1I30oYgA1KH1TgK81U4CXzoY")),"This SPC driver has an unsupported pattern-call handler. Disable shared-pattern packing for this ROM.");}
  public static byte[] Pack(byte[] data,int origin,out int patterns){
   return Pack(data,origin,null,out patterns);
  }
  // Track offsets for the oversized intermediate are 32-bit. Only a
  // completed score that fits SPC RAM will get uploaded to the driver.
  internal static byte[] Pack(byte[] data,int origin,int[] positions,out int patterns){
   int other;var regular=PackCore(data,origin,positions,out patterns,false);
   if(patterns==0)return regular;
   var smaller=PackCore(data,origin,positions,out other,true);if(smaller.Length<regular.Length){patterns=other;return smaller;}return regular;
  }
  static byte[] PackCore(byte[] data,int origin,int[] positions,out int patterns,bool small){
   patterns=0;Bin.Require(data!=null&&data.Length>=3&&data[0]>=1&&data[0]<=8,"Invalid native score header.");int voices=data[0],header=1+voices*2;Bin.Require(data.Length>=header,"Truncated native voice table.");var tracks=new List<List<Token>>();var ids=new Dictionary<string,int>();int nextId=1;
   if(positions!=null)Bin.Require(positions.Length==voices,"Missing intermediate voice offsets.");
   Func<int,int> start=i=>positions==null?Bin.U16(data,1+i*2)-origin:positions[i];
   for(int v=0;v<voices;v++){int p=start(v),end=v+1<voices?start(v+1):data.Length;Bin.Require(p>=header&&p<end&&end<=data.Length,"Invalid native track range.");var track=new List<Token>();while(p<end){int size=Size(data,p,end,false);byte[] bytes=Bin.Slice(data,p,size);string key=Convert.ToBase64String(bytes);int id;if(!ids.TryGetValue(key,out id)){id=nextId++;ids.Add(key,id);}track.Add(new Token{Bytes=bytes,Id=id});p+=size;}Bin.Require(track.Last().Bytes[0]==0xf0||track.Last().Bytes[0]==0xf9,"Native track has no end.");tracks.Add(track);}
   var pool=new List<byte[]>();var gains=new List<int>();
   Phrases(tracks,pool,gains,nextId,small);
   if(pool.Count==0)return data;var result=new List<byte>(new byte[header]);result[0]=(byte)voices;var fixes=new List<KeyValuePair<int,int>>();
   for(int v=0;v<voices;v++){int pointer=origin+result.Count;result[1+v*2]=(byte)pointer;result[2+v*2]=(byte)(pointer>>8);for(int i=0;i<tracks[v].Count;i++){var token=tracks[v][i];if(token.Pattern<0){result.AddRange(token.Bytes);continue;}int repeat=1;while(repeat<255&&i+1<tracks[v].Count&&tracks[v][i+1].Pattern==token.Pattern){repeat++;i++;}fixes.Add(new KeyValuePair<int,int>(result.Count,token.Pattern));result.AddRange(new byte[]{0xf6,0,0,0,0,(byte)repeat,0,0,0,1,1,255});if(gains[token.Pattern]>=0)result.AddRange(new byte[]{0xf2,(byte)gains[token.Pattern]});}}
   var addresses=new int[pool.Count];for(int i=0;i<pool.Count;i++){addresses[i]=origin+result.Count;result.AddRange(pool[i]);}var packed=result.ToArray();foreach(var fix in fixes){Bin.W16(packed,fix.Key+1,addresses[fix.Value]);Bin.W16(packed,fix.Key+3,addresses[fix.Value]+pool[fix.Value].Length);}Bin.Require(packed.Length<data.Length,"Pattern packing grew the score.");patterns=pool.Count;return packed;
  }
  public static bool Validate(byte[] data,int origin,int voices){bool fine;return Validate(data,origin,voices,out fine);}
  public static void VerifySequence(byte[] rom,byte[] data,int origin,int voices){bool fine;bool patterns=Validate(data,origin,voices,out fine);if(patterns)VerifyDriver(rom);if(fine)NativeCompactBendCode.VerifyDriver(rom);for(int p=1+voices*2;p<data.Length;p+=Size(data,p,data.Length,true))if(data[p]>=0xfd){NativeMusicWait.VerifyDriver(rom);break;}}
  static bool Validate(byte[] data,int origin,int voices,out bool fine){fine=false;
   Bin.Require(data!=null&&voices>=1&&voices<=8&&data.Length>=1+voices*2&&data[0]==voices&&origin>=0x200&&origin+data.Length<=0xb490,"Invalid native music payload.");int header=1+voices*2,poolStart=data.Length;var ranges=new SortedDictionary<int,int>();
   for(int v=0;v<voices;v++){int p=Bin.U16(data,1+v*2)-origin,end=v+1<voices?Bin.U16(data,3+v*2)-origin:data.Length;Bin.Require((v!=0||p==header)&&p>=header&&p<end&&end<=data.Length,"Invalid native track range.");bool finished=false;while(p<end){int op=data[p],size=Size(data,p,end,true);if(op==0xeb)fine=true;if(op==0xf6){int start=Bin.U16(data,p+1)-origin,stop=Bin.U16(data,p+3)-origin;Bin.Require(start>=header&&stop>start&&stop<=data.Length&&data[p+5]>=1&&data[p+6]==0&&data[p+7]==0&&data[p+8]==0&&data[p+9]==1&&data[p+10]==1&&data[p+11]==255,"Unsupported or unsafe native pattern call.");int existing;if(ranges.TryGetValue(start,out existing))Bin.Require(existing==stop,"Conflicting native pattern ranges.");else ranges.Add(start,stop);int gain=-1;for(int q=start;q<stop;){int n=Size(data,q,stop,false),command=data[q];if(command==0xeb)fine=true;Bin.Require(command!=0xf0&&command!=0xf9&&command!=0xfa&&command!=0xe9,"Native pattern contains track/global control.");if(command==0xf2)gain=data[q+1];q+=n;}if(gain>=0)Bin.Require(p+size+2<=end&&data[p+size]==0xf2&&data[p+size+1]==gain,"Native pattern must restore its final gain after returning.");}
     p+=size;if(op==0xf0||op==0xf9){Bin.Require(v==voices-1||p==end,"Unexpected data after track end.");if(v==voices-1)poolStart=p;finished=true;break;}}
    Bin.Require(finished,"Native music track has no end.");}
   int cursor=poolStart;foreach(var range in ranges){Bin.Require(range.Key==cursor,"Native patterns overlap tracks,each other or leave unreferenced data.");cursor=range.Value;}Bin.Require(cursor==data.Length,"Unreferenced native score data.");return ranges.Count>0;
  }
  public static byte[] Relocate(byte[] data,int voices,int oldOrigin,int newOrigin){Validate(data,oldOrigin,voices);Bin.Require(newOrigin>=0x200&&newOrigin+data.Length<=0xb490,"Rebuilt instrument bank leaves too little SPC RAM for this score. Refit the music after adding samples.");int delta=newOrigin-oldOrigin;var result=(byte[])data.Clone();for(int v=0;v<voices;v++){int p=Bin.U16(data,1+v*2)-oldOrigin;Bin.W16(result,1+v*2,Bin.U16(data,1+v*2)+delta);while(p<data.Length){int op=data[p],size=Size(data,p,data.Length,true);if(op==0xf6){Bin.W16(result,p+1,Bin.U16(data,p+1)+delta);Bin.W16(result,p+3,Bin.U16(data,p+3)+delta);}p+=size;if(op==0xf0||op==0xf9)break;}}Validate(result,newOrigin,voices);return result;}
 }
}


