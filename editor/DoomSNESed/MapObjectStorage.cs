using System;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 internal sealed class MapObjectAllocation {internal int Address,BodyBytes,Bank;internal int[] Pointers;internal int Length{get{return 32+BodyBytes;}}}
 internal static class MapObjectStorage {
  internal const int Kind=39;static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTTHG01");
  static int Table(byte[] rom,int table,int slot){return RomLayout.At(rom,Rom.TableBank+table)+slot*2;}
  static int Bank(byte[] rom,int slot){return ExpandedLevelSpace.Bank(rom[RomLayout.At(rom,Rom.TableBank+0x3566)+slot*4+2]);}
  internal static int Pointer(byte[] rom,int slot){return Bank(rom,slot)+Bin.U16(rom,Table(rom,0x3608,slot));}
  static int[] References(byte[] rom,int body){return Enumerable.Range(0,27).Where(s=>Bin.U16(rom,Table(rom,0x33b6,s))>0&&Pointer(rom,s)==body).Select(s=>Table(rom,0x3608,s)).ToArray();}
  static byte[] Build(byte[] body,int bank){Bin.Require(body.Length>=2&&body.Length<=65503&&Bin.U16(body,body.Length-2)==0,"Invalid native object-list size/terminator.");var payload=new byte[16+body.Length];Buffer.BlockCopy(Magic,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,body.Length);uint hash=ActorObjectTables.Hash(body,0,body.Length);for(int i=0;i<4;i++)payload[12+i]=(byte)(hash>>(8*i));Buffer.BlockCopy(body,0,payload,16,body.Length);return EngineStorage.Wrap(payload,Kind,bank);}
  internal static MapObjectAllocation Find(byte[] rom,int slot){
   if(RomLayout.SourceBuilt(rom))return null;
   int body=Pointer(rom,slot),address=body-32,bank=Bank(rom,slot)>>16;if(address<(bank<<16)||body>rom.Length-2)return null;
   // Unowned map lists may have unrelated packed media immediately before
   // them. A coincidental two-byte kind is not an ownership signature. Keep
   // either half of the specific tag as a damaged-header diagnostic, or require
   // both the standard wrapper and kind when only the wrapper identifies it.
   if(!(Bin.U16(rom,address+8)==Kind&&Bin.Matches(rom,address,Encoding.ASCII.GetBytes("DSTENG01")))&&!Bin.Matches(rom,address+16,Magic.Take(4).ToArray())&&!Bin.Matches(rom,address+20,Magic.Skip(4).ToArray()))return null;
   int length=Bin.U16(rom,address+26);Bin.Require(length>=2&&address+32+length<=Math.Min(rom.Length,(bank+1)<<16),"Owned map object list exceeds its GSU bank.");
   Bin.Require(Bin.Matches(rom,address,Build(Bin.Slice(rom,body,length),bank)),"Owned map object-list header or checksum differs.");return new MapObjectAllocation{Address=address,BodyBytes=length,Bank=bank,Pointers=References(rom,body)};
  }
  internal static List<EngineBlob> Owned(byte[] rom){var result=new List<EngineBlob>();if(RomLayout.SourceBuilt(rom))return result;foreach(int slot in Enumerable.Range(0,27)){if(Bin.U16(rom,Table(rom,0x33b6,slot))==0)continue;var item=Find(rom,slot);if(item!=null&&!result.Any(b=>b.InitialAddress==item.Address))result.Add(new EngineBlob{InitialAddress=item.Address,RequiredBank=item.Bank,Kind=Kind,Data=Bin.Slice(rom,item.Address,item.Length),Pointers=item.Pointers});}return result;}
  internal static void Reorder(byte[] image,int slot,byte[] body){
   var owner=Find(image,slot);
   Bin.Require(body.Length<=Capacity(image,slot)&&Bin.U16(body,body.Length-2)==0,"Reordered native objects exceed their list.");
   if(owner==null)Buffer.BlockCopy(body,0,image,Pointer(image,slot),body.Length);
   else{
    Bin.Require(body.Length==owner.BodyBytes,"An owned object list must keep its exact size.");
    var data=Build(body,owner.Bank);Buffer.BlockCopy(data,0,image,owner.Address,data.Length);
   }
  }
  internal static int Capacity(byte[] rom,int slot){var own=Find(rom,slot);return own==null?Bank(rom,slot)+Bin.U16(rom,Table(rom,0x363e,slot))-Pointer(rom,slot):own.BodyBytes;}
  internal static void Rebase(EngineBlob blob,byte[] target,int address){Bin.Require((address>>16)==blob.RequiredBank,"Map object lists must remain in their map data bank.");foreach(int p in blob.Pointers)Bin.W16(target,p,address+32);}
  internal static bool Needs(Rom rom){return !RomLayout.SourceBuilt(rom.Bytes)&&rom.Project.Maps.Any(m=>!m.EditGeometry&&!m.NewRoom&&(Rom.ObjectBytes(m.Things).Length>Capacity(rom.Bytes,m.Slot)||References(rom.Bytes,Pointer(rom.Bytes,m.Slot)).Length>1&&!Rom.ObjectBytes(m.Things).SequenceEqual(Rom.ObjectBytes(rom.Read(m.Slot).Things))));}
  static IEnumerable<Section> VerifiedMapTails(Rom rom,int bank){
   foreach(var map in rom.Project.Maps){if(map.EditGeometry||map.NewRoom)continue;Section a=rom.GetSection(map.Slot,"A"),b=rom.GetSection(map.Slot,"B");if((b.Start>>16)!=bank||a.Size<128||b.Size<64||rom.Far(0x32a8,map.Slot)!=a.Start||rom.Far(0x3566,map.Slot)!=b.Start)continue;
    var original=rom.Read(map.Slot);if(original.Sectors.Count!=1||original.Vertices.Count!=6||original.Walls.Count!=6||original.Things.Count!=1||original.Things[0].Type!=0||original.Vertices.Min(v=>v.X)!=-128||original.Vertices.Max(v=>v.X)!=128||original.Vertices.Min(v=>v.Y)!=-128||original.Vertices.Max(v=>v.Y)!=128)continue;
    int texture=original.Faces[0].Upper;if(original.Faces.Any(f=>!f.Solid||f.Upper!=texture))continue;var fallback=rom.MakeRoom(map.Slot,256,256);fallback.RoomTexture=texture;RoomCompiler.Layout(fallback);var json=ProjectJson.Create();fallback.Sectors=json.Deserialize<List<Sector>>(json.Serialize(original.Sectors));fallback.Things=json.Deserialize<List<Thing>>(json.Serialize(original.Things));GeometryTools.Enable(fallback,texture);var probe=(byte[])rom.Bytes.Clone();NativeBuildInfo info;try{info=NativeCompiler.Build(rom,probe,fallback);}catch(System.IO.InvalidDataException){continue;}
    if(!Bin.Slice(rom.Bytes,a.Start,info.GeometryBytes).SequenceEqual(Bin.Slice(probe,a.Start,info.GeometryBytes))||!Bin.Slice(rom.Bytes,b.Start,info.DataBytes).SequenceEqual(Bin.Slice(probe,b.Start,info.DataBytes)))continue;
    int start=b.Start+info.DataBytes,end=b.Start+b.Size;bool empty=true;for(int p=start;p<end;p++)if(rom.Bytes[p]!=255){empty=false;break;}if(empty&&start<end)yield return new Section{Start=start,Size=end-start};
   }
  }
  internal static void Write(Rom rom,byte[] target,Map map,List<Section> free){
   byte[] body=Rom.ObjectBytes(map.Things),before=Rom.ObjectBytes(rom.Read(map.Slot).Things);if(body.SequenceEqual(before))return;
   int pointer=Pointer(target,map.Slot),word=Table(target,0x3608,map.Slot);var own=Find(target,map.Slot);int aliases=References(target,pointer).Length;
   var slots=rom.Project.CampaignSlots;
   bool startAlias=aliases==2&&slots!=null&&slots.Length>0&&slots[0]==map.Slot&&!slots.Contains(0)&&
    CampaignStorage.MirrorsStart(rom.Bytes,map.Slot)&&Pointer(target,0)==pointer;
   if(own==null&&(aliases==1||startAlias)&&body.Length<=Capacity(rom.Bytes,map.Slot)){Buffer.BlockCopy(body,0,target,pointer,body.Length);return;}
   int bank=Bank(target,map.Slot)>>16,capacity=256;while(capacity<body.Length)capacity*=2;capacity=Math.Min(65503,capacity);if(own!=null&&aliases==1)capacity=Math.Max(capacity,own.BodyBytes);var padded=new byte[capacity];Buffer.BlockCopy(body,0,padded,0,body.Length);byte[] data=Build(padded,bank);int address;
   if(own!=null&&aliases==1&&own.Length>=data.Length){address=own.Address;if(own.Length>data.Length){Array.Clear(target,address+data.Length,own.Length-data.Length);free.Add(new Section{Start=address+data.Length,Size=own.Length-data.Length});}}
   else{
    foreach(var tail in VerifiedMapTails(rom,bank))if(!free.Any(s=>tail.Start<s.Start+s.Size&&s.Start<tail.Start+tail.Size)&&!EngineStorage.Owned(target).Any(b=>tail.Start<b.InitialAddress+b.Data.Length&&b.InitialAddress<tail.Start+tail.Size))free.Add(tail);
    if(!free.Any(s=>(s.Start>>16)==bank&&s.Start+s.Size<=(bank+1)*65536&&s.Size>=data.Length)){
     // The replacement supersedes an unshared old owner. Do not force the
     // packer to keep both lists alive while reserving the larger one.
     Section reclaimed=null;if(own!=null&&own.Pointers.Length==1){reclaimed=new Section{Start=own.Address,Size=own.Length};Array.Clear(target,own.Address,32);rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind&&b.InitialAddress==own.Address);own=null;}
     bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{data.Length},new[]{bank},null,reclaimed==null?null:new[]{reclaimed}),"The expanded object list cannot fit its native map bank. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}
     own=Find(target,map.Slot);
    }
    var spans=free.Where(s=>(s.Start>>16)==bank&&s.Start+s.Size<=(bank+1)*65536).ToList();int used=0;address=GraphicsAssets.Store(target,data,spans,ref used);
    if(own!=null&&own.Pointers.Length==1){Array.Clear(target,own.Address,own.Length);free.Add(new Section{Start=own.Address,Size=own.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind&&b.InitialAddress==own.Address);}
   }
   Buffer.BlockCopy(data,0,target,address,data.Length);Bin.W16(target,word,address+32);rom.EngineBlocks.RemoveAll(b=>b.Kind==Kind&&b.InitialAddress==address);rom.EngineBlocks.Add(new EngineBlob{InitialAddress=address,RequiredBank=bank,Kind=Kind,Data=data,Pointers=new[]{word}});
  }
 }
}
