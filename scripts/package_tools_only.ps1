param([string]$Name=('DoomSNESTools-V1_0-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-Windows-x64'),[string]$BuildDirectory='',[switch]$IncludeSource)
$ErrorActionPreference='Stop'
$toolsRoot=Split-Path $PSScriptRoot
$root=$toolsRoot
$build=if($BuildDirectory){[IO.Path]::GetFullPath($BuildDirectory)}else{Join-Path $toolsRoot 'build'}
if($Name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid package name'}
$stage=Join-Path $toolsRoot "dist/$Name"
if(Test-Path -LiteralPath $stage){throw "Package already exists: $stage"}
& "$toolsRoot/editor/build_editor.ps1" -OutputDirectory $build -Platform x64
if($LASTEXITCODE){throw 'Tool build failed'}
New-Item -ItemType Directory -Force $stage,"$stage/licenses","$stage/source" | Out-Null
foreach($file in @('DoomSNESed.exe','DoomSNESconv.exe','DoomSNESAudio.dll','DoomSNESMp3.dll')){
    $path=Join-Path $build $file
    $bytes=[IO.File]::ReadAllBytes($path)
    if([BitConverter]::ToUInt16($bytes,[BitConverter]::ToInt32($bytes,0x3c)+4) -ne 0x8664){throw "$file is not x64"}
    Copy-Item -LiteralPath $path -Destination $stage
}
Copy-Item -LiteralPath "$build/editor-data","$build/licenses" -Destination $stage -Recurse -Force
Copy-Item -LiteralPath "$build/tools" -Destination $stage -Recurse -Force
Copy-Item -LiteralPath "$root/LICENSE","$toolsRoot/editor/DoomSNESed/NOTICE.txt" -Destination $stage
foreach($format in @('md','pdf','docx','html')){Copy-Item -LiteralPath "$build/DoomSNESTools-Manual.$format" -Destination $stage}
if(Test-Path -LiteralPath "$build/preview-runtime"){
    New-Item -ItemType Directory -Force "$stage/preview-runtime" | Out-Null
    foreach($runtimeFile in @('PreviewEngine.exe','DoomSNESAudio.dll','LICENSE.txt')){Copy-Item -LiteralPath "$build/preview-runtime/$runtimeFile" -Destination "$stage/preview-runtime"}
}
if(Test-Path -LiteralPath "$build/DoomSNESAero.dll"){Copy-Item -LiteralPath "$build/DoomSNESAero.dll" -Destination $stage}

# Include only this project's complete source. No Git checkout or sibling
# repository is consulted; generated files and private game data stay out.
if($IncludeSource){
foreach($folder in @('editor','native','scripts','tests','licenses','docs')){
    foreach($file in Get-ChildItem -LiteralPath (Join-Path $toolsRoot $folder) -Recurse -File){
        $relative=$file.FullName.Substring($toolsRoot.Length+1)
        if($relative -match '^editor[\\/]build[\\/]' -or ($file.Extension -in @('.exe','.dll','.pdb','.log','.sfc','.smc','.wad','.spc','.sned','.dse','.snconv','.wav','.mid','.mus'))){continue}
        $to=Join-Path "$stage/source" $relative
        New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $to
    }
}
foreach($name in @('CMakeLists.txt','build.ps1','README.md','README.txt','LICENSE','.gitignore','Logo2.png','Logo3.png')){Copy-Item -LiteralPath (Join-Path $toolsRoot $name) -Destination "$stage/source"}
}
if(!$IncludeSource){Remove-Item -LiteralPath "$stage/source"}
Copy-Item -LiteralPath "$toolsRoot/README.md" -Destination $stage
@'
DoomSNESTools V1.0 - Windows x64

Extract the whole ZIP. Run DoomSNESed.exe or DoomSNESconv.exe.
Keep all libraries, data, tools, licenses and preview-runtime together.
Supply your own compatible Doom SNES ROM. No game ROM or IWAD is included.

Read DoomSNESTools-Manual.md, .pdf or .docx. The base ROM can lack space
for a single feature or a combination. Custom one/multi-level mods can free
space depending on their content; use Analyze to check the exact build.

This is a Windows x64 bundle. A source snapshot is included only when the
packager explicitly selects -IncludeSource.
The private PreviewEngine runs through the tools. No separate game launcher
is required for asset editing or music/sound conversion.
Keep original inputs and project backups. Test exported ROMs before sharing.
'@ | Set-Content -LiteralPath "$stage/START HERE.txt" -Encoding UTF8
'DoomSNESTools V1.0 Windows x64' | Set-Content -LiteralPath "$stage/VERSION"
$revision='standalone project; native provenance in source/native/UPSTREAM.json'
"game-source=$revision`nsource=self-contained source snapshot`nplatform=Windows-x64`ntools=V1.0" | Set-Content "$stage/BUILD-INFO.txt"
$forbidden=Get-ChildItem $stage -Recurse -File | Where-Object {
    ($_.Extension -in @('.sfc','.smc','.srm','.sav','.sned','.dse','.wad','.spc','.wav','.mid','.mus')) -or $_.Name -in @('rom.cfg','disc.cfg','config.ini','keybinds.ini','state.toml')
}
if($forbidden){throw 'Unexpected ROM or personal state in package'}
$manifest=Get-ChildItem $stage -Recurse -File | Where-Object Name -ne 'SHA256SUMS.txt' | Sort-Object FullName | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$_.FullName.Substring($stage.Length+1).Replace('\','/')
}
$manifest | Set-Content "$stage/SHA256SUMS.txt" -Encoding ascii
$zip="$stage.zip"
Compress-Archive -LiteralPath $stage -DestinationPath $zip -CompressionLevel Optimal
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
($hash+'  '+[IO.Path]::GetFileName($zip)) | Set-Content "$stage.sha256" -Encoding ascii
Write-Output $zip
Write-Output $hash




