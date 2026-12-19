param([string]$OutputPath = (Join-Path $PSScriptRoot 'Reader.exe'))
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $metadata = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10*\Windows.winmd' |
        Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    if (!$metadata) { throw 'Windows SDK metadata missing.' }
    & $compiler /nologo /target:winexe /platform:x64 /unsafe /win32icon:Reader.ico /optimize+ /debug- /codepage:65001 /out:"$OutputPath" /r:"$metadata" /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll Reader.cs Reader.Follow.cs Follow.cs FollowTests.cs Native.cs Speech.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
} finally {
    Pop-Location
}
