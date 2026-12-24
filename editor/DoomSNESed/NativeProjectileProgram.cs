using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Independent Reality Engine MObj data and scripts. These are data interpreted
 // by the original bank-0 state/animation code, not copied executable routines.
 // The object type deliberately inherits a native collision class; Doom itself
 // shares one class between its Baron fireball and BFG definitions.
 public sealed class NativeProjectileFrame {
  public int Sprite,Ticks;
  public NativeProjectileFrame(){}
  public NativeProjectileFrame(int sprite,int ticks){Sprite=sprite;Ticks=ticks;}
 }
 public sealed class NativeProjectileProgram {
  public int Address,Template,Damage,Flags,CollisionType,DeathAction;
  public NativeProjectileFrame[] Flight,Impact;
  // Native distance programs, zero, or FE00-based direct sound selectors.
  // Direct selectors require the owned ActorSoundCode dispatcher at export.
  public int LaunchSound,ImpactSound;
  public int PlayerKnockback,PlayerStunTicks;
  public const int ResponseBytes=14;
  internal static readonly byte[] ResponseTag=System.Text.Encoding.ASCII.GetBytes("DSTPFX01");
  public bool HasPlayerResponse{get{return PlayerKnockback!=0||PlayerStunTicks!=0;}}
  public byte[] Bytes;public int[] Relocations;
  static int Local(byte[] rom,int field){return 0x1f0000+Bin.U16(rom,field);}
  static NativeProjectileFrame[] Frames(byte[] rom,int start,bool flight,out int action,int end=0x200000,int pointerDelta=0){
   var result=new List<NativeProjectileFrame>();int p=start;action=0;
   for(int guard=0;guard<=64;guard++){
    Bin.Require(p>=start&&p<Math.Min(end,rom.Length),"Projectile animation exceeds its native allocation.");int op=rom[p++];
    if(op==0x80){Bin.Require(p+2<=end&&flight&&Local(rom,p)==start+pointerDelta&&result.Count>0,"Projectile flight loop differs.");return result.ToArray();}
    if(op==0x81){Bin.Require(p+4<=end&&!flight&&action==0,"Projectile impact callback differs.");action=Bin.U16(rom,p);p+=2;Bin.Require(action==0x90fd||action==0x90ca,"Unmapped projectile impact callback.");int ticks=rom[p++],sprite=rom[p++];Bin.Require(ticks>0&&ticks<128,"Invalid terminal projectile frame.");result.Add(new NativeProjectileFrame(sprite,ticks));return result.ToArray();}
    Bin.Require(op>0&&op<128&&p<end&&result.Count<64,"Unmapped projectile animation command.");result.Add(new NativeProjectileFrame(rom[p++],op));
   }throw new System.IO.InvalidDataException("Projectile animation exceeds64 frames.");
  }
  public static NativeProjectileProgram Clone(byte[] source,WeaponProjectile template,int address){
   ProjectileEngine.Verify(source,template);int p=0x1f0000+(int)template,flight=Local(source,p+6),move=Local(source,p+4),death=Local(source,p+9),action;
   Bin.Require(Bin.U16(source,move)==0x8fc9&&Bin.U16(source,move+2)==0x8f61&&Local(source,move+4)==move&&Bin.U16(source,death)==0x8fbe&&Bin.U16(source,death+4)==0x8f08,"Projectile native state interpreter mapping differs.");
   var program=new NativeProjectileProgram{Template=(int)template,Damage=Bin.U16(source,p+13),Flags=source[p+25],CollisionType=source[p+26],LaunchSound=Bin.U16(source,p+15),ImpactSound=Bin.U16(source,p+23)};
   program.Flight=Frames(source,flight,true,out action);program.Impact=Frames(source,Local(source,death+2),false,out action);program.DeathAction=action;
   return program.Relocate(address,SpriteCount(source),ActorSoundContext.Declared(source));
  }
  static int SpriteCount(byte[] rom){var catalog=SpriteCatalogHooks.FindDirectory(rom);return catalog==null?232:catalog.Count;}
  public static NativeProjectileProgram Read(byte[] rom,int address,int length,int template,int spriteCount=232,int soundCount=107){
   return ReadOwned(rom,address,length,address,template,spriteCount,soundCount);
  }
  internal static NativeProjectileProgram ReadOwned(byte[] bytes,int offset,int length,int address,int template,int spriteCount=232,int soundCount=107){
   Bin.Require(bytes!=null&&offset>=0&&length>=40&&offset<=bytes.Length-length&&address>=0x1f0000&&address<=0x200000-length,"Projectile program exceeds its declared allocation.");
   int delta=address-offset,end=offset+length,flight=Local(bytes,offset+6)-delta,death=Local(bytes,offset+9)-delta,action;
   Bin.Require(flight>=offset+27&&flight<end&&death>=offset+27&&death<=end-6,"Projectile script pointer escapes ownership.");
   int impact=Local(bytes,death+2)-delta;Bin.Require(impact>=offset+27&&impact<end,"Projectile impact animation escapes ownership.");
   var value=new NativeProjectileProgram{Template=template,Damage=Bin.U16(bytes,offset+13),Flags=bytes[offset+25],CollisionType=bytes[offset+26],LaunchSound=Bin.U16(bytes,offset+15),ImpactSound=Bin.U16(bytes,offset+23)};
   value.Flight=Frames(bytes,flight,true,out action,end,delta);value.Impact=Frames(bytes,impact,false,out action,end,delta);value.DeathAction=action;
   if(Bin.U16(bytes,offset+2)!=0){int response=Local(bytes,offset+2)-delta;Bin.Require(response==end-ResponseBytes&&response>=offset+27&&Bin.Matches(bytes,response,ResponseTag)&&Bin.U16(bytes,response+12)==1,"Projectile response metadata escapes ownership or has an unknown format.");value.PlayerKnockback=Bin.U16(bytes,response+8);value.PlayerStunTicks=Bin.U16(bytes,response+10);}
   var canonical=value.Relocate(address,spriteCount,soundCount);Bin.Require(canonical.Bytes.Length==length&&Bin.Matches(bytes,offset,canonical.Bytes),"Projectile program differs from its owned format.");return canonical;
  }
  public NativeProjectileProgram Relocate(int address,int spriteCount=232,int soundCount=107){
   Bin.Require(Enum.IsDefined(typeof(WeaponProjectile),Template)&&spriteCount>=232&&spriteCount<=256&&soundCount>=107&&soundCount<=120,"Invalid projectile source context.");
   Bin.Require(Flight!=null&&Impact!=null&&Flight.Length>0&&Flight.Length<=64&&Impact.Length>0&&Impact.Length<=64,"Specify1..64 projectile frames per animation.");
   Bin.Require(Flight.Concat(Impact).All(f=>f!=null&&f.Sprite>=0&&f.Sprite<spriteCount&&f.Ticks>0&&f.Ticks<128),"Projectile frame exceeds the sprite catalog or native tick range.");
   int index=(Template-(int)WeaponProjectile.ImpFireball)/27;int[] types={0x40,0x41,0x42,0x43,0x42,0x44};
   Bin.Require(CollisionType==types[index]&&(Flags==0xc0||Flags==0xc1)&&(DeathAction==0x90fd||DeathAction==0x90ca),"Projectile collision class, movement flags or impact callback is unmapped.");
   int mask=Damage&255;Bin.Require(Damage>=0&&Damage<=32767&&(mask&(mask+1))==0,"Invalid native projectile damage word.");
   Bin.Require(PlayerKnockback>=0&&PlayerKnockback<=127&&PlayerStunTicks>=0&&PlayerStunTicks<=18000,"Projectile response needs strength0..127 and stun0..300seconds.");
   foreach(var sound in new[]{LaunchSound,ImpactSound})Bin.Require(sound==0||sound==(int)ActorVoice.None||EnemySounds.IsProgram(sound)||ActorSounds.Direct(sound,soundCount),"Projectile sound is outside the available sound catalog.");
   int move=27,flight=move+6,death=flight+Flight.Length*2+3,impact=death+6,response=impact+Impact.Length*2+3,length=response+(HasPlayerResponse?ResponseBytes:0);
   Bin.Require(address>=0x1f0000&&address<=0x200000-length,"Projectile program exceeds bank5F.");
   byte[] bytes=new byte[length];var links=new List<int>();Action<int,int> pointer=(at,offset)=>{Bin.W16(bytes,at,address+offset);links.Add(at);};
   pointer(4,move);pointer(6,flight);pointer(9,death);Bin.W16(bytes,13,Damage);bytes[25]=(byte)Flags;bytes[26]=(byte)CollisionType;
   // Word2 is the enemy movement-table pointer, unused by this projectile's
   // fixed-velocity state callbacks. Only nondefault responses add a trailer.
   if(HasPlayerResponse){pointer(2,response);Buffer.BlockCopy(ResponseTag,0,bytes,response,ResponseTag.Length);Bin.W16(bytes,response+8,PlayerKnockback);Bin.W16(bytes,response+10,PlayerStunTicks);Bin.W16(bytes,response+12,1);}
   Bin.W16(bytes,move,0x8fc9);Bin.W16(bytes,move+2,0x8f61);pointer(move+4,move);
   int cursor=flight;foreach(var frame in Flight){bytes[cursor++]=(byte)frame.Ticks;bytes[cursor++]=(byte)frame.Sprite;}bytes[cursor++]=0x80;pointer(cursor,flight);
   Bin.W16(bytes,death,0x8fbe);pointer(death+2,impact);Bin.W16(bytes,death+4,0x8f08);
   cursor=impact;for(int i=0;i<Impact.Length;i++){if(i==Impact.Length-1){bytes[cursor++]=0x81;Bin.W16(bytes,cursor,DeathAction);cursor+=2;}bytes[cursor++]=(byte)Impact[i].Ticks;bytes[cursor++]=(byte)Impact[i].Sprite;}
   Bin.W16(bytes,15,LaunchSound);Bin.W16(bytes,23,ImpactSound);
   return new NativeProjectileProgram{Address=address,Template=Template,Damage=Damage,Flags=Flags,CollisionType=CollisionType,DeathAction=DeathAction,Flight=Flight.Select(f=>new NativeProjectileFrame(f.Sprite,f.Ticks)).ToArray(),Impact=Impact.Select(f=>new NativeProjectileFrame(f.Sprite,f.Ticks)).ToArray(),LaunchSound=LaunchSound,ImpactSound=ImpactSound,PlayerKnockback=PlayerKnockback,PlayerStunTicks=PlayerStunTicks,Bytes=bytes,Relocations=links.OrderBy(i=>i).ToArray()};
  }
 }
}



