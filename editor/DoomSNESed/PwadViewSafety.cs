using System;
using System.IO;
using System.Linq;

namespace DoomSNESed {
    // rlram7.a puts _RLWalls after 40 floor/ceiling records. rltracef.a
    // appends more records without checking that limit. The ranges only
    // depend on prewall clipping, so they can be built before rltracew3.a.
    // Use the resulting TRFloorsEnd for the first wall, as high detail does
    // in RendererSessionProgram.WithDynamicWallArena. No new ROM allocation.
    internal static class PwadViewSafety {
        sealed class Change {
            internal readonly int Address;
            internal readonly byte[] Before,After;
            internal Change(int address,byte[] before,byte[] after){
                Address=address;Before=before;After=after;
            }
        }
        static byte[] Jump(int pc){
            return new byte[]{0xf0,(byte)pc,(byte)(pc>>8),0xa8,0,0x3d,0x98,1};
        }
        static readonly Change[] Changes={
            new Change(0x4997,Jump(0xcb46),Jump(0xce1c)), // prewalls -> floor ranges
            new Change(0x4ec3,Jump(0xccc6),Jump(0xcb46)), // floor ranges -> wall plots
            new Change(0x4b54,new byte[]{0xf9,0x52,0xab},EngineRamLayout.Retail.WordInstruction(false,9,"TRFloorsEnd")),
            new Change(0x5461,Jump(0xce1c),Jump(0xccc6))  // object images -> wall colours
        };
        internal static bool Installed(byte[] image){
            return image!=null&&image.Length>=0x8000&&Changes.All(p=>Bin.Matches(image,p.Address,p.After));
        }
        // Render graph verification and the inline look installer both use
        // these expected bytes. A partial set of edits is never recognized.
        internal static byte[] Expected(byte[] image,int offset,byte[] original){
            if(!Installed(image))return original;
            byte[] expected=original;
            foreach(var item in Changes){
                int at=item.Address-offset;
                if(at<0||at+item.Before.Length>original.Length)continue;
                Bin.Require(Bin.Matches(original,at,item.Before),"Unexpected renderer layout for dynamic floor space.");
                if(expected==original)expected=(byte[])original.Clone();
                Buffer.BlockCopy(item.After,0,expected,at,item.After.Length);
            }
            return expected;
        }
        internal static bool Matches(byte[] image,int offset,byte[] original){
            return Bin.Matches(image,offset,Expected(image,offset,original));
        }
        static bool Compatible(byte[] image){
            if(!Changes.All(p=>Bin.Matches(image,p.Address,p.Before)))return false;
            try{
                if(NativeLookInlineAllocation.Find(image)==null){
                    RendererPreWallsCode.VerifyRetail(image);
                    RendererWallPlotsCode.VerifyRetail(image);
                }
                RendererTraceFloorsCode.VerifyRetail(image);
                RendererObjectImagesCode.VerifyRetail(image);
                return true;
            }catch(InvalidDataException){return false;}
        }
        internal static bool Imported(Rom rom){
            return CampaignStorage.Playable(rom.Project).Any(m=>m.EditGeometry&&!string.IsNullOrEmpty(m.SourceMarker));
        }
        internal static bool Enabled(Rom rom){
            // Older projects with neither field used only dynamic floor
            // storage. A preview with just the speed switch had view guards.
            bool requested=rom.Project.ProtectImportedViews??rom.Project.FastCrowdedViews.HasValue;
            return requested&&Imported(rom)||Installed(rom.Bytes)&&PwadVisibility.Installed(rom.Bytes);
        }
        internal static void Apply(Rom rom,byte[] image){
            // Keep stock campaigns and unguarded standalone conversions unchanged.
            bool imported=Imported(rom);
            bool legacy=imported&&!rom.Project.ProtectImportedViews.HasValue&&!rom.Project.FastCrowdedViews.HasValue;
            if(imported&&!legacy&&!Enabled(rom)){
                rom.Budget.ViewStorageReport="Optional drawing fixes are off. Crowded views can freeze or show missing surfaces. "+
                    "Try Enhanced optimization in Maps or choose individual fixes under Optimization > ROM fixes.";
                return;
            }
            var high=RomLayout.SourceBuilt(image)?null:RendererAllocation.Find(image);
            if(high!=null&&high.LegacySkyHelper>=0){
                PwadVisibility.UpgradeHigh(rom,image,high);
                rom.Budget.ViewStorageReport="Updated high-detail sky visibility. "+PwadVisibility.PortalDescription;
            }
            if(!imported&&!Installed(rom.Bytes)){
                // Disabling an owned adaptive renderer on a previously built
                // cartridge must leave the normal-detail path protected too.
                int requested;
                var settings=rom.Project.Engine;
                if(settings==null||settings.Values==null||!settings.Values.TryGetValue(RendererSettings.Key,out requested)||requested!=0)return;
                var previous=RendererAllocation.Find(rom.Bytes);
                if(previous==null||!previous.Enabled||!previous.AdaptiveStrips)return;
            }
            var budget=rom.Budget;
            if(high!=null&&high.Enabled){
                budget.ViewStorageReport=high.AdaptiveStrips?
                    "View protection: high detail divides crowded views into narrower passes at full resolution. Total drawing memory is still limited.":
                    high.DynamicWalls&&high.BoundedFloors?
                    "WARNING: This high-detail renderer has dynamic floors but cannot split crowded views. Rebuild from the base ROM to enable adaptive passes.":
                    "WARNING: This older high-detail renderer has fixed workspace. Check complex views before release.";
                budget.ViewStorageReport+=high.RedrawViews?" "+PwadVisibility.PortalDescription+" Crowded visibility lists are rebuilt in smaller sections at full resolution. The extra passes take time. Even at minimum width, 168 segments or 63 occupied sectors can hide distant surfaces or actors.":
                    high.VisibilityGuard?" "+PwadVisibility.Description:" Rebuild from a clean ROM to add visible segment protection.";
                return;
            }
            if(!Installed(image)){
                if(RomLayout.SourceBuilt(image)||!Compatible(image)){
                    budget.ViewStorageReport="WARNING: The renderer layout is different. Dynamic floor space was left off. Check complex views before release.";
                    return;
                }
                foreach(var item in Changes){
                    for(int i=0;i<item.After.Length;i++){
                        if(image[item.Address+i]!=item.After[i])budget.EnginePatched++;
                        image[item.Address+i]=item.After[i];
                    }
                }
                Bin.Require(Installed(image),"Incomplete dynamic floor space installation.");
                WadConverter.Checksum(image);
            }
            if(legacy||!imported&&Installed(rom.Bytes)&&!PwadVisibility.Installed(rom.Bytes)){
                budget.ViewStorageReport="Kept the original conversion's floor storage. New drawing limits and redraws are off.";
                return;
            }
            bool protectedList=PwadVisibility.Apply(rom,image);
            bool protectedStrips=protectedList&&PwadStripGuard.Apply(rom,image);
            budget.ViewStorageReport="View protection: wall data follows the actual floor and ceiling records in each strip. Views above the original 40 records can use available drawing memory. Test complex views in-game.";
            budget.ViewStorageReport+=protectedList?" "+PwadVisibility.Description:" WARNING: The existing renderer or occupied code space prevented visible segment protection.";
            if(protectedList)budget.ViewStorageReport+=protectedStrips?
                " A 36-column pass can omit distant surfaces above "+PwadStripGuard.Crossings+" wall crossings. Overflow gaps use the dark background.":
                " WARNING: Occupied drawing code prevented the extra wall crossing limit.";
        }
    }
}
