using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class ActorMovementLayout {
  internal int Address,Owner;internal byte[][] Tables;
  internal int Length {get{return 48+64*Tables.Length;}}
 }
 internal static class ActorMovementAllocation {
  internal static ActorMovementLayout Find(byte[] rom) {
   var actors=ActorModule.Find(rom);if(actors==null||actors.Actors.Length==0||rom[EnemyEngine.MovementBankOperand]!=0x5f)return null;
   int address=0x1f0000+Bin.U16(actors.Actors[0].Program.Bytes,2)-48;
   if(address<0x1f0000||address>0x200000-48)return null;
   if(Bin.U16(rom,address+8)!=ActorMovementFormat.Kind&&!Bin.Matches(rom,address+16,System.Text.Encoding.ASCII.GetBytes("DSTMOV01")))return null;
   int length=48+64*actors.Actors.Length;Bin.Require(address<=0x200000-length,"Actor movement vectors cross bank5F.");
   byte[][] tables=ActorMovementFormat.Read(Bin.Slice(rom,address,length),actors.Address,actors.Actors.Length);
   for(int i=0;i<tables.Length;i++)Bin.Require(Bin.U16(actors.Actors[i].Program.Bytes,2)==((address+48+i*64)&65535),"Actor movement pointer differs from its owned vector.");
   return new ActorMovementLayout{Address=address,Owner=actors.Address,Tables=tables};
  }
  internal static byte[][] Capture(byte[] rom) {
   var actors=ActorModule.Find(rom);Bin.Require(actors!=null,"No added actors to capture.");EnemyEngine.VerifyMovementBank(rom);
   var owned=Find(rom);if(owned!=null)return owned.Tables;
   int start=0,length=0;int[] offsets=null;
   if(rom[EnemyEngine.MovementBankOperand]==0x5f)offsets=EnemyMovementOwnership.Verify(rom,out start,out length);
   return actors.Actors.Select(a=>{
    int pointer=Bin.U16(a.Program.Bytes,2),address=EnemyEngine.MovementTable(rom,pointer);
    // Unknown bank5F bytes must never be treated as valid movement vectors.
    if(offsets!=null)Bin.Require(offsets.Any(o=>start+o==address),"Added actor movement does not point to an owned source profile.");
    else Bin.Require(new[]{0x9b8f,0x9bcf,0x9c0f,0x9c4f}.Contains(pointer),"Unknown native actor movement profile.");
    var table=Bin.Slice(rom,address,64);
    Bin.Require(table.Take(32).SequenceEqual(EnemyEngine.Velocities(table[0]))&&table.Skip(32).SequenceEqual(EnemyEngine.Velocities(table[32])),"Added actor movement vectors differ from the native format.");return table;
   }).ToArray();
  }
  internal static void Point(byte[] target,ActorObjectTableLayout actors,int address) {
   for(int i=0;i<actors.Actors.Length;i++)Bin.W16(target,actors.Actors[i].Program.Address+2,address+48+i*64);
   uint hash=ActorObjectTables.Hash(target,actors.Address+48,actors.Length-48);
   for(int i=0;i<4;i++)target[actors.Address+40+i]=(byte)(hash>>(8*i));
  }
  internal static EngineBlob Blob(byte[] rom,ActorMovementLayout layout) {
   var actors=ActorModule.Find(rom);return new EngineBlob{InitialAddress=layout.Address,RequiredBank=31,Kind=ActorMovementFormat.Kind,Data=Bin.Slice(rom,layout.Address,layout.Length),Pointers=actors.Actors.Select(a=>a.Program.Address+2).ToArray()};
  }
  internal static void PointData(byte[] actorData,int address) {
   int count=Bin.U16(actorData,24)>=3?Bin.U16(actorData,44):Bin.U16(actorData,26)-70,directory=16+Bin.U16(actorData,38);
   for(int i=0;i<count;i++)Bin.W16(actorData,16+Bin.U16(actorData,directory+i*16+4)+2,address+48+i*64);
   uint hash=ActorObjectTables.Hash(actorData,48,actorData.Length-48);for(int i=0;i<4;i++)actorData[40+i]=(byte)(hash>>(8*i));
  }
  internal static void Apply(Rom rom,byte[] target,List<Section> free) {
   var source=ActorModule.Find(rom.Bytes);if(source==null||source.Actors.Length==0||target[EnemyEngine.MovementBankOperand]!=0x5f)return;
   var tables=Capture(rom.Bytes);var actors=ActorModule.Find(target);Bin.Require(actors!=null&&actors.Count==source.Count,"Actor movement owner changed during engine edits.");
   var prior=Find(rom.Bytes);if(prior!=null)return; // Existing independent vectors stay owned and unchanged.
   byte[] data=ActorMovementFormat.Build(actors.Address,tables);
   EngineStorage.Allocate(rom,target,free,Bin.Slice(data,16,data.Length-16),ActorMovementFormat.Kind,31,actors.Actors.Select(a=>a.Program.Address+2).ToArray());
   var blob=rom.EngineBlocks.Last(b=>b.Kind==ActorMovementFormat.Kind);
   Point(target,actors,blob.InitialAddress<0x200000?blob.InitialAddress:0x1f0000);
  }
  internal static void RetargetOwner(byte[] target,ActorMovementLayout previous,int owner) {
   if(previous==null)return;byte[] data=ActorMovementFormat.Build(owner,previous.Tables);
   Bin.Require(owner+ActorModule.Find(target).Length<=previous.Address||previous.Address+data.Length<=owner,"Actor module overlaps its movement allocation.");
   Buffer.BlockCopy(data,0,target,previous.Address,data.Length);Bin.Require(Find(target)!=null,"Retargeted actor movement owner differs.");
  }
  // Explicit reserved-space API while shared allocator integration is developed.
  internal static byte[] InstallPrivate(byte[] target,int address,byte[][] tables,IEnumerable<Section> free) {
   var actors=ActorModule.Find(target);Bin.Require(actors!=null&&tables!=null&&tables.Length==actors.Actors.Length,"Actor movement table count differs.");
   EnemyEngine.VerifyMovementBank(target);Bin.Require(target[EnemyEngine.MovementBankOperand]==0x5f,"Relocated actor movement needs bank5F selected by the native movement allocator.");
   byte[] data=ActorMovementFormat.Build(actors.Address,tables);
   Bin.Require(address>=0x1f0000&&address<=0x200000-data.Length&&free!=null&&free.Any(s=>s.Start<=address&&s.Start+s.Size>=address+data.Length),"Actor movement destination lacks an explicit bank5F reservation.");
   Bin.Require(address+data.Length<=actors.Address||actors.Address+actors.Length<=address,"Actor movement overlaps its actor module.");
   var old=Find(target);Bin.Require(old==null||old.Address==address||address+data.Length<=old.Address||old.Address+old.Length<=address,"Actor movement partially overlaps its old allocation.");
   var result=(byte[])target.Clone();if(old!=null&&old.Address!=address)Array.Clear(result,old.Address,old.Length);
   Buffer.BlockCopy(data,0,result,address,data.Length);Point(result,actors,address);Bin.Require(Find(result)!=null,"Actor movement link could not be verified.");return result;
  }
 }
}
