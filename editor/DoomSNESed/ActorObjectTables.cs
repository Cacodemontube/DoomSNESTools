using System;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Owned table layer for additional actors. Creation UI remains separate.
 // Callers must reserve the destination through the native bank allocator.
 public sealed class ActorObjectTableLayout {
  public int Address,Count,Length,Objects,Offsets,Movable,Version,ActorCount;
  public AdditionalActorDefinition[] Actors;public AdditionalPickupDefinition[] Pickups;
 }
 public static class ActorObjectTables {
  public const int Kind=36,NativeCount=70,FirstAdditional=70,Header=48;
  public const int NativeObjects=0x1bfe9a,NativeOffsets=0x1f3bb9,NativeMovable=0x1f3c45;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTOBJ01");
  static readonly int[] Banks={0x128c,0x18d6,0x1fce,0x23c8,0x2c79,0x469e,0x5396,0x5d13,0x5d28,0x5e28};
  static readonly int[] Words={0x1297,0x18e1,0x1fd9,0x23bd,0x2c82,0x46a9,0x53d0,0x5d43,0x5e44};
  static readonly int[] Fields={0,0,2,2,0,1,1,3,3},Registers={1,1,1,6,1,1,1,1,0};
  static readonly int[] Cpu={0x1f3a7e,0x1f3a83,0x1f3a8c,0x1f3b56};
  internal static int[] ReferenceBytes(){return Banks.Select(p=>p+1).Concat(Words.SelectMany(p=>new[]{p+1,p+2})).Concat(Cpu.SelectMany(p=>new[]{p,p+1,p+2})).ToArray();}
  internal static uint Hash(byte[] bytes,int p,int length){uint value=2166136261;for(int i=p;i<p+length;i++)value=unchecked((value^bytes[i])*16777619);return value;}
  static ActorObjectTableLayout DefinitionLayout(byte[] rom){
   Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom)&&rom[Cpu[2]-1]==0xbf,"Unsupported object-definition lookup.");
   // Other exact owned engine helpers can replace individual native GSU
   // consumers. An unchanged CPU base does not require those sites to remain
   // unpatched; moved tables, however, require full module ownership validation.
   return GraphicsAssets.Address(rom,Cpu[2])==NativeObjects?null:Read(rom);
  }
  public static int DefinitionBase(byte[] rom){var layout=DefinitionLayout(rom);return layout==null?NativeObjects:layout.Objects;}
  internal static byte[] NormalizeRendererConsumers(byte[] rom){
   // Strict template verification uses the retail operands. Accept only a
   // complete, already verified actor module before normalizing these four
   // known renderer operands in a temporary copy; never return it as a ROM.
   if(ActorModule.Find(rom)==null)return rom;var copy=(byte[])rom.Clone();foreach(int p in new[]{0x469e,0x5396})copy[p+1]=GraphicsAssets.CpuBank(NativeObjects);foreach(int p in new[]{0x46a9,0x53d0})Bin.W16(copy,p+1,NativeObjects+1);return copy;
  }
  public static int DefinitionAddress(byte[] rom,int type){var layout=DefinitionLayout(rom);Bin.Require(type>=0&&type<(layout==null?NativeCount:layout.Count),"Object definition is not present in this ROM.");return (layout==null?NativeObjects:layout.Objects)+type*5;}
  // Keep the original 70 definitions as a verified compatibility mirror for
  // native-only helpers (notably promoted pickup collection). Additional
  // definitions have no legacy mirror. The returned ROM is an isolated copy.
  public static byte[] UpdateDefinition(byte[] source,int type,byte[] definition){
   var layout=DefinitionLayout(source);Bin.Require(type>=0&&type<(layout==null?NativeCount:layout.Count)&&definition!=null&&definition.Length==5,"Specify an existing five-byte object definition.");
   var target=(byte[])source.Clone();int address=(layout==null?NativeObjects:layout.Objects)+type*5;Buffer.BlockCopy(definition,0,target,address,5);if(type<NativeCount)Buffer.BlockCopy(definition,0,target,NativeObjects+type*5,5);
   if(layout!=null){uint hash=Hash(target,layout.Address+Header,layout.Length-Header);for(int i=0;i<4;i++)target[layout.Address+40+i]=(byte)(hash>>(i*8));}DefinitionLayout(target);return target;
  }
  static void RequireRange(byte[] rom,int address,int length){Bin.Require(rom!=null&&address>=0&&length>0&&address+length<=Math.Min(rom.Length,0x200000)&&(address&65535)+length<=65536,"Actor table exceeds the native ROM bank.");}
  static void VerifyReferences(byte[] rom,int objects,int offsets,int movable){
   foreach(int p in Banks)Bin.Require(Bin.Matches(rom,p,new[]{(byte)0xa0,GraphicsAssets.CpuBank(objects),(byte)0x3f,(byte)0xdf}),"Object-definition bank instruction differs at"+p.ToString("X"));
   for(int i=0;i<Words.Length;i++){if(Words[i]==0x5e44&&!(rom[Words[i]]==0xf0&&Bin.U16(rom,Words[i]+1)==((objects+3)&65535))){ActorCrouchLink.VerifyActive(rom,objects);continue;}Bin.Require(rom[Words[i]]==0xf0+Registers[i]&&Bin.U16(rom,Words[i]+1)==((objects+Fields[i])&65535),"Object-definition field instruction differs at"+Words[i].ToString("X"));}
   int[] expected={offsets,objects+3,objects,movable};for(int i=0;i<Cpu.Length;i++)Bin.Require(rom[Cpu[i]-1]==0xbf&&GraphicsAssets.Address(rom,Cpu[i])==expected[i],"CPU object table instruction differs at"+Cpu[i].ToString("X"));
  }
  static void VerifyOriginalVectors(byte[] rom,int offsets,int movable){for(int i=0;i<NativeCount;i++)Bin.Require(Bin.U16(rom,offsets+i*2)==i*5,"Original object offset vector differs.");for(int i=0;i<15;i++){int expected=i<4?0xda3f:i<6?0:0xda45+(i-6)*25;Bin.Require(Bin.U16(rom,movable+i*2)==expected,"Original movable-object vector differs.");}}
  public static ActorObjectTableLayout Read(byte[] rom){
   Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom),"Additional actor tables require the supported retail engine layout.");int objects=GraphicsAssets.Address(rom,Cpu[2]);
   if(objects==NativeObjects){VerifyReferences(rom,NativeObjects,NativeOffsets,NativeMovable);VerifyOriginalVectors(rom,NativeOffsets,NativeMovable);return null;}
   int address=objects-Header;RequireRange(rom,address,Header);int version=Bin.U16(rom,address+24);Bin.Require(address>>16==31&&Bin.Matches(rom,address+16,Magic)&&(version==1||version==2||version==3),"Unrecognized relocated actor tables.");int count=Bin.U16(rom,address+26),length=Bin.U16(rom,address+34);Bin.Require(count>NativeCount&&count<=256&&(version==1?length==32+count*9:length>=32+count*9+(count-NativeCount)*16),"Actor table count/length is invalid.");RequireRange(rom,address,length+16);
   int offset=32+count*5,movableOffset=offset+count*2;Bin.Require(Bin.U16(rom,address+28)==32&&Bin.U16(rom,address+30)==offset&&Bin.U16(rom,address+32)==movableOffset,"Actor table sections overlap or differ.");
   byte[] payload=Bin.Slice(rom,address+16,length);Bin.Require(Bin.Matches(rom,address,EngineStorage.Wrap(payload,Kind,31))&&(version==3?Bin.U16(payload,28)+Bin.U16(payload,30)==count-NativeCount&&Bin.U16(payload,30)>=1&&Bin.U16(payload,30)<=2:payload.Skip(28).Take(4).All(v=>v==0))&&(version==1?payload.Skip(20).Take(4).All(v=>v==0):Bin.U16(payload,20)==16&&Bin.U16(payload,22)==32+count*9),"Actor table ownership header differs.");uint hash=Hash(payload,32,length-32),stored=(uint)(payload[24]|payload[25]<<8|payload[26]<<16|payload[27]<<24);Bin.Require(hash==stored,"Actor table payload checksum differs.");
   var result=new ActorObjectTableLayout{Address=address,Count=count,Length=length+16,Objects=objects,Offsets=address+16+offset,Movable=address+16+movableOffset,Version=version,ActorCount=version==3?Bin.U16(payload,28):count-NativeCount};VerifyReferences(rom,result.Objects,result.Offsets,result.Movable);VerifyOriginalVectors(rom,result.Offsets,result.Movable);
   for(int i=NativeCount;i<count;i++){Bin.Require(Bin.U16(rom,result.Offsets+i*2)==i*5,"Additional object offset vector differs.");int spec=Bin.U16(rom,result.Movable+i*2);Bin.Require(version==3&&i>=NativeCount+result.ActorCount?spec==0:spec>=512&&spec+25<=65536,"Additional actor/static data pointer differs.");}for(int i=15;i<NativeCount;i++)Bin.Require(Bin.U16(rom,result.Movable+i*2)==0,"Static object unexpectedly has new movable data.");if(version>=2){Bin.Require(Bin.Slice(rom,result.Objects,NativeCount*5).SequenceEqual(Bin.Slice(rom,NativeObjects,NativeCount*5)),"Original object definitions differ from their compatibility mirror.");result.Actors=ActorModule.ReadPayload(rom,result);}return result;
  }
  public static byte[] Build(byte[] source,int address,byte[][] additions,int[] movablePointers){
   var existing=Read(source);Bin.Require(additions!=null&&movablePointers!=null&&additions.Length==movablePointers.Length&&additions.Length>0&&additions.Length<=256-NativeCount&&additions.All(d=>d!=null&&d.Length==5),"Specify1..186 additional five-byte object definitions and movable data pointers.");
   int count=NativeCount+additions.Length,length=32+count*9;RequireRange(source,address,length+16);Bin.Require(address>>16==31,"Additional actor tables must remain in bank5F.");var payload=new byte[length];Buffer.BlockCopy(Magic,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,count);Bin.W16(payload,12,32);int offsets=32+count*5,movable=offsets+count*2;Bin.W16(payload,14,offsets);Bin.W16(payload,16,movable);Bin.W16(payload,18,length);
   Buffer.BlockCopy(source,existing==null?NativeObjects:existing.Objects,payload,32,NativeCount*5);for(int i=0;i<additions.Length;i++){Buffer.BlockCopy(additions[i],0,payload,32+(NativeCount+i)*5,5);int pointer=movablePointers[i];Bin.Require(pointer>=512&&pointer+25<=65536,"Actor data pointer exceeds bank5F.");Bin.W16(payload,movable+(NativeCount+i)*2,pointer);}
   for(int i=0;i<count;i++)Bin.W16(payload,offsets+i*2,i*5);Buffer.BlockCopy(source,existing==null?NativeMovable:existing.Movable,payload,movable,30);uint hash=Hash(payload,32,length-32);for(int i=0;i<4;i++)payload[24+i]=(byte)(hash>>(i*8));return EngineStorage.Wrap(payload,Kind,31);
  }
  static void Long(byte[] rom,int p,int value){Bin.W16(rom,p,value);rom[p+2]=GraphicsAssets.CpuBank(value);}
  internal static void RestoreNative(byte[] target){
   var crouches=ActorCrouchLink.Reservations(target,ActorCrouchLink.ObjectBase(target));bool borrowed=crouches.Any(c=>c.Active);
   foreach(int p in Banks)target[p+1]=GraphicsAssets.CpuBank(NativeObjects);
   for(int i=0;i<Words.Length;i++)if(!borrowed||Words[i]!=0x5e44)Bin.W16(target,Words[i]+1,NativeObjects+Fields[i]);
   int[] values={NativeOffsets,NativeObjects+3,NativeObjects,NativeMovable};for(int i=0;i<Cpu.Length;i++)Long(target,Cpu[i],values[i]);ActorCrouchLink.Retarget(target,crouches,NativeObjects);
  }
  internal static void Point(byte[] target,int address){int count=Bin.U16(target,address+26),objects=address+Header,offsets=objects+count*5,movable=offsets+count*2;var crouches=ActorCrouchLink.Reservations(target,ActorCrouchLink.ObjectBase(target));bool borrowed=crouches.Any(c=>c.Active);foreach(int p in Banks)target[p+1]=GraphicsAssets.CpuBank(objects);for(int i=0;i<Words.Length;i++)if(!borrowed||Words[i]!=0x5e44)Bin.W16(target,Words[i]+1,objects+Fields[i]);Long(target,Cpu[0],offsets);Long(target,Cpu[1],objects+3);Long(target,Cpu[2],objects);Long(target,Cpu[3],movable);ActorCrouchLink.Retarget(target,crouches,objects);}
  public static byte[] InstallPrivate(byte[] source,int address,byte[][] additions,int[] movablePointers,IEnumerable<Section> free){byte[] data=Build(source,address,additions,movablePointers);Bin.Require(free!=null&&free.Any(s=>s.Start<=address&&address+data.Length<=s.Start+s.Size),"Actor table destination is not in an explicitly reserved free extent.");var target=(byte[])source.Clone();Buffer.BlockCopy(data,0,target,address,data.Length);Point(target,address);Read(target);return target;}
  public static byte[] MovePrivate(byte[] source,int address,IEnumerable<Section> free){var old=Read(source);Bin.Require(old!=null,"No actor table allocation to relocate.");if(old.Version>=2)return ActorModule.MovePrivate(source,address,free);var additions=Enumerable.Range(NativeCount,old.Count-NativeCount).Select(i=>Bin.Slice(source,old.Objects+i*5,5)).ToArray();int[] pointers=Enumerable.Range(NativeCount,old.Count-NativeCount).Select(i=>Bin.U16(source,old.Movable+i*2)).ToArray();byte[] target=InstallPrivate(source,address,additions,pointers,free);if(address!=old.Address){Bin.Require(address+old.Length<=old.Address||old.Address+old.Length<=address,"Actor table relocation overlaps its old allocation.");Array.Clear(target,old.Address,old.Length);}Read(target);return target;}
 }
}
