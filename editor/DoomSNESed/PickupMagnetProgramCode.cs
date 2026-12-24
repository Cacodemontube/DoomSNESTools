using System;using System.Text;
namespace DoomSNESed {
 public sealed class PickupMagnetConfig {public int Radius,Speed,Diameter,Types;}
 // Versioned native attraction payload, including stationary contact collection.
 public static class PickupMagnetProgramCode {
  public const int Size=4608,Frame=0,Candidates=1024,Pool=1792,Promotion=1888,Move=2400,Motion=2720,Collision=3104,Floor=3168,Collection=3264,Contact=4032,Settings=4480;
  static readonly byte[] magic=Encoding.ASCII.GetBytes("DSTMAG01");
  static void Copy(byte[] into,int p,byte[] data){Buffer.BlockCopy(data,0,into,p,data.Length);}
  public static byte[] Build(int p,int radius,int speed,int diameter,int types,int version=2){Bin.Require(version==1||version==2,"Unknown attraction code version.");Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size&&radius>=0&&radius<=1024&&speed>=1&&speed<=8&&diameter>=2&&diameter<=16&&types>=0&&types<=0x3fffff,"Invalid attraction program allocation/settings.");var b=new byte[Size];for(int i=0;i<b.Length;i++)b[i]=1;
   Copy(b,Frame,PickupMagnetFrameCode.Build(p,(p+Move)&65535,radius>0&&types!=0,(p+Candidates)&65535,(p+Pool)&65535,(p+Promotion)&65535));
   Copy(b,Candidates,PickupMagnetCandidatesCode.Build(p+Candidates,radius,types));Copy(b,Pool,PickupMagnetPoolCode.Build());Copy(b,Promotion,PickupMagnetPromotionCode.Build(true));
   Copy(b,Move,PickupMagnetMoveCode.Build((p+Move)&65535,(p+Motion)&65535,(p+Collision)&65535,(p+Floor)&65535,PickupMagnetFrameCode.ReturnBridge,true,version>=2,version>=2?(p+Contact)&65535:-1).Code);
   Copy(b,Motion,PickupMagnetMotionCode.BuildTimed(radius,speed));Copy(b,Collision,PickupMagnetCollisionCode.Build(diameter));Copy(b,Floor,PickupMagnetFloorCode.Build());Copy(b,Collection,PickupMagnetCollectCode.Build(p+Collection));
   if(version>=2){for(int i=0;i<PickupMagnetContactCode.Size;i++)Bin.Require(b[Contact+i]==1,"Contact helper overlaps collection code.");Copy(b,Contact,PickupMagnetContactCode.Build((p+Contact)&65535));}
   Copy(b,Settings,magic);Bin.W16(b,Settings+8,version);Bin.W16(b,Settings+10,radius);Bin.W16(b,Settings+12,speed);Bin.W16(b,Settings+14,diameter);Bin.W16(b,Settings+16,types);Bin.W16(b,Settings+18,types>>16);Bin.W16(b,Settings+20,p&65535);return b;
  }
  public static PickupMagnetConfig Read(byte[] b,int p){Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size&&b!=null&&p<=b.Length-Size,"Attraction payload outside bank5e.");return ReadAt(b,p,p);}
  static PickupMagnetConfig ReadAt(byte[] b,int offset,int p){Bin.Require(Bin.Matches(b,offset+Settings,magic)&&(Bin.U16(b,offset+Settings+8)==1||Bin.U16(b,offset+Settings+8)==2),"Unknown attraction payload version.");var v=new PickupMagnetConfig{Radius=Bin.U16(b,offset+Settings+10),Speed=Bin.U16(b,offset+Settings+12),Diameter=Bin.U16(b,offset+Settings+14),Types=Bin.U16(b,offset+Settings+16)|(Bin.U16(b,offset+Settings+18)<<16)};Bin.Require(Bin.Matches(b,offset,Build(p,v.Radius,v.Speed,v.Diameter,v.Types,Bin.U16(b,offset+Settings+8))),"Attraction code/settings differ from the verified program.");return v;}
  public static byte[] Rebase(byte[] payload,int p){Bin.Require(payload!=null&&payload.Length==Size,"Attraction payload size differs.");int old=0x1e0000+Bin.U16(payload,Settings+20);var v=ReadAt(payload,0,old);return Build(p,v.Radius,v.Speed,v.Diameter,v.Types);}
 }
}
