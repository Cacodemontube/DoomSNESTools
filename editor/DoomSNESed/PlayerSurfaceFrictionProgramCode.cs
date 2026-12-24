using System;
using System.Collections.Generic;
namespace DoomSNESed {
 // Versioned allocation/installation is handled separately. This executable
 // producer uses the existing coasting bridge and returns through its native
 // R8 restoration stub. No link register or shared RAM is borrowed.
 public static class PlayerSurfaceFrictionProgramCode {
  public static byte[] Build(int address,int moving,int coasting,bool separate,int[] coefficients){
   byte[] legacy=PlayerCoastingCode.Build(moving,coasting,separate);
   const int body=42,tail=24;
   Bin.Require(legacy[body]==0x11&&legacy[body+1]==0x42,"Coasting producer layout changed.");
   var code=new List<byte>();for(int i=0;i<body;i++)code.Add(legacy[i]);
   int selectorAddress=address+code.Count;
   int selectorLength=PlayerSurfaceFrictionCode.Build(selectorAddress,coefficients,0).Length;
   code.AddRange(PlayerSurfaceFrictionCode.Build(selectorAddress,coefficients,selectorAddress+selectorLength));
   for(int i=0;i<tail;i++)code.Add(legacy[body+i]);
   Bin.Require(address>=0&&address+code.Count<=65536,"Surface friction program exceeds its bank.");return code.ToArray();
  }
 }
}
