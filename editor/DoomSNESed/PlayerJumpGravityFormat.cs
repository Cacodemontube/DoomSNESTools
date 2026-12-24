using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Exact shared jump/gravity format. Disabled mode retains custom falling
 // in the same reservation; nominal enabled mode preserves legacy bytes.
 public static class PlayerJumpGravityFormat {
  public const int Size=PlayerJumpGravityCode.Size,Settings=Size-16;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTJMP02");
  static readonly byte[] LiveMagic=Encoding.ASCII.GetBytes("DSTJMP03");
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Jump payload must fit wholly in GSU bank5F.");}
  public static byte[] Build(int p,int gravity){return Build(p,gravity,true);}
  public static byte[] Build(int p,int gravity,bool enabled){
   return Build(p,gravity,enabled,false);
  }
  public static byte[] Build(int p,int gravity,bool enabled,bool liveObjects){
   Range(p);Bin.Require(gravity>=-127&&gravity<=127,"Jump gravity must be -127..127.");
   if(gravity==16&&enabled&&!liveObjects)return PlayerJumpGravityCode.Build(p);
   byte[] data;if(enabled)data=PlayerJumpGravityCode.Build(p,Math.Abs(gravity),gravity<0,liveObjects);else{data=Enumerable.Repeat((byte)1,Size).ToArray();byte[] falling=PlayerGravityCode.Build(gravity);Buffer.BlockCopy(falling,0,data,0,falling.Length);}
   Bin.Require(data.Skip(Settings).All(v=>v==1),"Jump metadata overlaps generated code.");
   Buffer.BlockCopy(liveObjects?LiveMagic:Magic,0,data,Settings,Magic.Length);Bin.W16(data,Settings+8,gravity&65535);data[Settings+10]=1;data[Settings+11]=(byte)(enabled?1:0);return data;
  }
  public static int ReadPayload(byte[] data,int p){
   Range(p);Bin.Require(data!=null&&data.Length==Size,"Invalid jump payload size.");
   bool liveObjects=Bin.Matches(data,Settings,LiveMagic),metadata=liveObjects||Bin.Matches(data,Settings,Magic);int gravity=metadata?Bin.S16(data,Settings+8):16;
   Bin.Require(gravity>=-127&&gravity<=127,"Invalid stored jump gravity.");
   Bin.Require(!metadata||data[Settings+11]<=1,"Invalid jump enable flag.");bool enabled=!metadata||data[Settings+11]!=0;
   Bin.Require(data.SequenceEqual(Build(p,gravity,enabled,liveObjects)),"Jump gravity payload differs from its exact owned format.");return gravity;
  }
  public static bool EnabledPayload(byte[] data,int p){ReadPayload(data,p);return !(Bin.Matches(data,Settings,Magic)||Bin.Matches(data,Settings,LiveMagic))||data[Settings+11]!=0;}
  public static bool LiveObjectsPayload(byte[] data,int p){ReadPayload(data,p);return Bin.Matches(data,Settings,LiveMagic);}
  public static bool Enabled(byte[] rom,int p){Range(p);return EnabledPayload(Bin.Slice(rom,p,Size),p);}
  public static int Read(byte[] rom,int p){Range(p);return ReadPayload(Bin.Slice(rom,p,Size),p);}
  public static byte[] Rebase(byte[] data,int oldAddress,int newAddress){int gravity=ReadPayload(data,oldAddress);return Build(newAddress,gravity,EnabledPayload(data,oldAddress),LiveObjectsPayload(data,oldAddress));}
 }
}
