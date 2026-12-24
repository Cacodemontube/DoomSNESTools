param([string]$OutputDirectory="$PSScriptRoot/../build",[string]$NativeBuildDirectory="$PSScriptRoot/../build-native/nodebuilder")
$ErrorActionPreference='Stop'
$toolsRoot=[IO.Path]::GetFullPath((Split-Path $PSScriptRoot))
if(!(Get-Command g++ -ErrorAction SilentlyContinue) -and (Test-Path -LiteralPath 'C:/msys64/mingw64/bin/g++.exe')){$env:PATH='C:/msys64/mingw64/bin;'+$env:PATH}
$destination=Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) 'tools'
New-Item -ItemType Directory -Force $destination | Out-Null
$arguments=@('-S',"$toolsRoot/native/third_party/zdbsp",'-B',[IO.Path]::GetFullPath($NativeBuildDirectory),'-DCMAKE_BUILD_TYPE=Release','-DCMAKE_POLICY_VERSION_MINIMUM=3.5','-DCMAKE_DISABLE_FIND_PACKAGE_ZLIB=TRUE','-DCMAKE_C_FLAGS=-std=gnu99','-DCMAKE_CXX_FLAGS=-DNO_MAP_VIEWER -std=c++11','-DCMAKE_EXE_LINKER_FLAGS=-static -static-libgcc -static-libstdc++',"-DCMAKE_RUNTIME_OUTPUT_DIRECTORY=$destination")
if(!(Test-Path -LiteralPath "$NativeBuildDirectory/CMakeCache.txt")){
 if(Get-Command ninja -ErrorAction SilentlyContinue){$arguments+=@('-G','Ninja')}
 $arguments+=@("-DCMAKE_C_COMPILER=$((Get-Command gcc).Source)","-DCMAKE_CXX_COMPILER=$((Get-Command g++).Source)")
}
& cmake @arguments
if($LASTEXITCODE){throw 'Node-builder configuration failed.'}
& cmake --build $NativeBuildDirectory --config Release --target zdbsp --parallel 4
if($LASTEXITCODE){throw 'Node-builder compilation failed.'}
$bytes=[IO.File]::ReadAllBytes((Join-Path $destination 'zdbsp.exe'))
if([BitConverter]::ToUInt16($bytes,[BitConverter]::ToInt32($bytes,0x3c)+4) -ne 0x8664){throw 'Build ZDBSP with a Windows x64 compiler.'}
Copy-Item -LiteralPath "$toolsRoot/native/third_party/zdbsp/COPYING" -Destination (Join-Path $destination 'ZDBSP-COPYING.txt')
Copy-Item -LiteralPath "$toolsRoot/native/third_party/zdbsp/UPSTREAM.json" -Destination (Join-Path $destination 'ZDBSP-UPSTREAM.json')
Write-Output "Built standalone x64 ZDBSP: $destination/zdbsp.exe"
