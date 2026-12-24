using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 public enum EnemyBehaviorMode {Normal,Docile,Friendly}
 // Settings/export routing shared by the behavior selector and ROM import.
 public static class EnemyBehaviorSettings {
  public static EnemyBehaviorMode GetMode(EngineSettings settings,byte[] rom,EnemyDefinition enemy){int docile=EnemyEngine.Get(settings,rom,enemy,"docile"),friendly=EnemyEngine.Get(settings,rom,enemy,"friendly");Bin.Require((docile==0||docile==1)&&(friendly==0||friendly==1)&&!(docile!=0&&friendly!=0),"Choose one valid enemy behavior mode.");return friendly!=0?EnemyBehaviorMode.Friendly:docile!=0?EnemyBehaviorMode.Docile:EnemyBehaviorMode.Normal;}
  public static void SetMode(EngineSettings settings,byte[] rom,EnemyDefinition enemy,EnemyBehaviorMode mode){
   Bin.Require(Enum.IsDefined(typeof(EnemyBehaviorMode),mode),"Choose Normal, Docile or Friendly behavior.");EnemyLedges.Verify(rom);EnemyBehaviorFormat.VerifyContexts(rom);if(!Installed(rom))Bin.Require(Bin.Matches(rom,EnemyLedgeDepartureCode.StepHook,new byte[]{0xb4,0x61,0xa6,25}),"Unsupported native enemy step context.");
   var staged=new EngineSettings{Values=settings.Values==null?new Dictionary<string,int>():new Dictionary<string,int>(settings.Values)};EnemyEngine.Set(staged,rom,enemy,"docile",mode==EnemyBehaviorMode.Docile?1:0);EnemyEngine.Set(staged,rom,enemy,"friendly",mode==EnemyBehaviorMode.Friendly?1:0);
   // Explicit zero also opts docile/legacy edits into the corrected program.
   // Reverting an unsaved edit to native Normal still removes both overrides.
   if(mode!=EnemyBehaviorMode.Normal||EnemyLedges.Installed(rom))staged.Values[EnemyEngine.Key(enemy,"friendly")]=mode==EnemyBehaviorMode.Friendly?1:0;GetMode(staged,rom,enemy);settings.Values=staged.Values;
  }
  public static bool Installed(byte[] b){return EnemyBehaviorFormat.InstalledSize(b)>0||ActorBehaviorOwnedFormat.Find(b)!=null;}
  public static bool Changed(EngineSettings settings){return settings!=null&&settings.Values!=null&&settings.Values.Keys.Any(k=>k.EndsWith(".friendly")||k.EndsWith(".targetMask"));}
  public static int[] Original(byte[] b){
   var general=ActorBehaviorOwnedFormat.State(b);if(general!=null){int docile=0,friendly=0;for(int i=0;i<9;i++){if(general.Modes[6+i]==1)docile|=1<<i;if(general.Modes[6+i]==2)friendly|=1<<i;}return new[]{general.OriginalLedges,docile,friendly};}if(!Installed(b))return new[]{EnemyLedges.Mask(b),EnemyLedges.DocileMask(b),0};int size=EnemyBehaviorFormat.InstalledSize(b),bank=size!=EnemyBehaviorFormat.Size&&(Bin.U16(b,EnemyLedges.Start+248)&0x8000)!=0?30:31,p=(bank<<16)+Bin.U16(b,EnemyLedges.Start+254),header=p-16;
   Bin.Require((p&65535)>=16&&(p&65535)+size<=65536&&Bin.Matches(b,header,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(b,header+8)==EngineStorage.EnemyBehaviorKind&&Bin.U16(b,header+10)==size&&Bin.U16(b,header+12)==bank&&Bin.U16(b,header+14)==1,"Enemy behavior ownership differs.");return EnemyBehaviorFormat.VerifyInstalled(b,p);
  }
  public static int[] TargetMasks(byte[] b){var general=ActorBehaviorOwnedFormat.State(b);if(general!=null)return Enumerable.Range(0,9).Select(i=>Enumerable.Range(0,9).Where(t=>general.HasTarget(6+i,6+t)).Aggregate(0,(mask,t)=>mask|(1<<t))).ToArray();int[] modes=Original(b);if(EnemyBehaviorFormat.InstalledSize(b)!=EnemySpeciesBehaviorFormat.Size)return Enumerable.Repeat(511&~modes[2],9).ToArray();int bank=(Bin.U16(b,EnemyLedges.Start+248)&0x8000)!=0?30:31,p=(bank<<16)+Bin.U16(b,EnemyLedges.Start+254);return EnemySpeciesBehaviorFormat.TargetMasks(b,p);}
  public static void Apply(Rom rom,byte[] target,List<Section> free){if(ActorBehaviorOwnedFormat.Find(rom.Bytes)!=null)return;
   if(!Installed(rom.Bytes)&&!Changed(rom.Project.Engine)){EnemyLedges.Apply(rom,target);return;}
   EnemyBehaviorFormat.VerifyContexts(rom.Bytes);EnemyLedges.Verify(rom.Bytes);if(!Installed(rom.Bytes))Bin.Require(Bin.Matches(rom.Bytes,EnemyLedgeDepartureCode.StepHook,new byte[]{0xb4,0x61,0xa6,25}),"Unsupported native enemy step context.");var masks=Original(rom.Bytes);string[] fields={"ledgeDrop","docile","friendly"};
   for(int i=0;i<fields.Length;i++)foreach(var enemy in EnemyEngine.Enemies){int value;if(rom.Project.Engine.Values.TryGetValue(EnemyEngine.Key(enemy,fields[i]),out value)){Bin.Require(value==0||value==1,"Enemy behavior must be on or off.");masks[i]=value==0?masks[i]&~(1<<enemy.Index):masks[i]|(1<<enemy.Index);}}
   Bin.Require((masks[1]&masks[2])==0,"An enemy cannot be both docile and friendly. Choose one behavior.");Bin.Require(target[EnemyEngine.MovementBankOperand]==0x5f,"Relocate movement tables before enemy behavior code.");
   bool species=EnemyBehaviorFormat.InstalledSize(rom.Bytes)==EnemySpeciesBehaviorFormat.Size||rom.Project.Engine.Values.Keys.Any(k=>k.EndsWith(".targetMask"));
   var prior=EngineStorage.Owned(rom.Bytes).SingleOrDefault(b=>b.Kind==EngineStorage.EnemyBehaviorKind&&b.Data.Length!=EnemyBehaviorFormat.Size+16);int bank=prior==null?30:prior.RequiredBank;
   byte[] program;if(species){int[] targets=EnemyBehaviorFormat.InstalledSize(rom.Bytes)==EnemySpeciesBehaviorFormat.Size?TargetMasks(rom.Bytes):Enumerable.Repeat(511&~masks[2],9).ToArray();foreach(var enemy in EnemyEngine.Enemies){int value;if(rom.Project.Engine.Values.TryGetValue(EnemyEngine.Key(enemy,"targetMask"),out value)){Bin.Require(value>=0&&value<=511,"Enemy target mask must fit nine species.");targets[enemy.Index]=value;}}program=EnemySpeciesBehaviorFormat.Build((bank<<16)+16,masks[0],masks[1],masks[2],targets);}else program=EnemyBehaviorCompactFormat.Build((bank<<16)+16,masks[0],masks[1],masks[2]);
   EngineStorage.Allocate(rom,target,free,program,EngineStorage.EnemyBehaviorKind,bank,EnemyBehaviorFormat.Hooks().Keys.ToArray());
  }
 }
}


