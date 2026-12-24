using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 public static class EnemyMovementOwnership {
  public static int[] Verify(byte[] rom,out int payload,out int length){
   EnemyEngine.VerifyMovementBank(rom);Bin.Require(rom[EnemyEngine.MovementBankOperand]==0x5f,"Enemy movement has no relocated bank.");payload=0x1f0000+Bin.U16(rom,EnemyEngine.Enemies[0].Address+2);
   Bin.Require(payload>=0x1f0010&&payload<=0x200000-16,"Invalid movement allocation address.");int header=payload-16,kind=Bin.U16(rom,header+8);length=Bin.U16(rom,header+10);
   Bin.Require(Bin.Matches(rom,header,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(rom,header+12)==31&&Bin.U16(rom,header+14)==1&&payload+length<=0x200000,"Invalid movement allocation header.");
   int[] offsets;if(kind==EngineStorage.MovementKind){Bin.Require(length==576,"Invalid full movement size.");EnemySharedMovementFormat.Build(Bin.Slice(rom,payload,length));offsets=Enumerable.Range(0,9).Select(i=>i*64).ToArray();}
   else{Bin.Require(kind==EngineStorage.SharedMovementKind,"Unknown movement allocation kind.");offsets=EnemySharedMovementFormat.Offsets(Bin.Slice(rom,payload,length));}
   for(int i=0;i<9;i++)Bin.Require(0x1f0000+Bin.U16(rom,EnemyEngine.Enemies[i].Address+2)==payload+offsets[i],"Enemy movement pointer differs from its owned mapping.");return offsets;
  }
 }
}
