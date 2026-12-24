using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class MusicVariantPacking {
  sealed class Selection {internal MusicAssignment Assignment;internal MusicSampleVariant Variant;}
  internal static string Key(MusicAssignment assignment){return assignment.SourceBank+":"+assignment.Patch;}
  internal static int Patch(MusicSettings settings,MusicAssignment assignment){
   if(settings.PatchAliases==null){Bin.Require(assignment.SourceBank==0,"Prepare bank-local sample selections before converting.");return assignment.Patch;}
   int patch;Bin.Require(settings.PatchAliases.TryGetValue(Key(assignment),out patch),"Bank-local sample assignment has no prepared native slot.");return settings.PatchAliases[Key(assignment)];
  }
  internal static void Prepare(byte[] rom,MusicSettings settings){
   Bin.Require(settings.Assignments.All(a=>a.SourceBank==0||a.SourceBank>=3&&a.SourceBank<=20),"Sample source bank must be3..20, or0 for the current bank.");
   var banks=MusicBank.All(rom);var home=banks.FirstOrDefault(b=>b.Module==settings.Bank);Bin.Require(home!=null,"Choose a valid native music bank.");var catalog=MusicSampleCatalog.All(rom,banks);var selected=new List<Selection>();
   foreach(var assignment in settings.Assignments.Where(a=>!a.Mute)){
    Bin.Require(assignment.Patch>=39&&assignment.Patch<100,"Choose a supported native sample.");int source=assignment.SourceBank;
    if(source==0){var bank=home.Instruments.Any(i=>i.Id==assignment.Patch)?home:banks.FirstOrDefault(b=>b.Instruments.Any(i=>i.Id==assignment.Patch));Bin.Require(bank!=null,"Unknown native sample "+assignment.Patch+".");source=bank.Module;}
    var variant=catalog.FirstOrDefault(v=>v.Patch==assignment.Patch&&v.Banks.Contains(source));Bin.Require(variant!=null,"Sample "+assignment.Patch+" is not present in source bank "+source+".");selected.Add(new Selection{Assignment=assignment,Variant=variant});
   }
   var groups=selected.GroupBy(s=>s.Variant.Patch+":"+s.Variant.Fingerprint).OrderBy(g=>g.First().Variant.Patch).ThenBy(g=>g.First().Variant.Banks.Contains(home.Module)?0:1).ThenBy(g=>g.First().Variant.SourceBank).ToArray();
   var preferred=new HashSet<int>(groups.Select(g=>g.First().Variant.Patch));var used=new HashSet<int>();var aliases=new Dictionary<string,int>();
   if(!settings.CompactSamples&&settings.SampleQuality==0&&groups.All(g=>g.First().Variant.Banks.Contains(home.Module))){foreach(var group in groups)foreach(var selection in group)aliases[Key(selection.Assignment)]=selection.Variant.Patch;settings.Origin=home.Origin;settings.Song=home.Song;settings.Blocks=null;settings.SamplePitchShifts=null;settings.SampleFineTunings=null;settings.PatchAliases=aliases;return;}
   byte[] common=AudioRom.Module(rom,0),directory=(byte[])common.Clone();int start=AudioRom.Blocks(rom,0).Where(b=>b.Address<0xb490).Max(b=>b.Address+b.Data.Length);var payload=new List<byte>();var stored=new Dictionary<string,int>();var waves=new Dictionary<string,int>();
   Func<byte[],int> store=data=>{string key=Convert.ToBase64String(data);int address;if(!stored.TryGetValue(key,out address)){address=start+payload.Count;Bin.Require(address+data.Length<0xb490,"Selected music samples do not fit SPC RAM. Select fewer/smaller samples or mute unused instruments.");payload.AddRange(data);stored.Add(key,address);}return address;};
   var fineTunings=new Dictionary<string,int>();var shifts=new Dictionary<string,int>();var qualityCache=new Dictionary<string,MusicQualityWave>();var curves=new[]{new Dictionary<string,int>(),new Dictionary<string,int>(),new Dictionary<string,int>()};int[] next={2,1,1};int destinationDirectory=Bin.U16(common,0x1ee2);
   foreach(var group in groups){var variant=group.First().Variant;int runtime=variant.Patch;if(used.Contains(runtime))runtime=Enumerable.Range(39,61).Where(p=>!used.Contains(p)&&!preferred.Contains(p)).DefaultIfEmpty(-1).First();Bin.Require(runtime>=39,"Selected bank-local variants exceed the61 native music slots.");used.Add(runtime);foreach(var selection in group)aliases[Key(selection.Assignment)]=runtime;
    byte[] apu=AudioRom.Module(rom,variant.SourceBank);var blocks=AudioRom.Blocks(rom,variant.SourceBank);int sourceDirectory=Bin.U16(apu,0x1ee2);byte[] bsn=Bin.Slice(apu,Bin.U16(apu,sourceDirectory+variant.Patch*2),6);int wave=bsn[2];var sample=AudioRom.WaveBlock(apu,blocks,wave);int originalLoop=Bin.U16(apu,0x1f02+wave*4)-Bin.U16(apu,0x1f00+wave*4);int allowedQuality=MusicSampleQuality.Allowed(settings,group.Select(x=>x.Assignment));string qualityKey=allowedQuality+":"+originalLoop+":"+Convert.ToBase64String(sample.Data);MusicQualityWave reduced;if(!qualityCache.TryGetValue(qualityKey,out reduced)){reduced=MusicSampleQuality.Reduce(sample.Data,originalLoop,allowedQuality);qualityCache.Add(qualityKey,reduced);}sample=new ApuBlock{Data=reduced.Data};shifts[runtime.ToString(System.Globalization.CultureInfo.InvariantCulture)]=0;fineTunings[runtime.ToString(System.Globalization.CultureInfo.InvariantCulture)]=0;int address=store(sample.Data),loop=reduced.Loop;string waveKey=loop+":"+Convert.ToBase64String(sample.Data);int waveId;
    if(!waves.TryGetValue(waveKey,out waveId)){waveId=37+waves.Count;Bin.Require(waveId<128,"Selected variants exceed native waveform slots.");waves.Add(waveKey,waveId);Bin.W16(directory,0x1f00+waveId*4,address+3);Bin.W16(directory,0x1f02+waveId*4,address+3+loop);}bsn[2]=(byte)waveId;
    for(int kind=0;kind<3;kind++){byte[] data=MusicSampleCatalog.Curve(apu,bsn,kind);if(data.Length==0)continue;string key=Convert.ToBase64String(data);int index;if(!curves[kind].TryGetValue(key,out index)){index=next[kind]++;Bin.Require(index<(kind==0?58:kind==1?20:7),"Selected instruments exceed native envelope slots.");curves[kind].Add(key,index);int table=Bin.U16(common,0x1ee4+kind*2);Bin.W16(directory,table+index*2,store(data));}bsn[kind==0?1:kind==1?3:4]=(byte)index;}
    Bin.W16(directory,destinationDirectory+runtime*2,store(bsn));
   }
   if(groups.All(g=>g.First().Variant.Banks.Contains(home.Module))&&start+payload.Count>=home.Origin){settings.Origin=home.Origin;settings.Song=home.Song;settings.Blocks=null;settings.SamplePitchShifts=null;settings.SampleFineTunings=null;settings.PatchAliases=aliases;return;}int origin=groups.Length==0?home.Origin:start+payload.Count;List<ApuBlock> packed=null;if(groups.Length>0){Bin.W16(directory,Bin.U16(common,0x1efa)+home.Song*2,origin);packed=new List<ApuBlock>{new ApuBlock{Address=0x1f94,Data=Bin.Slice(directory,0x1f94,0x25ec-0x1f94)},new ApuBlock{Address=start,Data=payload.ToArray()}};}
   // Commit only a complete plan. Source selections never become runtime aliases.
   settings.SamplePitchShifts=shifts;settings.SampleFineTunings=fineTunings;settings.Origin=origin;settings.Song=home.Song;settings.Blocks=packed;settings.PatchAliases=aliases;
  }
 }
}

