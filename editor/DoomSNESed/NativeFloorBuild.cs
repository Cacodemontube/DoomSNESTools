using System;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Reserve code and independent native-bank tiles before media packing; bind
 // final addresses only after the renderer/demo graphs have been finalized.
 public static class NativeFloorBuild {
  public const int PendingKind=108;static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTFLP01"),Header=Encoding.ASCII.GetBytes("DSTENG01"),TileTag=Encoding.ASCII.GetBytes("DSTFLTX1");
  static NativeFloorTextureProject Resolve(Rom rom){var draft=rom.Project.Engine==null?null:rom.Project.Engine.Floors;return draft??(NativeFloorAllocation.Find(rom.Bytes)==null?null:NativeFloorAllocation.Find(rom.Bytes).Project);}
  public static bool Needs(Rom rom){return Resolve(rom)!=null;}
  static int CodeSize(int count,bool high){return 16+320+count*4+NativeFloorAllocation.LowStubBytes+NativeFloorMixedStreamCode.Size*(high?2:1)+288+1024;}
  static byte[] Reservation(int size){Bin.Require(size>=CodeSize(1,false)&&size<65536,"Invalid floor code reservation.");var payload=new byte[size-16];Buffer.BlockCopy(Tag,0,payload,0,8);Bin.W16(payload,8,1);return EngineStorage.Wrap(payload,PendingKind,30);}
  static IEnumerable<int> Scan(byte[] rom,int kind,byte[] tag,int start,int end){
   int p=start;while(p+32<=end){p=Array.IndexOf(rom,Header[0],p,end-p);if(p<0||p+32>end)yield break;if(Bin.Matches(rom,p,Header)&&Bin.U16(rom,p+8)==kind&&Bin.Matches(rom,p+16,tag))yield return p;p++;}
  }
  public static IEnumerable<EngineBlob> PendingBlobs(byte[] rom){
   var roots=Scan(rom,PendingKind,Tag,0x1e0000,0x1f0000).Concat(rom.Length>0x200000?Scan(rom,PendingKind,Tag,0x200000,rom.Length):Enumerable.Empty<int>()).ToArray();if(roots.Length==0)yield break;Bin.Require(roots.Length==1,"Duplicate floor code reservations.");int address=roots[0],size=16+Bin.U16(rom,address+10);byte[] expected=Reservation(size);Bin.Require(address+size<=rom.Length&&Bin.Matches(rom,address,expected),"Floor code reservation differs.");yield return new EngineBlob{Kind=PendingKind,RequiredBank=30,InitialAddress=address,Data=expected,Pointers=new int[0]};
   foreach(int tile in Scan(rom,NativeFloorAllocation.TileKind,TileTag,0,rom.Length)){Bin.Require(tile+NativeFloorAllocation.TileSize<=rom.Length,"Floor tile reservation exceeds ROM.");yield return new EngineBlob{Kind=NativeFloorAllocation.TileKind,RequiredBank=-1,InitialAddress=tile,Data=Bin.Slice(rom,tile,NativeFloorAllocation.TileSize),Pointers=new int[0]};}
  }
  public static void Prepare(Rom rom,byte[] target,List<Section> free){
   var project=Resolve(rom);if(project==null)return;project.Validate();Bin.Require(!RomLayout.SourceBuilt(rom.Bytes),"Textured floors require a verified retail engine layout.");var owner=NativeFloorAllocation.Find(target);
   if(owner!=null){var view=NativeFloorAllocation.View(target);Buffer.BlockCopy(view,0,target,0,target.Length);foreach(var block in owner.Blobs(target)){for(int i=0;i<block.Data.Length;i++)target[block.InitialAddress+i]=255;free.Add(new Section{Start=block.InitialAddress,Size=block.Data.Length});}}
   rom.EngineBlocks.RemoveAll(b=>b.Kind==NativeFloorAllocation.Kind||b.Kind==NativeFloorAllocation.TileKind||b.Kind==PendingKind);NativeLookLowFloorCode.VerifyRetail(target);var renderer=RendererAllocation.Find(target);Bin.Require(renderer==null||!renderer.LookHorizon,"Experimental textured floors do not yet support vertical look.");var plan=project.Plan();bool high=renderer!=null||RendererSettings.Get(rom.Project.Engine,rom.Bytes);int size=CodeSize(plan.Tiles.Length,high);
   Action<byte[],int,int> stage=(data,kind,bank)=>{var choices=free.Where(s=>s.Start>=0x200000).ToList();Bin.Require(choices.Any(s=>s.Size>=data.Length),"Floor compilation needs temporary asset space.");int used=0,address=GraphicsAssets.Store(target,data,choices,ref used);rom.EngineBlocks.Add(new EngineBlob{Kind=kind,RequiredBank=bank,InitialAddress=address,Data=data,Pointers=new int[0]});rom.Budget.EngineAllocated+=used;};
   stage(Reservation(size),PendingKind,30);foreach(byte[] pixels in plan.Tiles)stage(NativeFloorAllocation.TileData(0x1f0000,pixels),NativeFloorAllocation.TileKind,-1);
  }
  public static int Rebase(EngineBlob blob,byte[] target,int address){
   byte[] data=blob.Kind==PendingKind?Reservation(blob.Data.Length):NativeFloorAllocation.TileData(address<0x200000?address:0x1f0000,Bin.Slice(blob.Data,32,4096));Buffer.BlockCopy(data,0,blob.Data,0,data.Length);Buffer.BlockCopy(data,0,target,address,data.Length);return 0;
  }
  public static byte[] Finish(Rom rom,byte[] image){
   var project=Resolve(rom);if(project==null)return image;var blocks=PendingBlobs(image).ToArray();var code=blocks.SingleOrDefault(b=>b.Kind==PendingKind);Bin.Require(code!=null&&code.InitialAddress>=0x1e0000&&code.InitialAddress+code.Data.Length<=0x1f0000,"Floor draw code was not packed into native bank5e (image "+image.Length+", root "+(code==null?"missing":code.InitialAddress.ToString("X6"))+"). "+rom.Budget.EnginePackingError);
   var plan=project.Plan();var candidates=blocks.Where(b=>b.Kind==NativeFloorAllocation.TileKind).ToArray();Bin.Require(candidates.Length==plan.Tiles.Length,"Floor tile reservation count differs.");var addresses=new int[plan.Tiles.Length];for(int i=0;i<addresses.Length;i++){var matches=candidates.Where(b=>Bin.Slice(b.Data,32,4096).SequenceEqual(plan.Tiles[i])).ToArray();Bin.Require(matches.Length==1,"Floor tile pixels were lost or duplicated during packing.");addresses[i]=matches[0].InitialAddress;}
   bool high=RendererAllocation.Find(image)!=null;Bin.Require(code.Data.Length==CodeSize(addresses.Length,high),"Renderer/floor reservation sizes differ.");BuildProgress.Step(92,"Binding floor textures","Linking native floor/ceiling spans,lighting and sky to packed texture tiles");var owner=NativeFloorAllocation.Install(image,code.InitialAddress,project,addresses);rom.EngineBlocks.Clear();rom.EngineBlocks.AddRange(EngineStorage.Owned(image));EngineStorage.AccountRetained(rom,image);rom.Budget.OutputBytes=image.Length;WadConverter.Checksum(image);return image;
  }
 }
}
