using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Version 1 stores a single inline recording. Version 2 shares the loader
 // and owns a directory of independently packed, map-specific streams.
 public sealed class NativeDemoAllocation {
  public const int Kind=60,Prefix=64,TitleStub=16+Prefix,Body=TitleStub+16;
  public const int TitleHook=0x1ff017,ReturnHook=0x1ffaf6;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTDEM01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  public int Address{get;private set;}public bool Enabled{get;private set;}public bool Mouse{get;private set;}public int Size{get;private set;}
  public NativeDemoRecording Recording{get;private set;}
  public NativeDemoProject Project{get;private set;}
  public int[] Streams{get;private set;}
  byte[] originalLoader,originalTitle,originalReturn,originalLevel;
  internal static int CodeSize(NativeDemoProject project,bool mouse){
   if(!project.UsesPlaylist())return SizeFor(project.Data.Length,mouse);
   return Body+NativeDemoBootstrapCode.PlaylistSize(project.Entries().Count,project.Shuffle,mouse);
  }
  internal static NativeDemoProject Single(NativeDemoRecording recording,bool enabled){
   Bin.Require(recording!=null,"Missing native demo recording.");
   return new NativeDemoProject{Enabled=enabled,Name=recording.Name,Data=recording.Bytes};
  }
  internal System.Collections.Generic.IEnumerable<EngineBlob> StreamBlobs(byte[] rom){
   return Streams.Select(at=>NativeDemoStreams.Blob(rom,at));
  }
  NativeDemoBootstrapCode.Image Program(byte[] view){
   return NativeDemoBootstrapCode.Build(view,Address+Body,Recording,Mouse,Project.UsesPlaylist()?Project:null,Streams);
  }
  public static int SizeFor(int bytes,bool mouse){return Body+NativeDemoBootstrapCode.Size(bytes,mouse);}
  static uint Hash(byte[] data,int start,int length){uint value=2166136261;for(int i=start;i<start+length;i++)value=unchecked((value^data[i])*16777619);return value;}
  static void Word32(byte[] data,int at,uint value){Bin.W16(data,at,(int)value);Bin.W16(data,at+2,(int)(value>>16));}
  static void Copy(byte[] from,int start,byte[] to,int dest,int bytes){Buffer.BlockCopy(from,start,to,dest,bytes);}
  public static byte[] Encode(byte[] predecessor,int address,NativeDemoRecording recording,bool enabled){
   return EncodeProject(predecessor,address,Single(recording,enabled),null);
  }
  internal static byte[] EncodeProject(byte[] predecessor,int address,NativeDemoProject project,int[] streams){
   Bin.Require(predecessor!=null&&project!=null,"Missing native demo source or recording.");
   project.Validate();
   bool enabled=project.Enabled,playlist=project.UsesPlaylist();
   var recording=project.Read();
   bool mouse=MouseLoaderFormat.Find(predecessor)!=null;int size=CodeSize(project,mouse);
   if(playlist){
    Bin.Require(streams!=null&&streams.Length==project.Entries().Count,"Missing demo stream locations.");
    NativeDemoStreams.CheckRanges(address,size,streams,project);
    Bin.Require(!enabled||Bin.Matches(predecessor,TitleMenuPanel.LevelStore,TitleMenuPanel.NativeStore),"Demo playback needs the original New Game level store. Disable the XBAND selection screen first.");
   }
   Bin.Require(address>=0x1f0000&&address+size<=Math.Min(predecessor.Length,0x200000),"Native demo owner must fit bank5F.");
   bool waits=TitleBehavior.Read(predecessor);Bin.Require(!enabled||!waits,"Automatic demo playback requires title timeout; disable Wait for button/title-screen menu first.");
   byte[] codeContext=predecessor;
   if(!enabled&&!Bin.Matches(predecessor,TitleHook,new byte[]{0xad,0xf4,6,0xd0,4})){codeContext=(byte[])predecessor.Clone();Copy(new byte[]{0xad,0xf4,6,0xd0,4},0,codeContext,TitleHook,5);}
   var image=NativeDemoBootstrapCode.Build(codeContext,address+Body,recording,mouse,playlist?project:null,streams);
   var payload=new byte[size-16];Copy(Tag,0,payload,0,8);Bin.W16(payload,8,playlist?2:1);Bin.W16(payload,10,enabled?1:0);Bin.W16(payload,12,mouse?1:0);Bin.W16(payload,14,playlist?streams.Length:recording.Bytes.Length);Bin.W16(payload,16,image.Bytes.Length);
   if(playlist){Bin.W16(payload,18,project.Shuffle?1:0);Copy(predecessor,TitleMenuPanel.LevelStore,payload,52,3);}
   Copy(predecessor,GameplayHudLayout.LoaderHook,payload,20,15);Copy(predecessor,TitleHook,payload,35,5);Copy(predecessor,ReturnHook,payload,40,4);
   Word32(payload,44,Hash(recording.Bytes,0,recording.Bytes.Length));Word32(payload,48,Hash(payload,0,48));
   for(int i=Prefix;i<Prefix+16;i++)payload[i]=0xea;payload[Prefix]=0x5c;payload[Prefix+1]=(byte)image.Title;payload[Prefix+2]=(byte)(image.Title>>8);payload[Prefix+3]=0x5f;
   Copy(image.Bytes,0,payload,Body-16,image.Bytes.Length);return EngineStorage.Wrap(payload,Kind,31);
  }
  static void Restore(byte[] bytes,byte[] loader,byte[] title,byte[] ret){Copy(loader,0,bytes,GameplayHudLayout.LoaderHook,15);Copy(title,0,bytes,TitleHook,5);Copy(ret,0,bytes,ReturnHook,4);}
  public byte[] PredecessorView(byte[] rom){var copy=(byte[])rom.Clone();Restore(copy,originalLoader,originalTitle,originalReturn);if(originalLevel!=null)Copy(originalLevel,0,copy,TitleMenuPanel.LevelStore,3);Array.Clear(copy,Address,16);return copy;}
  static NativeDemoAllocation ReadData(byte[] rom,int address){
   Bin.Require(rom!=null&&address>=0x1f0000&&address+Body<=Math.Min(rom.Length,0x200000),"Native demo metadata is outside bank5F.");
   Bin.Require(Bin.Matches(rom,address,Header)&&Bin.U16(rom,address+8)==Kind&&Bin.U16(rom,address+12)==31&&Bin.U16(rom,address+14)==1&&Bin.Matches(rom,address+16,Tag),"Native demo ownership header differs.");
   int p=address+16,version=Bin.U16(rom,p+8);
   bool playlist=version==2;
   Bin.Require((version==1||playlist)&&Bin.U16(rom,p+10)<=1&&Bin.U16(rom,p+12)<=1&&(!playlist||Bin.U16(rom,p+18)<=1),"Unsupported native demo metadata version or flags.");
   bool enabled=Bin.U16(rom,p+10)!=0,mouse=Bin.U16(rom,p+12)!=0;
   int count=Bin.U16(rom,p+14);
   Bin.Require(!playlist||count>0&&count<=NativeDemoProject.Limit,"Invalid demo directory count.");
   int size=playlist?Body+NativeDemoBootstrapCode.PlaylistSize(count,Bin.U16(rom,p+18)!=0,mouse):SizeFor(count,mouse);
   Bin.Require(address+size<=Math.Min(rom.Length,0x200000)&&Bin.U16(rom,address+10)==size-16&&Bin.U16(rom,p+16)==size-Body,"Native demo declared size differs.");
   int[] streams=new int[0];
   NativeDemoProject project;
   if(playlist)project=NativeDemoStreams.ReadDirectory(rom,address+Body+NativeDemoBootstrapCode.DirectoryOffset(mouse),count,enabled,Bin.U16(rom,p+18)!=0,out streams);
   else project=Single(NativeDemoRecording.Read(Bin.Slice(rom,address+Body+NativeDemoBootstrapCode.RecordingOffset(count,mouse),count),"ROM demo recording"),enabled);
   var value=new NativeDemoAllocation{
    Address=address,Size=size,Enabled=enabled,Mouse=mouse,Recording=project.Read(),Project=project,Streams=streams,
    originalLoader=Bin.Slice(rom,p+20,15),originalTitle=Bin.Slice(rom,p+35,5),originalReturn=Bin.Slice(rom,p+40,4),
    originalLevel=playlist?Bin.Slice(rom,p+52,3):null
   };
   byte[] view=value.PredecessorView(rom),expected=EncodeProject(view,address,project,streams);
   Bin.Require(Bin.Matches(rom,address,expected),"Native demo metadata,recording or executable differs from its owned format.");return value;
  }
  public static NativeDemoAllocation Read(byte[] rom,int address){
   var owner=ReadData(rom,address);byte[] view=owner.PredecessorView(rom);
   if(owner.Enabled){var image=owner.Program(view);
    if(owner.originalLevel!=null)Bin.Require(Bin.Matches(rom,TitleMenuPanel.LevelStore,ChooseBridge(image.Choose)),"Native demo level selector differs.");
    Bin.Require(Bin.Matches(rom,TitleHook,TitleBridge(address))&&Bin.Matches(rom,ReturnHook,Call(image.Return))&&Bin.Matches(rom,GameplayHudLayout.LoaderHook,LoaderBridge(image.Bootstrap)),"Native demo entry hooks differ.");}
   else Bin.Require((owner.originalLevel==null||Bin.Matches(rom,TitleMenuPanel.LevelStore,owner.originalLevel))&&Bin.Matches(rom,TitleHook,owner.originalTitle)&&Bin.Matches(rom,ReturnHook,owner.originalReturn)&&Bin.Matches(rom,GameplayHudLayout.LoaderHook,owner.originalLoader),"Disabled native demo predecessor hooks differ.");
   return owner;
  }
  static byte[] ChooseBridge(int address){return new byte[]{0x20,(byte)address,(byte)(address>>8)};}
  static byte[] Call(int address){return new byte[]{0x22,(byte)address,(byte)(address>>8),0x5f};}
  static byte[] TitleBridge(int address){return Call(address+TitleStub).Concat(new byte[]{0xea}).ToArray();}
  static byte[] LoaderBridge(int bootstrap){var bytes=Enumerable.Repeat((byte)0xea,15).ToArray();bytes[0]=0x4c;Bin.W16(bytes,1,bootstrap);return bytes;}
  public static NativeDemoAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000)return null;
   if(rom[TitleHook]==0x22&&rom[TitleHook+3]==0x5f){int address=0x1f0000+Bin.U16(rom,TitleHook+1)-TitleStub;if(address>=0x1f0000&&address+Body<=0x200000&&Bin.Matches(rom,address+16,Tag))return Read(rom,address);}
   NativeDemoAllocation found=null;
   for(int p=0x1f0000;p+Body<=0x200000;p++)if(rom[p]==Header[0]&&Bin.Matches(rom,p,Header)&&Bin.U16(rom,p+8)==Kind&&Bin.Matches(rom,p+16,Tag)){
    Bin.Require(Bin.U16(rom,p+26)==0,"Enabled native demo lost its entry hook.");Bin.Require(found==null,"Duplicate dormant native demo owners.");found=Read(rom,p);p+=found.Size-1;
   }
   return found;
  }
  public static byte[] UnwrapActive(byte[] rom){
   // Fast no-op for every ordinary ROM. Full ownership validation is required
   // before presenting the predecessor to existing input/title readers.
   if(rom==null||rom.Length<0x200000||rom[TitleHook]!=0x22||rom[TitleHook+3]!=0x5f)return rom;
   int address=0x1f0000+Bin.U16(rom,TitleHook+1)-TitleStub;
   if(address<0x1f0000||address+Body>0x200000||!Bin.Matches(rom,address+16,Tag))return rom;
   return Read(rom,address).PredecessorView(rom);
  }
  public EngineBlob Blob(byte[] rom){var current=Read(rom,Address);return new EngineBlob{InitialAddress=Address,RequiredBank=31,Kind=Kind,Data=Bin.Slice(rom,Address,current.Size),Pointers=current.Enabled?new[]{TitleHook+1,ReturnHook+1,GameplayHudLayout.LoaderHook+1}.Concat(current.originalLevel==null?new int[0]:new[]{TitleMenuPanel.LevelStore+1}).ToArray():new int[0]};}
  public static NativeDemoAllocation Install(byte[] rom,int address,NativeDemoRecording recording,bool enabled){
   return InstallProject(rom,address,Single(recording,enabled),null);
  }
  internal static NativeDemoAllocation InstallProject(byte[] rom,int address,NativeDemoProject project,int[] streams){
   Bin.Require(Find(rom)==null,"A native demo owner already exists.");
   var staged=(byte[])rom.Clone();byte[] encoded=EncodeProject(staged,address,project,streams);
   Copy(encoded,0,staged,address,encoded.Length);
   if(project.Enabled)Hooks(staged,address);var owner=Read(staged,address);Copy(staged,0,rom,0,rom.Length);return owner;
  }
  static void Hooks(byte[] rom,int address){
   // ReadData is safe before hooks are installed: it validates the byte-exact
   // owner against its recorded normal predecessor,not the active entry sites.
   var owner=ReadData(rom,address);byte[] view=owner.PredecessorView(rom);var image=owner.Program(view);
   if(owner.originalLevel!=null)Copy(ChooseBridge(image.Choose),0,rom,TitleMenuPanel.LevelStore,3);
   Copy(TitleBridge(address),0,rom,TitleHook,5);Copy(Call(image.Return),0,rom,ReturnHook,4);Copy(LoaderBridge(image.Bootstrap),0,rom,GameplayHudLayout.LoaderHook,15);
  }
  public NativeDemoAllocation Change(byte[] rom,bool enabled,int address,NativeDemoRecording recording=null){
   var current=Read(rom,Address);
   if(current.originalLevel!=null){
    Bin.Require(recording==null,"Edit or replace a playlist stream through its project.");
    var project=current.Project.Clone();project.Enabled=enabled;
    Bin.Require(address==Address||address+current.Size<=Address||address>=Address+current.Size,"Demo relocation overlaps its old allocation.");
    var next=current.PredecessorView(rom);
    var relocated=InstallProject(next,address,project,current.Streams);
    Copy(next,0,rom,0,rom.Length);return relocated;
   }
   recording=recording??current.Recording;int nextSize=SizeFor(recording.Bytes.Length,current.Mouse);Bin.Require(address==Address&&nextSize<=current.Size||address+nextSize<=Address||address>=Address+current.Size,"Native demo relocation overlaps its old allocation or grows without a new reservation.");
   var staged=current.PredecessorView(rom);byte[] data=Encode(staged,address,recording,enabled);
   // Invalidate only our old ownership header. Old payload is unreachable and
   // may be reclaimed by the caller's explicit allocation/packing transaction.
   if(address!=Address)Array.Clear(staged,Address,16);Copy(data,0,staged,address,data.Length);if(enabled)Hooks(staged,address);
   var owner=Read(staged,address);Copy(staged,0,rom,0,rom.Length);return owner;
  }
 }
}
