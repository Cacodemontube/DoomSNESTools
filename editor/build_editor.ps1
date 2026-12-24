param([string]$OutputDirectory = "$PSScriptRoot/../build", [ValidateSet('anycpu','x64')][string]$Platform = 'x64', [string]$NativeBuildDirectory = "$PSScriptRoot/../build-native", [switch]$IconsOnly)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'DoomSNESed'
$toolsRoot = Split-Path $PSScriptRoot
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$NativeBuildDirectory = [IO.Path]::GetFullPath($NativeBuildDirectory)
if(-not $IconsOnly) {
    & (Join-Path $PSScriptRoot '../scripts/build_audio.ps1') -OutputDirectory $OutputDirectory -NativeBuildDirectory $NativeBuildDirectory
    if($LASTEXITCODE){throw 'Native audio build failed.'}
    if($Platform -eq 'x64') {
        & (Join-Path $toolsRoot 'scripts/build_aero.cmd') $OutputDirectory $NativeBuildDirectory
        if($LASTEXITCODE){Write-Warning 'Optional glass and visualizer helper was not built. Aero uses its DWM fallback and visualizer motion is limited to the banner and picker.'}
    }
    New-Item -ItemType Directory -Force $OutputDirectory,"$OutputDirectory/editor-data","$OutputDirectory/licenses" | Out-Null
} else {
    New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
}
Add-Type -AssemblyName System.Drawing
$logoPath = Join-Path $toolsRoot 'icon2.png'
if(!(Test-Path -LiteralPath $logoPath)){$logoPath=Join-Path $toolsRoot 'Logo2.png'}
function New-ToolIcon([string]$logoPath,[string]$iconPath) {
$logo = [Drawing.Image]::FromFile($logoPath)
$images = @()
try {
    foreach ($size in @(16,32,48,64,128,256)) {
        $bitmap = New-Object Drawing.Bitmap($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([Drawing.Color]::Transparent)
            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $ratio = [Math]::Min($size / $logo.Width, $size / $logo.Height)
            $width = [int]($logo.Width * $ratio); $height = [int]($logo.Height * $ratio)
            $graphics.DrawImage($logo,[int](($size-$width)/2),[int](($size-$height)/2),$width,$height)
            $stream = New-Object IO.MemoryStream
            $writer = New-Object IO.BinaryWriter($stream)
            $writer.Write([int]40); $writer.Write([int]$size); $writer.Write([int]($size*2))
            $writer.Write([int16]1); $writer.Write([int16]32); $writer.Write([int]0)
            $writer.Write([int]($size*$size*4)); $writer.Write([int]0); $writer.Write([int]0); $writer.Write([int]0); $writer.Write([int]0)
            for($y=$size-1;$y -ge 0;$y--) { for($x=0;$x -lt $size;$x++) {
                $pixel=$bitmap.GetPixel($x,$y);$writer.Write([byte]$pixel.B);$writer.Write([byte]$pixel.G);$writer.Write([byte]$pixel.R);$writer.Write([byte]$pixel.A)
            }}
            $writer.Write((New-Object byte[] ([int]([Math]::Ceiling($size/32)*4)*$size)))
            $writer.Flush();$images += ,@{Size=$size;Data=$stream.ToArray()};$writer.Dispose();$stream.Dispose()
        } finally {$graphics.Dispose();$bitmap.Dispose()}
    }
} finally {$logo.Dispose()}

$iconStream = [IO.File]::Create($iconPath);$iconWriter=New-Object IO.BinaryWriter($iconStream)
try {
    $iconWriter.Write([int16]0);$iconWriter.Write([int16]1);$iconWriter.Write([int16]$images.Count)
    $offset=6+16*$images.Count
    foreach($entry in $images) {
        $dimension=if($entry.Size -eq 256){0}else{$entry.Size}
        $iconWriter.Write([byte]$dimension);$iconWriter.Write([byte]$dimension);$iconWriter.Write([byte]0);$iconWriter.Write([byte]0)
        $iconWriter.Write([int16]1);$iconWriter.Write([int16]32);$iconWriter.Write([int]$entry.Data.Length);$iconWriter.Write([int]$offset);$offset+=$entry.Data.Length
    }
    foreach($entry in $images){$iconWriter.Write([byte[]]$entry.Data)}
} finally {$iconWriter.Dispose();$iconStream.Dispose()}

}
$iconPath = Join-Path $OutputDirectory 'DoomSNESed.ico'
$converterIcon = Join-Path $OutputDirectory 'DoomSNESconv.ico'
New-ToolIcon $logoPath $iconPath
New-ToolIcon (Join-Path $toolsRoot 'Logo3.png') $converterIcon
if($IconsOnly){return}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if(!(Test-Path $compiler)){throw '.NET Framework C# compiler not found.'}
$sources = @(Get-ChildItem -LiteralPath $source -Filter *.cs -File) + @(Get-ChildItem -LiteralPath "$source/Geometry" -Filter *.cs -File)
# Response files avoid Windows command-line limits as the editor grows.
function Invoke-ToolCompiler([string]$name,[string[]]$compilerOptions) {
    $response = Join-Path $NativeBuildDirectory ("tools-"+$name+".rsp")
    $compilerLines = @(('/resource:"'+(Join-Path $source 'assets/sculpt-code.bin')+'",DoomSNESTools.SculptCode'),('/resource:"'+(Join-Path $source 'assets/sculpt-art.bin')+'",DoomSNESTools.SculptArt'),('/resource:"'+(Join-Path $source 'assets/sculpt-relocations.json')+'",DoomSNESTools.SculptRelocations'),('/resource:"'+(Join-Path $source 'assets/movement-scene.json')+'",DoomSNESTools.MovementScene'),'/nologo','/optimize+','/target:winexe',("/platform:"+$Platform),'/r:System.Web.Extensions.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',('/resource:"'+(Join-Path $source 'assets/about-music.wav.gz')+'",DoomSNESTools.AboutMusic')) + $compilerOptions + @($sources | ForEach-Object {'"'+$_.FullName+'"'})
    [IO.File]::WriteAllLines($response,[string[]]$compilerLines)
    & $compiler ('@'+$response)
    if($LASTEXITCODE){throw ($name+' compilation failed.')}
}
Invoke-ToolCompiler 'editor' @('/main:DoomSNESed.Program',('/out:"'+"$OutputDirectory/DoomSNESed.exe"+'"'),('/win32icon:"'+$iconPath+'"'))
if($LASTEXITCODE){throw 'DoomSNESed compilation failed.'}
Remove-Item -LiteralPath $iconPath
Invoke-ToolCompiler 'converter' @('/main:DoomSNESed.ConverterProgram','/define:DOOM_CONVERTER',('/out:"'+"$OutputDirectory/DoomSNESconv.exe"+'"'),('/win32icon:"'+$converterIcon+'"'),('/resource:"'+$converterIcon+'",DoomSNESconv.Icon.ico'),('/resource:"'+(Join-Path $toolsRoot 'Logo3.png')+'",DoomSNESconv.Logo.png'))
if($LASTEXITCODE){throw 'DoomSNESconv compilation failed.'}
Remove-Item -LiteralPath $converterIcon
Copy-Item -LiteralPath "$source/sections.txt","$source/objects.txt","$source/TextureList.txt","$source/FloorList.txt","$source/PcActions.txt","$source/SpriteNames.txt","$source/AudioEffects.txt" -Destination "$OutputDirectory/editor-data"
Copy-Item -LiteralPath "$source/licenses/Geometry-GPL-3.0.txt","$source/licenses/DoomFX-GPL-3.0.txt" -Destination "$OutputDirectory/licenses"
Copy-Item -LiteralPath "$source/NOTICE.txt" -Destination $OutputDirectory
Copy-Item -Path "$toolsRoot/licenses/*" -Destination "$OutputDirectory/licenses" -Force
Write-Output "Built $OutputDirectory/DoomSNESed.exe and DoomSNESconv.exe"









# Source-built classic Doom node builder, required by the PWAD export window.
& "$toolsRoot/scripts/build_nodebuilder.ps1" -OutputDirectory $OutputDirectory
if($LASTEXITCODE -ne 0){throw "PWAD node builder build failed"}

foreach($format in @('md','pdf','docx')){Copy-Item -LiteralPath "$toolsRoot/docs/DoomSNESTools-Manual.$format" -Destination $OutputDirectory}
Copy-Item -LiteralPath "$toolsRoot/docs/index.html" -Destination "$OutputDirectory/DoomSNESTools-Manual.html"
