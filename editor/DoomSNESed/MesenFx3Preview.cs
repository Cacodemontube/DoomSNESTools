using System;
using System.Linq;

namespace DoomSNESed {
    // Mesen 2.2.1 (bec4fe63), Core/SNES/Coprocessors/GSU/Gsu.{h,cpp}.
    // The standard mapping mirrors 2 MiB. Type $17 exposes $E0..FF and
    // moves the host registers from $30xx to $70xx. Translate only at the
    // cartridge boundary. Old type $14 exports still use a preview copy.
    internal static class MesenFx3Preview {
        // Fixed CPU sites in the USA build. Pairs are the instruction offset
        // and opcode with the low register byte (in instruction order).
        // DoomFX rlmain, rlgsu, rlirq, rlweapons, rlsound and rlobjects.
        static readonly int[] Sites={
            0x1c0154,0x9c30, 0x1c0157,0xad30, 0x1c016a,0x8d37,
            0x1c0193,0x8f1e, 0x1c0197,0xaf30, 0x1c0217,0xaf31,
            0x1c0306,0x8d3a, 0x1c0331,0x8d3a, 0x1c064c,0xaf31,
            0x1c0726,0xad30, 0x1c0758,0x8d1e, 0x1c0787,0x8e3a,
            0x1c07bc,0x8c3a, 0x1c07d3,0x8e3a, 0x1c0800,0x8c3a,
            0x1c0c2c,0x8e3a, 0x1c0c56,0x8c3a, 0x1c0c96,0x8e3a,
            0x1c0c9c,0x8c3a, 0x1c115a,0x8c3a, 0x1c1181,0x8c3a,
            0x1f3ab1,0x8f0e, 0x1f3aba,0x8f10, 0x1f3ac5,0xaf12,
            0x1f3af9,0xaf0e, 0x1f3b00,0xaf10, 0x1f3b13,0xaf0c,
            0x1f3b1e,0xaf12, 0x1fa263,0x9c30, 0x1fa26a,0x8d39,
            0x1fa26f,0x8d37, 0x1fa274,0x8d3a, 0x1fa279,0x8d38,
            0x1fa27c,0x9c34
        };
        // Relocatable code is checked by its own reader first. Search only
        // within the validated routine and require exactly one complete match.
        static void MoveOperand(byte[] bytes,int start,int length,byte[] pattern,int operand){
            int found=-1;
            for(int p=start;p<=start+length-pattern.Length;p++){
                if(!Bin.Matches(bytes,p,pattern))continue;
                Bin.Require(found==-1,"Ambiguous register reference in the 4 MiB ROM.");
                found=p;
            }
            Bin.Require(found>=0&&bytes[found+operand]==0x30,"The expanded cartridge has an unknown register reference.");
            bytes[found+operand]=0x70;
        }
        internal static bool IsExpanded(byte[] bytes){
            return bytes!=null&&bytes.Length==0x400000&&bytes[0x7fd6]==0x17;
        }

        // All engine readers share a single canonical layout. Keep the
        // cartridge bytes separately for project identity and patch diffs.
        // No guessed rewrite is accepted: the checked forward translation
        // must reproduce every source byte except the SNES checksum.
        internal static byte[] Restore(byte[] cartridge){
            Bin.Require(IsExpanded(cartridge)&&cartridge[0x7fd7]==12&&!RomLayout.SourceBuilt(cartridge),
                "This expanded ROM does not use the supported 4 MiB Super FX layout.");
            var result=(byte[])cartridge.Clone();
            result[0x7fd6]=0x14;
            for(int i=0;i<Sites.Length;i+=2)result[Sites[i]+2]=0x30;
            // Phase publication and pause controls can live anywhere in
            // bank $5F. Create verifies the ownership, version and hook of
            // each full routine, including any installed demo predecessor.
            byte[][] extra={
                new byte[]{0xa9,0x17,0x8f,0x3a,0x70,0,0xc2,0x20},
                new byte[]{0xa9,0x1f,0x8f,0x3a,0x70,0,0xc2,0x20},
                new byte[]{0xe2,0x20,0xaf,0x30,0x70,0,0x89,0x20}
            };
            for(int p=0x1f0000;p<=0x200000-8;p++){
                if(result[p+4]!=0x70)continue;
                foreach(var pattern in extra)if(Bin.Matches(result,p,pattern))result[p+4]=0x30;
            }
            WadConverter.Checksum(result);
            var expected=Create(result);
            for(int p=0;p<expected.Length;p++)if(cartridge[p]!=expected[p]&&(p<0x7fdc||p>=0x7fe0))
                throw new System.IO.InvalidDataException("Unrecognized 4 MiB Super FX register mapping at $"+p.ToString("X6")+".");
            return result;
        }

