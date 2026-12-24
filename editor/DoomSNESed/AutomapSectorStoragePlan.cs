using System;using System.Linq;
namespace DoomSNESed {
 internal sealed class AutomapSectorStoragePlan {
  internal bool Indexed;internal AutomapSectorMapGeometry[][] Groups;
  internal int CodeBytes{get{return Indexed?AutomapSectorAllocation.IndexedSize:AutomapSectorAllocation.Size;}}
  internal int TotalBytes{get{return CodeBytes+Groups.Sum(g=>g[0].Data.Length+16);}}
  internal static AutomapSectorStoragePlan Build(byte[] bytes,int[] slots,bool indexed){return new AutomapSectorStoragePlan{Indexed=indexed,Groups=slots.Select(slot=>AutomapSectorSettings.Geometry(bytes,slot,indexed)).GroupBy(g=>Convert.ToBase64String(g.Data)).Select(g=>g.ToArray()).ToArray()};}
  internal static AutomapSectorStoragePlan Choose(byte[] bytes,int[] slots,bool allowIndexed){var literal=Build(bytes,slots,false);if(!allowIndexed)return literal;try{var indexed=Build(bytes,slots,true);return indexed.TotalBytes<literal.TotalBytes?indexed:literal;}catch(System.IO.InvalidDataException e){if(e.Message!=AutomapSectorIndexedGeometry.TooLarge)throw;return literal;}}
  internal static AutomapSectorStoragePlan ForProject(Rom source,byte[] target,int[] slots){var previous=AutomapSectorAllocation.Find(source.Bytes);if(previous!=null)return Build(target,slots,previous.Indexed);return Choose(target,slots,true);}
 }
}
