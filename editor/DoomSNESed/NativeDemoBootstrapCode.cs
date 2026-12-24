using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Only a recognized predecessor loader may be composed here. The original
 // layout remains byte-identical for ROMs holding a single legacy demo.
 public static class NativeDemoBootstrapCode {
  public const int BootstrapBytes=256;
  public sealed class Image {public byte[] Bytes;public int Title,Return,Bootstrap,Choose;}
  static void Long(TitleMenuInputCode.Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
  static void Put(byte[] bytes,int offset,byte[] code,int limit){Bin.Require(code.Length<=limit,"Demo component exceeds its reserved slot.");Buffer.BlockCopy(code,0,bytes,offset,code.Length);}
  static int Aligned(int bytes){return(bytes+1)&~1;}
  static MouseBootstrapCode.Part[] Parts(int bytes,bool mouse,byte[] original,bool playlist=false){
   var parts=new[]{new MouseBootstrapCode.Part{Wram=NativeDemoWorkspace.Code,Bytes=playlist?NativeDemoStepCode.Build(NativeDemoWorkspace.Code,NativeDemoWorkspace.State,NativeDemoWorkspace.Data,NativeDemoWorkspace.DataBytes,true,true):NativeDemoStepCode.Build(bytes)},new MouseBootstrapCode.Part{Wram=NativeDemoControlCode.Input,Bytes=NativeDemoControlCode.BuildInput(mouse)},new MouseBootstrapCode.Part{Wram=NativeDemoControlCode.Exit,Bytes=NativeDemoControlCode.BuildExit()},new MouseBootstrapCode.Part{Wram=NativeDemoControlCode.Menu,Bytes=NativeDemoControlCode.BuildMenu()},new MouseBootstrapCode.Part{Wram=NativeDemoControlCode.OriginalConvert,Bytes=original??new byte[10]}};
   int offset=0;foreach(var part in parts){part.Offset=offset;offset+=Aligned(part.Bytes.Length);}return parts;
  }
  public static int Size(int recordingBytes,bool mouse=false){Bin.Require(recordingBytes>=4&&recordingBytes<=NativeDemoRecording.MaximumBytes&&recordingBytes%4==0,"Invalid demo recording allocation.");return Parts(recordingBytes,mouse,null).Sum(p=>Aligned(p.Bytes.Length))+recordingBytes+Aligned(NativeDemoControlCode.BuildTitle(0).Length)+Aligned(NativeDemoControlCode.BuildReturn(0).Length)+BootstrapBytes;}
  public static int RecordingOffset(int recordingBytes,bool mouse){Size(recordingBytes,mouse);return Parts(recordingBytes,mouse,null).Sum(p=>Aligned(p.Bytes.Length));}
  internal static int DirectoryOffset(bool mouse){
   return Parts(4,mouse,null,true).Sum(p=>Aligned(p.Bytes.Length));
  }
  internal static int PlaylistSize(int count,bool shuffle,bool mouse){
   return DirectoryOffset(mouse)+count*NativeDemoPlaylistCode.RecordBytes+NativeDemoPlaylistCode.Build(0,count,shuffle).Bytes.Length
       +Aligned(NativeDemoControlCode.BuildTitle(0).Length)+Aligned(NativeDemoControlCode.BuildReturn(0).Length)+BootstrapBytes;
  }
  public static Image Build(byte[] rom,int payload,NativeDemoRecording recording,bool mouse,NativeDemoProject project=null,int[] streams=null){
   NativeDemoWorkspace.VerifyLoaderContext(rom);NativeDemoWorkspace.Check(new NativeDemoWorkspace.Range[0]);
   bool playlist=project!=null;
   int count=playlist?project.Entries().Count:0;
   var parts=Parts(playlist?4:recording.Bytes.Length,mouse,NativeDemoControlCode.BuildOriginalConvert(rom),playlist);
   int recordingOffset=parts.Sum(p=>Aligned(p.Bytes.Length));
   var rotation=playlist?NativeDemoPlaylistCode.Build(payload+recordingOffset,count,project.Shuffle):null;
   int bytes=playlist?count*NativeDemoPlaylistCode.RecordBytes+rotation.Bytes.Length:recording.Bytes.Length;
   int title=recordingOffset+bytes,ret=title+Aligned(NativeDemoControlCode.BuildTitle(0).Length);
   int bootstrap=ret+Aligned(NativeDemoControlCode.BuildReturn(0).Length),size=bootstrap+BootstrapBytes;
   Bin.Require((payload>>16)==31&&(payload&65535)+size<=65536,"Demo integration candidate must fit native bank5F.");
   int previous=Bin.Matches(rom,GameplayHudLayout.LoaderHook,GameplayHudLayout.LoaderNative)?0:0x1f0000+Bin.U16(rom,GameplayHudLayout.LoaderHook+1);
   Bin.Require(previous==0||previous<payload||previous>=payload+size,"Demo loader would call itself.");
   Bin.Require(Bin.Matches(rom,0x1ff017,new byte[]{0xad,0xf4,6,0xd0,4})&&Bin.Matches(rom,0x1ffaf6,new byte[]{0x22,0x3c,0x20,0x7e}),"Native title/main entry hooks differ.");
   foreach(int offset in new[]{0x1c06bc,0x1c06c8})Bin.Require(Bin.Matches(rom,offset,new byte[]{0x20,0x14,0x29}),"Native controller call hook differs.");
   Bin.Require(Bin.Matches(rom,0x1c010b,new byte[]{0xad,0x16,7})&&Bin.Matches(rom,0x1c00ea,new byte[]{0x22,0x0f,0xa4,0x5f}),"Native exit/menu hooks differ.");
   Bin.Require(Bin.Matches(rom,0x1fa7d6,new byte[]{0xad,0,7,0xf0}),"Native transferred player-health mirror differs.");
   var result=Enumerable.Repeat((byte)0xea,size).ToArray();
   foreach(var part in parts)Put(result,part.Offset,part.Bytes,part.Bytes.Length);
   if(playlist){
    NativeDemoStreams.WriteDirectory(result,recordingOffset,project,streams);
    Put(result,recordingOffset+count*NativeDemoPlaylistCode.RecordBytes,rotation.Bytes,rotation.Bytes.Length);
   }else Put(result,recordingOffset,recording.Bytes,bytes);
   Put(result,title,NativeDemoControlCode.BuildTitle((payload+title)&65535),ret-title);Put(result,ret,NativeDemoControlCode.BuildReturn((payload+ret)&65535),bootstrap-ret);
   var c=new TitleMenuInputCode.Code((payload+bootstrap)&65535);
   if(previous==0)c.Emit(GameplayHudLayout.LoaderNative.Take(14).ToArray());else c.Word(0x20,previous);
   c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a,0x8b);
   var copies=parts.Select(p=>new[]{p.Offset,p.Wram,p.Bytes.Length});
   if(!playlist)copies=copies.Concat(new[]{new[]{recordingOffset,NativeDemoWorkspace.Data,bytes}});
   foreach(var area in copies){c.Word(0xa2,payload+area[0]);c.Word(0xa0,area[1]);c.Word(0xa9,area[2]-1);c.Emit(0x54,0x7e,0x5f);}
   if(playlist)c.Word(0x20,rotation.Load);
   Action<int,byte[]> patch=(address,code)=>{for(int i=0;i<code.Length;i+=2){int high=i+1<code.Length?code[i+1]:rom[0x1c0000+address-0x2000+i+1];c.Word(0xa9,code[i]|high<<8);Long(c,0x8f,0x7e0000+address+i);}};
   foreach(int call in new[]{0x26bc,0x26c8})patch(call,new byte[]{0x20,0,0x72});
   patch(0x210b,new byte[]{0x20,0,0x74});patch(0x20ea,new byte[]{0x22,0x80,0x74,0x7e});
   c.Emit(0xab,0x7a,0xfa,0x68,0x28,0x60);c.Finish();Put(result,bootstrap,c.Bytes.ToArray(),BootstrapBytes);
   return new Image{Bytes=result,Title=payload+title,Return=payload+ret,Bootstrap=payload+bootstrap,Choose=playlist?rotation.Choose:0};
  }
  public static void InstallCandidate(byte[] target,int payload,Image image){
   Bin.Require(payload>=0x1f0000&&payload+image.Bytes.Length<=0x200000,"Demo candidate allocation is outside bank5F.");Buffer.BlockCopy(image.Bytes,0,target,payload,image.Bytes.Length);
   byte[] title={0x22,(byte)image.Title,(byte)(image.Title>>8),0x5f,0xea},ret={0x22,(byte)image.Return,(byte)(image.Return>>8),0x5f};Buffer.BlockCopy(title,0,target,0x1ff017,title.Length);Buffer.BlockCopy(ret,0,target,0x1ffaf6,ret.Length);
   var loader=Enumerable.Repeat((byte)0xea,GameplayHudLayout.LoaderNative.Length).ToArray();loader[0]=0x4c;Bin.W16(loader,1,image.Bootstrap);Buffer.BlockCopy(loader,0,target,GameplayHudLayout.LoaderHook,loader.Length);
  }
 }
}
