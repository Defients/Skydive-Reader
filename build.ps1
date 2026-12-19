$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$w=(Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10*\Windows.winmd' | Sort-Object FullName -Descending)[0].FullName
& "$f\csc.exe" /nologo /target:winexe /platform:x64 /out:Reader.exe /r:"$w" /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll Reader.cs Native.cs Speech.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
