using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Greedy bounded suffix/prefix sharing. Consumers retain their exact byte
 // slices; executable graphs and mutable tables must never enter this pass.
 internal static class ImmutableOverlapPacking {
  internal sealed class Group {internal int[] Items,Offsets;internal byte[] Data;}
  internal static Group[] Merge(byte[][] input,int maximum=8192){
   Bin.Require(input!=null&&maximum>=1&&maximum<=65536&&input.All(b=>b!=null&&b.Length>0),"Invalid immutable overlap input.");int count=input.Length;var next=Enumerable.Repeat(-1,count).ToArray();var previous=Enumerable.Repeat(-1,count).ToArray();var overlaps=new int[count];var parent=Enumerable.Range(0,count).ToArray();var sizes=input.Select(b=>b.Length).ToArray();Func<int,int> find=null;find=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};var encoding=System.Text.Encoding.GetEncoding(28591);
   for(int length=64;length>=1;length--){var heads=new Dictionary<string,List<int>>(StringComparer.Ordinal);for(int i=0;i<count;i++){if(previous[i]>=0||input[i].Length<length||input[i].Length>maximum)continue;string prefix=encoding.GetString(input[i],0,length);List<int> matches;if(!heads.TryGetValue(prefix,out matches)){matches=new List<int>();heads.Add(prefix,matches);}matches.Add(i);}
    for(int i=0;i<count;i++){if(next[i]>=0||input[i].Length<length||input[i].Length>maximum)continue;List<int> matches;if(!heads.TryGetValue(encoding.GetString(input[i],input[i].Length-length,length),out matches))continue;foreach(int j in matches){if(previous[j]>=0)continue;int a=find(i),b=find(j);if(a==b||sizes[a]+sizes[b]-length>maximum)continue;next[i]=j;previous[j]=i;overlaps[i]=length;parent[a]=b;sizes[b]+=sizes[a]-length;break;}}
   }
   var result=new List<Group>();for(int head=0;head<count;head++){if(previous[head]>=0||next[head]<0)continue;var items=new List<int>();var offsets=new List<int>();var bytes=new List<byte>();for(int i=head;i>=0;i=next[i]){int overlap=items.Count==0?0:overlaps[items[items.Count-1]];int offset=bytes.Count-overlap;items.Add(i);offsets.Add(offset);for(int p=overlap;p<input[i].Length;p++)bytes.Add(input[i][p]);}Bin.Require(bytes.Count<=maximum,"Immutable overlap chain exceeds its bank-local bound.");result.Add(new Group{Items=items.ToArray(),Offsets=offsets.ToArray(),Data=bytes.ToArray()});}return result.ToArray();
  }
 }
}
