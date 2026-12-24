using System;
namespace DoomSNESed {
 // Projection table foundation only. The 108 native entries sample every
 // second physical pixel; a high-detail consumer must relocate a 216-entry table.
 public static class RendererScreenAngles {
  public const int RetailOffset=0x1dd474,RetailBank=0x5d,RetailPC=0xd474;
  static readonly byte[] native=Convert.FromBase64String("ACCeHzsf1h5vHgYemx0uHb8cThzbG2Yb7hp1GvkZfBn7GHkY9RduF+UWWRbLFTsVqRQUFH0T5BJIEqoRChFnEMMPHA9zDsgNGw1tDLwLCgtVCqAJ6AgwCHUHugb+BUAFggTDAwMDQgKCAcEAAAA+/33+vf38/Dz8ffu/+gH6RfmK+M/3F/df9qr19fRD9JLz5PI38ozx4/A88Jjv9e5V7rftG+2C7OvrVuvE6jTqpuka6ZHoCuiG5wTng+YG5orlEeWZ5CTkseNA49HiZOL54ZDhKeHE4GHg");
  public static byte[] Build(bool high){
   int count=high?216:108;var bytes=new byte[count*2];
   for(int x=0;x<count;x++){int physical=high?x:x*2;int angle=(int)Math.Floor(Math.Atan((108-physical)/108.0)*65536/(2*Math.PI));Bin.W16(bytes,x*2,angle&65535);}
   return bytes;
  }
  // Exact positive half, including the center. For x>108 the stored integer
  // at 216-x is complemented: floor(-a)=-floor(a)-1 for these noninteger angles.
  internal static byte[] BuildMirrored(bool reuseEven=false){
   var full=Build(true);var half=Bin.Slice(full,0,218);
   for(int x=109;x<216;x++)Bin.Require(Bin.U16(full,x*2)==(Bin.U16(half,(216-x)*2)^65535),"Screen angle symmetry is not exact.");
   if(!reuseEven)return half;var odd=new byte[108];for(int x=1;x<108;x+=2)Bin.W16(odd,x-1,Bin.U16(half,x*2));return odd;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(native.Length==216&&Bin.Matches(rom,RetailOffset,native)&&Bin.Matches(native,0,Build(false)),"Unmapped screen-angle projection table.");}
 }
}

