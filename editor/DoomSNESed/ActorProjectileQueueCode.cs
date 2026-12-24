using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // General sparse native carrier selector foundation for added actors.
 // Same queue ABI as EnemyProjectileQueueCode; no ROMBR changes or table
 // reads. Not installed/exported until ownership and attack planning integrate.
 public static class ActorProjectileQueueCode {
  public static bool Supported(int type,int definition){return definition==0||EnemyProjectileQueueCode.Projectiles.Contains(definition)||type>=70&&type<256&&definition==ActorBarrelBlast.Definition;}
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address<0x200000,"Actor projectile helper must fit bank5F.");return new byte[]{0x3d,0xa4,0xbe,0xb8,0x34,0xd4,0xd4,0xbe,0x34,0xd4,0xd4,0xb1,0x34,0x2e,0xb0,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1,0xb4,0x3d,0xa4,0xbe,0xff,0x91,0x99,0xdb,1};}
  public static byte[] Build(int address,int[,] choices){
   Bridge(address);Bin.Require(choices!=null&&choices.GetLength(0)==256&&choices.GetLength(1)==4,"Expected256 actor rows and4native projectile carriers.");for(int type=0;type<256;type++)for(int carrier=0;carrier<4;carrier++)Bin.Require(Supported(type,choices[type,carrier]),"Choose a native actor projectile or barrel explosion.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);c.Emit(0xa1,5,0xbc,0x11,0x51,0x3d,0x10,0x41);int count=0;
   for(int type=0;type<256;type++){
    if(Enumerable.Range(0,4).All(i=>choices[type,i]==0))continue;
    if(type<128)c.Emit(0xa1,(byte)type);else c.Word(1,type);c.Emit(0xb0,0x3f,0x61);c.If(8,"species"+type);
    for(int carrier=0;carrier<4;carrier++){if(choices[type,carrier]==0)continue;count++;c.Word(1,EnemyProjectileQueueCode.Carriers[carrier]);c.Emit(0xbe,0x3f,0x61);c.If(8,"carrier"+type+"_"+carrier);c.Word(14,choices[type,carrier]);c.Jump("restore");c.Mark("carrier"+type+"_"+carrier);}
    c.Jump("restore");c.Mark("species"+type);
   }
   c.Mark("restore");c.Emit(0x11,0x44,0xe4,0xe4,0x18,0x44,0xe4,0xe4,0x10,0x44);c.Emit(0xbe,0x34,0xd4,0xd4,0xbc,0x34,0xd4,0xd4,0xb1,0x34,0xd4,0xd4,0x3e,0xa4,0xbe,0x2e,0xb8,0x24,0xb0);c.Word(0,0x9a27);c.Emit(0xa8,0,0x3d,0x98,0x28);int code=c.Bytes.Count;if((c.Bytes.Count&1)!=0)c.Emit(1);int records=c.Bytes.Count;for(int type=0;type<256;type++)for(int carrier=0;carrier<4;carrier++)if(choices[type,carrier]!=0)c.Emit((byte)type,(byte)carrier,(byte)choices[type,carrier],(byte)(choices[type,carrier]>>8));int footer=c.Bytes.Count;c.Emit(Encoding.ASCII.GetBytes("DSTAPJ01"));c.Emit(1,0,(byte)count,(byte)(count>>8),(byte)records,(byte)(records>>8),(byte)code,(byte)(code>>8));Bin.Require(address+c.Bytes.Count<=0x200000,"Actor projectile helper exceeds native bank5F.");c.Finish();return c.Bytes.ToArray();
  }
  public static int[,] Read(byte[] data,int address){Bin.Require(data!=null&&data.Length>=16,"Actor projectile helper truncated.");int footer=data.Length-16;Bin.Require(Bin.Matches(data,footer,Encoding.ASCII.GetBytes("DSTAPJ01"))&&Bin.U16(data,footer+8)==1,"Actor projectile helper version differs.");int count=Bin.U16(data,footer+10),records=Bin.U16(data,footer+12),code=Bin.U16(data,footer+14);Bin.Require(count<=1024&&records==((code+1)&~1)&&records+count*4==footer,"Actor projectile helper directory differs.");var choices=new int[256,4];int last=-1;for(int i=0;i<count;i++){int p=records+i*4,type=data[p],carrier=data[p+1],key=type*4+carrier;Bin.Require(carrier<4&&key>last&&Bin.U16(data,p+2)!=0,"Actor projectile records are invalid or duplicated.");last=key;choices[type,carrier]=Bin.U16(data,p+2);}Bin.Require(data.SequenceEqual(Build(address,choices)),"Actor projectile helper differs from exact native format.");return choices;}
 }
}
