param([Parameter(Mandatory=$true)][string]$FFmpegPath)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$source=Join-Path $root 'Music.s3m'
$target=Join-Path $root 'editor/DoomSNESed/assets/about-music.wav.gz'
$tempWave=Join-Path ([IO.Path]::GetTempPath()) ('DoomSNESTools-about-'+[Guid]::NewGuid().ToString('N')+'.wav')
try {
 & $FFmpegPath -hide_banner -loglevel error -nostdin -y -i $source -map_metadata -1 -ar 22050 -ac 2 -c:a pcm_s16le $tempWave
 if($LASTEXITCODE){throw 'Module rendition failed.'}
 $inputFile=[IO.File]::OpenRead($tempWave);$outputFile=[IO.File]::Create($target);$zip=New-Object IO.Compression.GZipStream($outputFile,[IO.Compression.CompressionMode]::Compress)
 try{$inputFile.CopyTo($zip)}finally{$zip.Dispose();$outputFile.Dispose();$inputFile.Dispose()}
}finally{if(Test-Path -LiteralPath $tempWave){Remove-Item -LiteralPath $tempWave}}
