$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$w=(Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10*\Windows.winmd' | Sort-Object FullName -Descending)[0].FullName
$ff=(Get-Command ffmpeg.exe -ErrorAction SilentlyContinue).Source
if(!$ff){$ff=Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName}
if(!$ff){throw 'ffmpeg.exe not found. Install FFmpeg or add it to PATH.'}
$dist=Join-Path $PSScriptRoot 'dist\KlyzReader-Portable'
Remove-Item (Split-Path $dist) -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $dist,"$dist\ffmpeg" | Out-Null
& "$f\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /debug- /out:"$dist\Reader.exe" /r:"$w" /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll Reader.cs Native.cs Speech.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
Copy-Item README.txt,edge_voice.py,kokoro_voice.py,StreamDeck -Destination $dist -Recurse
Copy-Item $ff "$dist\ffmpeg\ffmpeg.exe"
Copy-Item edge_runtime,offline -Destination $dist -Recurse
Get-ChildItem $dist -Recurse -Directory -Filter __pycache__ | Remove-Item -Recurse -Force
$zip=Join-Path $PSScriptRoot 'dist\KlyzReader-Portable.zip'
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path "$dist\*" -DestinationPath $zip
Write-Output "Built $zip"