        internal static byte[] Finish(Rom rom,byte[] image){
            if(!rom.Project.ForceFourMiB){
                Bin.Require(rom.RequestedOutputBytes!=0x200000||image.Length==0x200000,
                    "Some maps or assets require expanded banks. Choose a 4 MiB Super FX ROM or import the PWAD again from the 2 MiB base ROM with fewer edits.");
                return image;
            }
            Bin.Require(!RomLayout.SourceBuilt(rom.Bytes),"4 MiB Super FX output requires the supported 1995 engine layout.");
            Bin.Require(image.Length==0x200000||image.Length==0x400000,"Unexpected length for the expanded cartridge.");
            if(image.Length==0x200000){
                int start=image.Length;
                Array.Resize(ref image,0x400000);
                for(int p=start;p<image.Length;p++)image[p]=255;
            }
            var budget=rom.Budget;
            // A compacted asset graph accounts for the lower banks only.
            // Count additional *verified* available banks once, after any
            // optional engine reservations and live columns are in place.
            if(budget.LowerBanksPacked){
                budget.Capacity+=ModifiedRom.Expansion(image).Sum(s=>s.Size);
                budget.LowerBanksPacked=false;
            }
            budget.ReusableFree=Math.Max(0,budget.Capacity-budget.Maps-budget.Graphics-
                budget.Music-budget.Sounds-budget.EngineAllocated);
            budget.OutputBytes=image.Length;
            BuildProgress.Step(95,"Finishing the 4 MiB ROM","Checking Super FX register addresses and cartridge checksum");
            return Create(image);
        }
        internal static byte[] Create(byte[] source){
            Bin.Require(source!=null&&source.Length==0x400000&&!RomLayout.SourceBuilt(source),
                "4 MiB Super FX output requires an expanded ROM using the supported 1995 engine layout.");
            Bin.Require(source[0x7fd6]==0x14,"This 4 MiB ROM has a different cartridge layout. The saved ROM was left unchanged.");
            var mouse=MouseLoaderFormat.Find(source);
            var cheat=NativeCheatAllocation.Find(source);
            var result=(byte[])source.Clone();
            for(int i=0;i<Sites.Length;i+=2){
                int p=Sites[i],op=Sites[i+1]>>8;
                Bin.Require(source[p]==op&&source[p+1]==(Sites[i+1]&255)&&source[p+2]==0x30&&
                    ((op!=0x8f&&op!=0xaf)||source[p+3]==0),
                    "The register instruction at $"+p.ToString("X6")+" differs. Cannot safely adapt this ROM for Mesen FX3.");
                result[p+2]=0x70;
            }
            if(mouse!=null&&mouse.PhasePublication){
                foreach(byte mode in new byte[]{0x17,0x1f})
                    MoveOperand(result,mouse.Address,mouse.ActualSize,new byte[]{0xa9,mode,0x8f,0x3a,0x30,0,0xc2,0x20},4);
            }
            if(cheat!=null&&cheat.Enabled)
                MoveOperand(result,cheat.Address,NativeCheatAllocation.Size,new byte[]{0xe2,0x20,0xaf,0x30,0x30,0,0x89,0x20},4);
            result[0x7fd6]=0x17;
            result[0x7fd7]=12;
            WadConverter.Checksum(result);
            return result;
        }
    }
}
