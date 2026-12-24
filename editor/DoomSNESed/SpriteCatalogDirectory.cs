using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Relocatable directory foundation. Installation, ownership and additional
 // frame authoring are deliberately separate from this immutable byte layout.
 public sealed class SpriteCatalogDirectory {
  readonly byte[] data;readonly int[] headers;
  public int Address {get;private set;}public int Count {get{return headers.Length;}}
  public int DataAddress {get{return Address+Count*2;}}public int Length {get{return data.Length;}}
  public byte Bank {get{return (byte)(0x40+(Address>>16));}}
  public byte[] Bytes {get{return (byte[])data.Clone();}}
  SpriteCatalogDirectory(int address,byte[] bytes,int[] offsets){Address=address;data=bytes;headers=offsets;}
  public int HeaderAddress(int id){Bin.Require(id>=0&&id<Count,"Sprite frame is outside this directory.");return Address+headers[id];}
  public byte[][] Headers {get{return headers.Select(offset=>Bin.Slice(data,offset,2+data[offset+1]*3)).ToArray();}}
  public SpriteCatalogDirectory Relocate(int address){return Build(address,Headers);}
  public static SpriteCatalogDirectory Read(byte[] bytes,int address,int count){
   Bin.Require(bytes!=null&&count>=232&&count<=256&&bytes.Length>=count*2,"Truncated sprite directory or unsupported frame count.");
   var input=new byte[count][];
   for(int i=0;i<count;i++){
    int offset=count*2+Bin.U16(bytes,i*2);Bin.Require(offset<=bytes.Length-2,"Sprite header exceeds its directory.");
    int length=2+bytes[offset+1]*3;Bin.Require(bytes[offset+1]>0&&offset<=bytes.Length-length,"Truncated sprite header.");input[i]=Bin.Slice(bytes,offset,length);
   }
   var result=Build(address,input);Bin.Require(result.data.SequenceEqual(bytes),"Sprite directory has overlapping, noncanonical or trailing data.");return result;
  }
  public static byte[][] Capture(byte[] source){return Enumerable.Range(0,232).Select(id=>{var image=GraphicsAssets.Describe(source,true,id);return Bin.Slice(source,image.Header,2+image.Width*3);}).ToArray();}
  public static SpriteCatalogDirectory Build(int address,IEnumerable<byte[]> images){
   Bin.Require(images!=null,"Missing sprite headers.");var input=images.Select(h=>h==null?null:(byte[])h.Clone()).ToArray();
   Bin.Require(input.Length>=232&&input.Length<=256,"Sprite directories need232..256 frames.");
   Bin.Require(address>=0&&address<0x200000,"Sprite directory must fit the Super FX2MiB window.");
   var unique=new List<byte[]>();var indices=new int[input.Length];
   for(int i=0;i<input.Length;i++){
    byte[] h=input[i];Bin.Require(h!=null&&h.Length>=5&&h[1]>0&&h.Length==2+h[1]*3,"Invalid sprite header dimensions.");
    for(int x=0;x<h[1];x++){int p=2+x*3;Bin.Require(h[p+2]<=0x5f&&GraphicsAssets.Address(h,p)<0x200000,"Sprite strip exceeds the Super FX2MiB window.");}
    int index=unique.FindIndex(prior=>prior.SequenceEqual(h));if(index<0){index=unique.Count;unique.Add(h);}indices[i]=index;
   }
   int length=input.Length*2+unique.Sum(h=>h.Length);Bin.Require(length<=65536-(address&65535)&&address<=0x200000-length,"Sprite directory exceeds its native ROM bank.");
   var bytes=new byte[length];var locations=new int[unique.Count];int cursor=input.Length*2;
   for(int i=0;i<unique.Count;i++){locations[i]=cursor;Buffer.BlockCopy(unique[i],0,bytes,cursor,unique[i].Length);cursor+=unique[i].Length;}
   var offsets=new int[input.Length];for(int i=0;i<input.Length;i++){offsets[i]=locations[indices[i]];Bin.W16(bytes,i*2,offsets[i]-input.Length*2);}
   return new SpriteCatalogDirectory(address,bytes,offsets);
  }
 }
}
