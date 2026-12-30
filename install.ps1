$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot 'bin')
function Get-VerifiedArchive([string]$Url,[string]$Name,[string]$Hash) {
 if((Test-Path -LiteralPath $Name) -and (Get-FileHash -LiteralPath $Name).Hash -eq $Hash){return}
 Write-Host "Downloading $Name ..."
 curl.exe -q -fSL --proto '=https' --retry 3 --connect-timeout 25 $Url -o "$Name.part"
 if($LASTEXITCODE -ne 0 -or (Get-FileHash -LiteralPath "$Name.part").Hash -ne $Hash){throw "Download or checksum error: $Name"}
 Move-Item -LiteralPath "$Name.part" -Destination $Name -Force
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Expand-SingleEntry($Zip,$Match,$Name){
 $archive=[System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $Zip).Path)
 try{
 $entry=$archive.Entries|Where-Object FullName -Like $Match|Select-Object -First 1
 [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $pwd $Name),$true)
 }finally{$archive.Dispose()}
}
Get-VerifiedArchive 'https://nodejs.org/dist/v24.18.0/node-v24.18.0-win-x64.zip' 'node.zip' '0ae68406b42d7725661da979b1403ec9926da205c6770827f33aac9d8f26e821'
Expand-SingleEntry 'node.zip' 'node-v24.18.0-win-x64/node.exe' 'node.exe'
Get-VerifiedArchive 'https://files.pythonhosted.org/packages/d9/07/73b19acba7237928a8199c5526d9370b842bf51db457c4cbe835d7d2b9cd/imageio_ffmpeg-0.8.2-py3-none-win_amd64.whl' 'media.zip' 'c5d528e1daa9c17c71d7a600c31e1a0983ca739a20dd014159b2b7431b0b1ea7'
Expand-SingleEntry 'media.zip' 'imageio_ffmpeg/binaries/ffmpeg*.exe' 'ffmpeg.exe'
Get-VerifiedArchive 'https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe' 'yt-dlp.exe' '4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6'
& .\node.exe bootstrap.cjs
if($LASTEXITCODE -ne 0){throw 'Model installation failed'}
Write-Host '安装完成，请双击拾声AI.exe。'
