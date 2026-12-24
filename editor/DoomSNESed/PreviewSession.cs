using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace DoomSNESed {
    // The native level-patch reader is deliberately limited to known asset
    // ranges. Newer engine helpers use the same validated modified-ROM launch
    // as F9. A standalone campaign needs its exact base and both stored hashes.
    internal sealed class PreviewSession : IDisposable {
        internal readonly ProcessStartInfo StartInfo;
        internal readonly string TemporaryImage;

        PreviewSession(ProcessStartInfo info,string temporary=null){
            StartInfo=info;
            TemporaryImage=temporary;
        }

        static byte[] Reconstruct(string patch,string baseRom,string resources){
            using(var file=File.OpenRead(patch))
            using(var input=new BinaryReader(file)){
                Bin.Require(file.Length>=76,"This campaign patch has a truncated header.");
                string format=Encoding.ASCII.GetString(input.ReadBytes(8));
                if(format=="DSEMAP1\0")return null;
                int size=format=="DSEMOD5\0"||format=="DSEMOD6\0"?0x400000:0x200000;
                Bin.Require(size==0x400000||format=="DSECNV2\0"||format=="DSEAST7\0"||format=="DSEGFX3\0"||format=="DSEAUD4\0",
                    "This is not a supported DoomSNESTools campaign patch.");
                Bin.Require(File.Exists(baseRom),"Select the original ROM used to build this patch.");
                var source=new Rom(baseRom,resources);
                Bin.Require(!RomLayout.SourceBuilt(source.Bytes)&&input.ReadBytes(32).SequenceEqual(Bin.Hash(source.Cartridge)),
                    "This patch needs the exact Doom SNES ROM used when it was saved.");
                var expected=input.ReadBytes(32);
                int count=input.ReadInt32();
                Bin.Require(count>=0&&count<=size&&file.Length<=76L+size+8L*count&&file.Length>=76L+9L*count,
                    "Invalid campaign patch length or record count.");
                var data=new byte[size];
                Buffer.BlockCopy(source.Cartridge,0,data,0,Math.Min(size,source.Cartridge.Length));
                for(int p=source.Bytes.Length;p<size;p++)data[p]=255;
                int end=0;
                for(int i=0;i<count;i++){
                    Bin.Require(file.Length-file.Position>=8,"Truncated campaign patch.");
                    int start=input.ReadInt32(),length=input.ReadInt32();
                    Bin.Require(start>=end&&start<size&&length>0&&length<=size-start&&length<=file.Length-file.Position,
                        "Campaign data overlaps or falls outside the ROM.");
                    int at=start;
                    end=start+length;
                    while(at<end){
                        int n=file.Read(data,at,end-at);
                        Bin.Require(n>0,"Truncated ROM changes.");
                        at+=n;
                    }
                }
                Bin.Require(file.Position==file.Length&&expected.SequenceEqual(Bin.Hash(data)),
                    "The campaign patch does not reproduce the saved ROM. Check the patch and base ROM.");
                // Ordinary map and asset patches keep their native reader and
                // its allocation checks. Only the installed engine formats
                // which require a direct ROM preview take the temporary path.
                ModifiedRom.Validate(data);
                if(data.Length!=0x400000&&!ConverterPlayback.RequiresDirectImage(data)&&!ConverterPlayback.HasDirectGameplayEdits(source.Bytes))return null;
                int sum=0;foreach(byte value in data)sum=(sum+value)&65535;
                Bin.Require(Bin.U16(data,0x7fde)==sum&&Bin.U16(data,0x7fdc)==(sum^65535),
                    "The reconstructed preview ROM has an invalid SNES checksum.");
                return data;
            }
        }

        internal static PreviewSession Open(string exe,string selected,string baseRom,string resources){
            Bin.Require(!String.IsNullOrEmpty(selected),"Build or open a campaign first.");
            if(Path.GetExtension(selected).Equals(".dse",StringComparison.OrdinalIgnoreCase)){
                Bin.Require(File.Exists(selected),"The selected campaign patch is missing.");
                string companion=Path.ChangeExtension(selected,".sfc");
                if(!File.Exists(companion)){
                    byte[] data=Reconstruct(selected,baseRom,resources);
                    if(data!=null)return Image(exe,data,resources);
                }
            }
            return Validated(exe,selected,baseRom,resources,null);
        }

        static string NewPath(){
            return Path.Combine(Path.GetTempPath(),"DoomSNESTools-preview-"+Guid.NewGuid().ToString("N")+".sfc");
        }
        static PreviewSession Validated(string exe,string selected,string baseRom,string resources,string temporary){
            byte[] expanded;
            var launch=ConverterPlayback.Prepare(exe,selected,baseRom,resources,false,out expanded);
            if(expanded==null||MesenFx3Preview.IsExpanded(expanded))return new PreviewSession(launch,temporary);
            // Adapt only after validating the original file and any sidecar.
            // Reuse an F9 / standalone patch file only if this session owns it.
            byte[] adjusted=MesenFx3Preview.Create(expanded);
            string copy=temporary??NewPath();
            var target=new FileStream(copy,temporary==null?FileMode.CreateNew:FileMode.Truncate,FileAccess.Write,FileShare.None);
            try{
                using(target)target.Write(adjusted,0,adjusted.Length);
                launch.Arguments=ConverterPlayback.Quote(copy);
                return new PreviewSession(launch,copy);
            }catch{DeleteImage(copy);throw;}
        }

        internal static PreviewSession Image(string exe,byte[] image,string resources){
            string path=NewPath();
            var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            try{
                using(output)output.Write(image,0,image.Length);
                return Validated(exe,path,path,resources,path);
            }catch{DeleteImage(path);throw;}
        }

        static void DeleteImage(string path){
            if(path==null)return;
            try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        public void Dispose(){DeleteImage(TemporaryImage);}
        static string chosenEmulator;
        internal bool Launch(){
            if(StartInfo.FileName==GameIntegration.Mesen){
                try{
                    if(!File.Exists(chosenEmulator)){
                        using(var pick=new System.Windows.Forms.OpenFileDialog{
                            Title="Choose a 4 MiB Super FX emulator (Mesen recommended)",
                            Filter=GameIntegration.EmulatorFilter,CheckFileExists=true,RestoreDirectory=true
                        }){
                            if(pick.ShowDialog()!=System.Windows.Forms.DialogResult.OK){Dispose();return false;}
                            chosenEmulator=Path.GetFullPath(pick.FileName);
                        }
                    }
                    StartInfo.FileName=chosenEmulator;
                    StartInfo.WorkingDirectory=Path.GetDirectoryName(chosenEmulator);
                }catch{Dispose();throw;}
            }
            var process=new Process{StartInfo=StartInfo,EnableRaisingEvents=true};
            process.Exited+=delegate{Dispose();process.Dispose();};
            try{if(!process.Start())throw new IOException(Path.GetFileName(StartInfo.FileName)+" did not start.");}
            catch{process.Dispose();Dispose();throw;}
            return true;
        }
    }
}
