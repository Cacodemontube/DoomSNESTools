using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Software weapon pass before native automap lines. Ownership and the
 // mode-aware clear/CPU-OAM hooks are installed separately.
 public static class AutomapWeaponDrawCode {
  public const int MainSize=384,Tile=384,NormalRow=640,FlippedRow=752,Size=864;
  public static byte[] Build(int address,int frames,int continuation=0xea60,int returnBank=0,bool mirrored=false){
   Bin.Require((returnBank==0&&continuation>=0x8000||returnBank==0x5f&&continuation>=0x10)&&continuation<=0xffff,"Weapon compositor needs a verified native continuation bank.");
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&frames>=0&&frames<0x200000,"Weapon/map compositor code must fit native bank5F and its draw lists must be in native ROM.");int frameBank=0x40+(frames>>16);
   var c=new List<byte>();var exits=new List<int>();Action<int> put=v=>c.Add((byte)v);Action<int,int> word=(op,n)=>{put(op);put(n);put(n>>8);};
   Func<int,int> branch=op=>{int at=c.Count;put(op);put(0);put(1);return at;};Action<int,int> target=(at,dest)=>{int d=dest-at-2;Bin.Require(d>=-128&&d<=127,"Weapon draw branch exceeds range.");c[at+1]=(byte)d;};
   Action exit=()=>{int at=c.Count;word(0xf8,0);put(0x98);put(1);exits.Add(at+1);};
   Action<int> bank=n=>{put(0xa8);put(n);put(0xb8);put(0x3f);put(0xdf);};
   Action<int> readWord=r=>{put(0x10+r);put(0xef);put(0xde);put(0x20+r);put(0x3d);put(0xef);};
   put(0x3d);put(0x4c);put(0xa0);put(1);put(0x3d);put(0x4e);bank(frameBank);
   put(0x3d);put(0xa0);put(0xee);word(0xf8,20);put(0xb0);put(0x3f);put(0x68);int validType=branch(0x0c);exit();target(validType,c.Count);
   word(0xf8,frames);put(0x1e);put(0x58);readWord(9);put(0x20);put(0xb9);int haveWeapon=branch(8);exit();target(haveWeapon,c.Count);
   put(0x3d);put(0xa0);put(0xef);word(0xf8,24);put(0xb0);put(0x3f);put(0x68);int validFrame=branch(0x0c);exit();target(validFrame,c.Count);
   put(0xb0);put(3);put(0x1e);put(0x59);readWord(9);
   int cell=c.Count;bank(frameBank);put(0x29);put(0x1e);readWord(10);put(0xde);put(0xef);put(0x20);put(0xb0);int haveCell=branch(8);exit();target(haveCell,c.Count);
   put(0xde);put(0x11);put(0x3f);put(0xef);put(0xde);put(0x12);put(0x3f);put(0xef);put(0xde);put(0x13);put(0xef);
   put(0x3d);put(0xa0);put(0xf0);put(0x11);put(0x51);word(0xf8,20);put(0x21);put(0x68);
   put(0x3d);put(0xa0);put(0xf1);put(0x12);put(0x52);word(0xf8,23);put(0x22);put(0x68);
   // Counter-reflect the software weapon. An 8-pixel cell starts at 216-8-x.
   if(mirrored){word(0xf0,208);put(0x11);put(0x61);word(0xf8,0x40);put(0x23);put(0x3d);put(0xc8);}
   put(0x3d);put(0xa0);put(9);word(0xf8,0xe528);put(0xb0);put(0x3f);put(0x68);int second=branch(9);
   word(0xf8,0xe549);put(0xb0);put(0x3f);put(0x68);int third=branch(9);int first=branch(5);
   target(second,c.Count);word(0xf8,72);int offsetReady=branch(5);target(third,c.Count);word(0xf8,144);target(offsetReady,c.Count);put(0x21);put(0x68);target(first,c.Count);
   // Reject an entire tile before decoding rows when none of its pixels can
   // reach this strip. Unsigned (coordinate+7)<(extent+7) also handles negatives.
   foreach(int r in new[]{1,2}){put(0xb0+r);put(0x3e);put(0x57);word(0xf8,r==1?79:151);put(0xb0);put(0x3f);put(0x68);int visible=branch(0x0c);put(0x29);put(0x3e);put(0x56);word(0xf8,address+cell);put(0x98);put(1);target(visible,c.Count);}
   put(0x20);put(0xb3);put(3);put(0x20);put(0x3e);put(0x77);for(int i=0;i<4;i++){put(0x20);put(0x50);}word(0xf8,0x880);put(0x58);
   word(0xf8,0xc0);put(0x23);put(0x78);put(0x23);put(0x4d);put(0x23);put(0x50);
   word(0xf8,0x8000);put(0xb3);put(0x78);int noYFlip=branch(9);put(0x2a);put(0x3e);put(0x5e);target(noYFlip,c.Count);
   put(0x29);put(0x1e);put(0xde);put(0xde);put(0xef);put(0x3f);put(0xdf);put(0x29);put(0x3e);put(0x56);
   word(0xf8,address+Tile);put(0x98);put(1);
   int finish=c.Count;put(0x3d);put(0x4c);put(0xa0);put(1);put(0x3d);put(0x4e);put(0xa8);put(returnBank);word(0xf0,continuation);put(0x3d);put(0x98);put(1);
   Bin.Require(c.Count<=MainSize,"Weapon draw dispatcher exceeds allocation.");while(c.Count<MainSize)put(1);var code=c.ToArray();foreach(int p in exits)Bin.W16(code,p,address+finish);
   var result=new byte[Size];Buffer.BlockCopy(code,0,result,0,MainSize);Buffer.BlockCopy(AutomapWeaponTileCode.Build(address+Tile,address+NormalRow,address+FlippedRow,address+cell),0,result,Tile,AutomapWeaponTileCode.Size);Buffer.BlockCopy(AutomapWeaponRowCode.Build(address+NormalRow,false),0,result,NormalRow,AutomapWeaponRowCode.Size);Buffer.BlockCopy(AutomapWeaponRowCode.Build(address+FlippedRow,true),0,result,FlippedRow,AutomapWeaponRowCode.Size);return result;
  }
 }
}
