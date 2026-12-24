using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Keep only the final copy of each WRAM helper and pack around the fixed
 // legacy entry stub. WRAM addresses and the executed helpers are unchanged.
 public static class NativeLookCompactBootstrapCode {
  public const int Entry=NativeLookBootstrapCode.Entry,Bootstrap=1536,Size=1888,HighBootstrap=1600,HighSize=1952;
  public static MouseBootstrapCode.Part[] Parts(byte[] rom,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions=null){return PartsWithContext(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions,false);}
  public static MouseBootstrapCode.Part[] PartsWithContext(byte[] rom,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions,bool highContext){
   var source=NativeLookBootstrapCode.PartsWithContext(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions,highContext);var parts=new List<MouseBootstrapCode.Part>();var gaps=new[]{new Section{Start=0,Size=Entry},new Section{Start=Entry+4,Size=(highContext?HighBootstrap:Bootstrap)-Entry-4}};
   var final=source.Where((p,i)=>!source.Skip(i+1).Any(q=>q.Wram==p.Wram)).OrderByDescending(p=>p.Bytes.Length).ThenBy(p=>p.Wram);
   foreach(var part in final){int length=(part.Bytes.Length+1)&~1;var gap=gaps.FirstOrDefault(g=>g.Size>=length);Bin.Require(gap!=null,"Compact look helpers overlap their ROM bootstrap.");Bin.Require(!parts.Any(p=>p.Wram+p.Bytes.Length>part.Wram&&part.Wram+part.Bytes.Length>p.Wram),"Compact look WRAM helpers overlap.");parts.Add(new MouseBootstrapCode.Part{Wram=part.Wram,Offset=gap.Start,Bytes=part.Bytes});gap.Start+=length;gap.Size-=length;}
   return parts.ToArray();
  }
  public static byte[] BuildWithContext(byte[] rom,int payload,int previous,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions,bool highContext){return NativeLookBootstrapCode.BuildParts(rom,payload,previous,mapped,hud,PartsWithContext(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions,highContext),highContext?HighBootstrap:Bootstrap,highContext?HighSize:Size);}
  public static byte[] Build(byte[] rom,int payload,int previous,bool mapped,bool hud,bool mouseEnabled,bool mouseLook,bool runLook,bool invert,int[] actions=null){return NativeLookBootstrapCode.BuildParts(rom,payload,previous,mapped,hud,Parts(rom,mapped,hud,mouseEnabled,mouseLook,runLook,invert,actions),Bootstrap,Size);}
 }
}
