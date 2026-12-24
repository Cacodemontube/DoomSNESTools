using System;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Coordinated code and tile ownership. Compiler preparation must detach this
 // owner before moving a renderer or tiles; installation occurs after packing.
 public sealed class NativeFloorAllocation {
  public const int Kind=106,TileKind=107,TileSize=4128,LowStubBytes=192;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTFLT01"),TileTag=Encoding.ASCII.GetBytes("DSTFLTX1"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  public int Address,HighSite,HighContinuation,HighBank;public byte[] HighOriginal;
  public NativeFloorTextureProject Project;public int[] TileAddresses;
  public int Prefix{get{return 320+TileAddresses.Length*4;}}
  public int Body{get{return Address+16+Prefix;}}
  public int LowMixed{get{return Body+LowStubBytes;}}
  public int HighMixed{get{return LowMixed+NativeFloorMixedStreamCode.Size;}}
  public int Slopes{get{return LowMixed+NativeFloorMixedStreamCode.Size*(HighSite>=0?2:1);}}
  public int Textures{get{return Slopes+288;}}
  public int Size{get{return Textures+1024-Address;}}
  static void W32(byte[] b,int p,int n){Bin.W16(b,p,n);Bin.W16(b,p+2,n>>16);}
  static int R32(byte[] b,int p){return Bin.U16(b,p)|(Bin.U16(b,p+2)<<16);}
  static uint Hash(byte[] data){uint h=2166136261;foreach(byte value in data)h=unchecked((h^value)*16777619);return h;}
  public static byte[] TileData(int address,byte[] pixels){
   Bin.Require(address>=0&&address<=0x200000-TileSize&&(address&65535)+TileSize<=65536&&pixels!=null&&pixels.Length==4096,"Floor tile owner crosses a native ROM bank.");
   var payload=new byte[4112];Buffer.BlockCopy(TileTag,0,payload,0,8);W32(payload,8,(int)Hash(pixels));Buffer.BlockCopy(pixels,0,payload,16,4096);return EngineStorage.Wrap(payload,TileKind,address>>16);
  }
  static byte[] ReadTile(byte[] rom,int address){
   Bin.Require(address>=0&&address<=Math.Min(rom.Length,0x200000)-TileSize,"Invalid floor tile address.");var pixels=Bin.Slice(rom,address+32,4096);Bin.Require(Bin.Matches(rom,address,TileData(address,pixels)),"Floor tile owner or pixel checksum differs.");return pixels;
  }
  public static NativeFloorAllocation Create(byte[] predecessor,int address,NativeFloorTextureProject project,int[] tiles){
   project.Validate();var plan=project.Plan();Bin.Require(tiles!=null&&tiles.Length==plan.Tiles.Length,"Floor tile placements differ from the texture plan.");
   NativeLookLowFloorCode.VerifyRetail(predecessor);var renderer=RendererAllocation.Find(predecessor);Bin.Require(renderer==null||!renderer.LookHorizon,"Experimental textured floors do not yet support the vertical-look renderer.");
   int site=renderer==null?-1:(renderer.Program.DrawingBank-0x40)*65536+renderer.Program.DrawingAddress(0x6b00);
   var owner=new NativeFloorAllocation{Address=address,Project=project.Clone(),TileAddresses=(int[])tiles.Clone(),HighSite=site,HighOriginal=site<0?new byte[8]:Bin.Slice(predecessor,site,8),HighContinuation=renderer==null?0:renderer.Program.DrawingAddress(0x7600),HighBank=renderer==null?0:renderer.Program.DrawingBank};
   Bin.Require(address>=0x1e0000&&address+owner.Size<=0x1f0000,"Floor draw code/tables must fit native GSU bank5e.");
   for(int i=0;i<tiles.Length;i++){Bin.Require(ReadTile(predecessor,tiles[i]).SequenceEqual(plan.Tiles[i]),"Floor tile placement does not contain its selected pixels.");Bin.Require(tiles[i]+TileSize<=address||tiles[i]>=address+owner.Size,"Floor tile overlaps its code owner.");}
   for(int i=0;i<tiles.Length;i++)for(int j=0;j<i;j++)Bin.Require(tiles[i]+TileSize<=tiles[j]||tiles[j]+TileSize<=tiles[i],"Floor tile owners overlap.");return owner;
  }
  public byte[] Data(){
   var plan=Project.Plan();var payload=new byte[Size-16];payload[0]=0xff;Bin.W16(payload,1,Body&65535);payload[3]=1;Buffer.BlockCopy(Tag,0,payload,4,8);Bin.W16(payload,12,1);Bin.W16(payload,14,Project.Enabled?1:0);Bin.W16(payload,16,TileAddresses.Length);W32(payload,18,HighSite);Bin.W16(payload,22,HighContinuation);payload[24]=(byte)HighBank;Buffer.BlockCopy(HighOriginal,0,payload,28,8);Buffer.BlockCopy(plan.Selectors,0,payload,64,256);for(int i=0;i<TileAddresses.Length;i++)W32(payload,320+i*4,TileAddresses[i]);
   if(Project.Enabled){var c=new AutomapSectorPolygonCode.Code(Body&65535);var m=EngineRamLayout.Retail;c.Emit(m.WordInstruction(true,2,"RLNextCode"));c.Emit(m.WordInstruction(false,11,"TRObjPlotPtr"));c.Word(0,1);c.Emit(0x3d,0x4e);c.Word(0,0x5c);c.Emit(0x3f,0xdf);c.Word(15,LowMixed&65535);c.Emit(1);while(c.Bytes.Count<32)c.Emit(1);c.Emit(m.WordInstruction(false,0,"RLNextCode"));c.Word(9,0);c.Emit(0x3d,0x99,1);c.Finish();Buffer.BlockCopy(c.Bytes.ToArray(),0,payload,Prefix,c.Bytes.Count);
   }else{byte[] native=NativeLookLowFloorCode.Build(Body&65535);Buffer.BlockCopy(native,0,payload,Prefix,native.Length);}
   byte[] low=NativeFloorMixedStreamCode.Build(LowMixed,0x9d30,2,EngineRamLayout.Retail,Textures,Slopes,0x5c,(Body+32)&65535,0x5e);Buffer.BlockCopy(low,0,payload,LowMixed-Address-16,low.Length);
   if(HighSite>=0){byte[] high=NativeFloorMixedStreamCode.Build(HighMixed,0x9d30,1,EngineRamLayout.HighDetailPrototype,Textures,Slopes,0x5c,HighContinuation,HighBank);Buffer.BlockCopy(high,0,payload,HighMixed-Address-16,high.Length);}
   for(int y=0;y<144;y++)Bin.W16(payload,Slopes-Address-16+y*2,Math.Min(32767,65536/(y<=71?72-y:y-71)));
   var descriptors=plan.Descriptors(TileAddresses.Select(p=>p+32).ToArray());Buffer.BlockCopy(descriptors,0,payload,Textures-Address-16,descriptors.Length);return EngineStorage.Wrap(payload,Kind,30);
  }
  static int Anchor(byte[] rom){
   if(rom==null||rom.Length<0x200000)return -1;int p=NativeLookLowFloorCode.Hook;if(!Bin.Matches(rom,p,new byte[]{0xf0})||rom[p+3]!=0xa8||rom[p+4]!=0x5e||!Bin.Matches(rom,p+5,new byte[]{0x3d,0x98,1}))return -1;int address=0x1e0000+Bin.U16(rom,p+1)-16;if(address<0x1e0000||address+80>0x1f0000||!Bin.Matches(rom,address+20,Tag))return -1;return address;
  }
  // Only restore hooks here: renderer readers use this view to validate their
  // original graph without recursively invoking complete floor-owner reading.
  public static byte[] View(byte[] rom){
   int address=Anchor(rom);if(address<0)return rom;int p=address+16,count=Bin.U16(rom,p+16),site=R32(rom,p+18);Bin.Require(Bin.Matches(rom,address,Header)&&Bin.U16(rom,address+8)==Kind&&Bin.U16(rom,address+12)==30&&Bin.U16(rom,address+14)==1&&Bin.U16(rom,p+12)==1&&Bin.U16(rom,p+14)<=1&&count>=1&&count<=256,"Invalid floor ownership metadata.");
   int body=address+16+320+count*4,size=body+LowStubBytes+NativeFloorMixedStreamCode.Size*(site>=0?2:1)+288+1024-address;Bin.Require(address+size<=0x1f0000&&Bin.U16(rom,address+10)==size-16&&Bin.Matches(rom,p,new byte[]{0xff,(byte)body,(byte)(body>>8),1}),"Floor owner range or entry differs.");
   var view=(byte[])rom.Clone();byte[] native=NativeLookLowFloorCode.Build(NativeLookLowFloorCode.NativePC);Buffer.BlockCopy(native,0,view,NativeLookLowFloorCode.Hook,8);
   if(site>=0){Bin.Require(site<=0x200000-8&&site+8<=address||site>=address+size&&site<=0x200000-8,"Floor renderer hook overlaps or exceeds its owner.");byte[] expected=Bin.U16(rom,p+14)!=0?NativeLookLowFloorCode.Bridge(body+LowStubBytes+NativeFloorMixedStreamCode.Size):Bin.Slice(rom,p+28,8);Bin.Require(Bin.Matches(rom,site,expected),"Floor renderer bridge differs.");Buffer.BlockCopy(rom,p+28,view,site,8);}else Bin.Require(site==-1,"Invalid floor renderer hook address.");return view;
  }
  public static NativeFloorAllocation Find(byte[] rom){int address=Anchor(rom);if(address<0)return null;byte[] view=View(rom);int p=address+16,count=Bin.U16(rom,p+16);var tiles=new int[count];var pixels=new byte[count][];for(int i=0;i<count;i++){tiles[i]=R32(rom,p+320+i*4);pixels[i]=ReadTile(rom,tiles[i]);}
   var project=new NativeFloorTextureProject{Enabled=Bin.U16(rom,p+14)!=0,DefaultPixels=pixels[0]};for(int i=0;i<255;i++){int index=rom[p+64+i];Bin.Require(index<count,"Floor texture selector exceeds its tile owner list.");if(index>0)project.Textures.Add(new NativeFloorTextureOverride{Colour=i,Pixels=pixels[index]});}
   var owner=Create(view,address,project,tiles);Bin.Require(Bin.Matches(rom,address,owner.Data())&&Bin.Matches(rom,NativeLookLowFloorCode.Hook,NativeLookLowFloorCode.Bridge(address+16)),"Floor code,metadata or low-detail bridge differs.");return owner;
  }
  public static NativeFloorAllocation Install(byte[] rom,int address,NativeFloorTextureProject project,int[] tiles){
   var owner=Create(rom,address,project,tiles);var staged=(byte[])rom.Clone();byte[] data=owner.Data();Buffer.BlockCopy(data,0,staged,address,data.Length);byte[] low=NativeLookLowFloorCode.Bridge(address+16);Buffer.BlockCopy(low,0,staged,NativeLookLowFloorCode.Hook,low.Length);if(owner.HighSite>=0&&project.Enabled){byte[] high=NativeLookLowFloorCode.Bridge(owner.HighMixed);Buffer.BlockCopy(high,0,staged,owner.HighSite,high.Length);}var checkedOwner=Find(staged);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return checkedOwner;
  }
  public IEnumerable<EngineBlob> Blobs(byte[] rom){
   yield return new EngineBlob{Kind=Kind,RequiredBank=30,InitialAddress=Address,Data=Data(),Pointers=new[]{NativeLookLowFloorCode.Hook+1}};
   foreach(int tile in TileAddresses)yield return new EngineBlob{Kind=TileKind,RequiredBank=-1,InitialAddress=tile,Data=Bin.Slice(rom,tile,TileSize),Pointers=new int[0]};
  }
 }
}
