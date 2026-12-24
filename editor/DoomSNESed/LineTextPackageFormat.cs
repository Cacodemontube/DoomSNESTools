using System;using System.Collections.Generic;using System.IO;using System.IO.Compression;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Paired, self-describing ROM format. Installation/retirement/compaction are
 // separate: building a package alone must not enable private linedef255.
 public static class LineTextPackageFormat {
  public const int CodeKind=67,DataKind=68,CodeSize=1456,DataPrefix=48,Dispatch=64,State=128,Draw=288,Glyph=768,Selectors=880;
  public const int ExtendedDraw=1456,ExtendedSize=ExtendedDraw+3*LineTextRevealDrawCode.Size,UseDispatch=384,UseState=448;
  public static int CodeBytes(LineTextDocument doc){return doc.Version>=2?ExtendedSize:CodeSize;}
  public static int CommandBytes(int version){return version>=2?7:5;}
  static readonly byte[] Owner=Encoding.ASCII.GetBytes("DSTENG01"),CodeTag=Encoding.ASCII.GetBytes("DSTLTXC1"),DataTag=Encoding.ASCII.GetBytes("DSTLTXD1");
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  static int U24(byte[] b,int at){return b[at]|b[at+1]<<8|b[at+2]<<16;}static void W24(byte[] b,int at,int n){b[at]=(byte)n;b[at+1]=(byte)(n>>8);b[at+2]=(byte)(n>>16);}
  static byte[] Encode(LineTextDocument doc){byte[] plain=Utf8.GetBytes(ProjectJson.Create().Serialize(doc));Bin.Require(plain.Length<=1048576,"Linedef text metadata exceeds 1 MiB.");using(var output=new MemoryStream()){using(var zip=new DeflateStream(output,CompressionMode.Compress,true))zip.Write(plain,0,plain.Length);return output.ToArray();}}
  static LineTextDocument Decode(byte[] b,int start,int length){using(var input=new MemoryStream(b,start,length,false))using(var zip=new DeflateStream(input,CompressionMode.Decompress))using(var output=new MemoryStream()){byte[] buffer=new byte[4096];int n;while((n=zip.Read(buffer,0,buffer.Length))>0){Bin.Require(output.Length+n<=1048576,"Linedef metadata expands beyond 1 MiB.");output.Write(buffer,0,n);}return ProjectJson.Create().Deserialize<LineTextDocument>(Utf8.GetString(output.ToArray()));}}
  static uint Checksum(byte[] b){uint hash=2166136261;for(int i=16;i<b.Length;i++)if(i<36||i>=40)hash=unchecked((hash^b[i])*16777619);return hash;}
  static void Hash(byte[] b){uint hash=Checksum(b);for(int i=0;i<4;i++)b[36+i]=(byte)(hash>>(i*8));}
  public static byte[] BuildCode(int address,int dataAddress,LineTextDocument doc,bool mirrored=false){
   doc.Validate();Bin.Require(address>=0x1f0010&&address<=0x200000-CodeBytes(doc)&&dataAddress>=0&&dataAddress<0x200000-DataPrefix,"Linedef text package exceeds native ROM.");
   var payload=new byte[CodeBytes(doc)-16];Buffer.BlockCopy(CodeTag,0,payload,0,8);Bin.W16(payload,8,doc.Version);Bin.W16(payload,10,doc.Texts.Count);W24(payload,12,dataAddress);
   Action<int,byte[]> code=(at,bytes)=>Buffer.BlockCopy(bytes,0,payload,at-16,bytes.Length);
   code(Dispatch,LineTextTriggerBridge.Dispatch(address+Dispatch,LineTextDocument.Action,address+State));code(State,LineTextTriggerStateCode.Build(address+State,dataAddress+DataPrefix,doc.Texts.Count,doc.Options.Enabled));
   if(doc.Version>=2){payload[16]=(byte)((doc.HasUse?1:0)|(doc.SecretMessage!=0?2:0));payload[17]=(byte)doc.SecretMessage;payload[18]=(byte)doc.RevealRevision;if(doc.SecretMessage!=0)code(Draw,SecretTextTriggerCode.Build(address+Draw,doc.SecretMessage,doc.TotalDuration(doc.SecretMessage-1)));if(doc.HasUse){code(UseDispatch,LineTextUseCode.Dispatch(address+UseDispatch,address+UseState));code(UseState,LineTextUseCode.State(address+UseState,dataAddress+DataPrefix,doc.Texts.Count,doc.Options.Enabled));}}
   code(Glyph,LineTextGlyphCode.Build(address+Glyph,mirrored));for(int strip=0;strip<3;strip++){
    int drawOffset=doc.Version>=2?ExtendedDraw+strip*LineTextRevealDrawCode.Size:Draw+strip*LineTextDrawCode.Size;
    code(drawOffset,doc.Version>=2?LineTextRevealDrawCode.Build(address+drawOffset,address+Glyph,0x40+(dataAddress>>16),LineTextMessageCode.Returns[strip],strip,doc.RevealRevision>=1):LineTextDrawCode.Build(address+drawOffset,address+Glyph,0x40+(dataAddress>>16),LineTextMessageCode.Returns[strip]));
    code(Selectors+strip*LineTextMessageCode.Size,LineTextMessageCode.Build(address+Selectors+strip*LineTextMessageCode.Size,strip,dataAddress+DataPrefix,doc.Texts.Count,0x40+(dataAddress>>16),address+drawOffset,doc.Version>=2,mirrored));
   }
   return EngineStorage.Wrap(payload,CodeKind,31);
  }
  public static byte[] BuildData(Rom rom,int address,int codeAddress,LineTextDocument doc,IEnumerable<GraphicReplacement> graphics){
   doc.Validate();byte[] metadata=Encode(doc);Bin.Require(metadata.Length<=65535&&address>=0&&address<0x200000-DataPrefix&&codeAddress>=0x1f0010&&codeAddress<=0x200000-CodeBytes(doc),"Linedef metadata or owner address exceeds native format.");
   int records=doc.Texts.Count*8,drawStart=DataPrefix+records+metadata.Length;
   var draw=LineTextDrawData.Build(rom,Enumerable.Range(0,doc.Texts.Count).Select(doc.Layout).ToList(),address+drawStart,graphics,doc.Version>=2);
   int length=drawStart+draw.Bytes.Length;Bin.Require((address&65535)+length<=65536&&address+length<=0x200000,"Linedef text data must fit one native ROM bank.");
   var payload=new byte[length-16];Buffer.BlockCopy(DataTag,0,payload,0,8);Bin.W16(payload,8,doc.Version);Bin.W16(payload,10,doc.Texts.Count);Bin.W16(payload,12,metadata.Length);Bin.W16(payload,14,draw.Bytes.Length);W24(payload,16,codeAddress);
   for(int i=0;i<doc.Texts.Count;i++){int at=DataPrefix-16+i*8;var spec=doc.Spec(i);bool reveal=doc.Version>=2&&spec.Style==LineTextStyle.StoryOverlay;Bin.W16(payload,at,doc.TotalDuration(i));payload[at+2]=(byte)((spec.Once?1:0)|(reveal?2:0));payload[at+3]=(byte)(reveal?LineTextReveal.FramesPerCharacter:0);Bin.W16(payload,at+4,address+drawStart+draw.MessageOffsets[i]);if(reveal)Bin.W16(payload,at+6,doc.Layout(i).CharacterCount);}
   Buffer.BlockCopy(metadata,0,payload,DataPrefix-16+records,metadata.Length);Buffer.BlockCopy(draw.Bytes,0,payload,drawStart-16,draw.Bytes.Length);byte[] result=EngineStorage.Wrap(payload,DataKind,address>>16);Hash(result);return result;
  }
  public static LineTextDocument ReadData(byte[] source,int address,out int codeAddress,out byte[] data){
   Bin.Require(source!=null&&address>=0&&address<=source.Length-DataPrefix&&Bin.Matches(source,address,Owner)&&Bin.U16(source,address+8)==DataKind&&Bin.U16(source,address+12)==address>>16&&Bin.U16(source,address+14)==1&&Bin.Matches(source,address+16,DataTag)&&(Bin.U16(source,address+24)==1||Bin.U16(source,address+24)==2),"Invalid linedef text data owner.");
   int length=16+Bin.U16(source,address+10),count=Bin.U16(source,address+26),metadata=Bin.U16(source,address+28),draw=Bin.U16(source,address+30);Bin.Require(count<=255&&metadata>0&&length==DataPrefix+count*8+metadata+draw&&(address&65535)+length<=65536&&address+length<=Math.Min(source.Length,0x200000),"Linedef text owner lengths exceed native ROM.");
   data=source.Skip(address).Take(length).ToArray();uint hash=Checksum(data),stored=(uint)(data[36]|data[37]<<8|data[38]<<16|data[39]<<24);Bin.Require(hash==stored,"Linedef text owner checksum differs.");
   var doc=Decode(data,DataPrefix+count*8,metadata);doc.Validate();Bin.Require(doc.Texts.Count==count&&doc.Version==Bin.U16(data,24),"Linedef text metadata count/version differs.");codeAddress=U24(data,32);byte[] code=BuildCode(codeAddress,address,doc,MirrorMode.Active(source));Bin.Require(Bin.Matches(source,codeAddress,code),"Linedef text native code differs from its document.");
   for(int i=0;i<count;i++){int at=DataPrefix+i*8;Bin.Require(Bin.U16(data,at)==doc.TotalDuration(i)&&data[at+2]==((doc.Spec(i).Once?1:0)|(doc.Version>=2&&doc.Spec(i).Style==LineTextStyle.StoryOverlay?2:0))&&data[at+3]==(doc.Version>=2&&doc.Spec(i).Style==LineTextStyle.StoryOverlay?LineTextReveal.FramesPerCharacter:0)&&Bin.U16(data,at+6)==(doc.Version>=2&&doc.Spec(i).Style==LineTextStyle.StoryOverlay?doc.Layout(i).CharacterCount:0),"Linedef text runtime settings differ from metadata.");int directory=Bin.U16(data,at+4)-(address&65535);Bin.Require(directory>=DataPrefix+count*8+metadata&&directory<=data.Length-6,"Linedef text directory exceeds its owner.");for(int strip=0;strip<3;strip++){int cursor=Bin.U16(data,directory+strip*2)-(address&65535);Bin.Require(cursor>=DataPrefix+count*8+metadata&&cursor<data.Length,"Linedef text list exceeds its owner.");int lastOrdinal=0;while(data[cursor]!=0){Bin.Require(cursor<=data.Length-CommandBytes(doc.Version)-1&&data[cursor]>=0x40&&data[cursor]<=0x5f&&unchecked((sbyte)data[cursor+1])>=-7&&unchecked((sbyte)data[cursor+1])<72&&data[cursor+2]<=136&&U24(new[]{data[cursor+3],data[cursor+4],(byte)(data[cursor]&31)},0)<=0x200000-64,"Linedef text glyph command is invalid.");if(doc.Version>=2){int ordinal=Bin.U16(data,cursor+5);Bin.Require(ordinal>lastOrdinal&&ordinal<=doc.Layout(i).CharacterCount,"Text reveal ordinal exceeds its layout.");lastOrdinal=ordinal;}cursor+=CommandBytes(doc.Version);}}}
   return doc;
  }
  public static byte[] RelocateData(byte[] original,int previous,int address,int codeAddress){
   Bin.Require(original!=null&&original.Length>=DataPrefix&&previous>=0&&address>=0&&address+original.Length<=0x200000&&(address&65535)+original.Length<=65536&&codeAddress>=0x1f0010&&codeAddress<=0x200000-CodeSize,"Relocated linedef text exceeds its native bank.");
   Bin.Require(Bin.Matches(original,0,Owner)&&Bin.Matches(original,16,DataTag)&&Bin.U16(original,8)==DataKind&&16+Bin.U16(original,10)==original.Length&&previous+original.Length<=0x200000,"Choose a validated linedef text data owner before relocating it.");
   byte[] data=(byte[])original.Clone();int count=Bin.U16(data,26),oldLow=previous&65535,version=Bin.U16(data,24);var directories=new HashSet<int>();var commands=new HashSet<int>();
   for(int i=0;i<count;i++){int at=DataPrefix+i*8,directory=Bin.U16(original,at+4)-oldLow;Bin.W16(data,at+4,address+directory);directories.Add(directory);}
   foreach(int directory in directories)for(int strip=0;strip<3;strip++){int cursor=Bin.U16(original,directory+strip*2)-oldLow;Bin.W16(data,directory+strip*2,address+cursor);while(original[cursor]!=0){commands.Add(cursor);cursor+=CommandBytes(version);}}
   foreach(int cursor in commands){int font=((original[cursor]&31)<<16)|Bin.U16(original,cursor+3);if(font>=previous&&font<previous+original.Length){int moved=address+font-previous;data[cursor]=(byte)(0x40+(moved>>16));Bin.W16(data,cursor+3,moved);}}
   Bin.W16(data,12,address>>16);W24(data,32,codeAddress);Hash(data);return data;
  }
 }
}
