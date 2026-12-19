param([string]$Version = '1.1.0-rc1')
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+(-[a-zA-Z0-9]+)?$') {throw 'Use a version like 1.1.0-rc1.'}
$ff = (Get-Command ffmpeg.exe -ErrorAction SilentlyContinue).Source
if (!$ff) {
    $ff = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (!$ff) {throw 'Install the Gyan FFmpeg build with its LICENSE and README.txt.'}
$vendor = Split-Path -Parent (Split-Path -Parent $ff)
foreach ($notice in 'LICENSE','README.txt') {
    if (!(Test-Path -LiteralPath (Join-Path $vendor $notice))) {throw "Missing FFmpeg notice: $notice"}
}
# Build in a fresh directory. Leave every previous release and all local profiles alone.
$dist = Join-Path $PSScriptRoot 'dist'
$name = "Skydive-Reader-xQc-v$Version"
$stage = Join-Path $dist $name
$zip = "$stage.zip"
if ((Test-Path -LiteralPath $zip) -or (Test-Path -LiteralPath $stage)) {
    throw "Build already exists: $name. Supply a fresh -Version."
}
$models = @{
    'kokoro-v1.0.int8.onnx' = 'AE315A79B623F244700E4AFB9246C46A26066782E049BA174BF3BA433970EE9C'
    'voices-v1.0.bin' = 'BCA610B8308E8D99F32E6FE4197E7EC01679264EFED0CAC9140FE9C29F1FBF7D'
}
foreach ($model in $models.Keys) {
    if ((Get-FileHash (Join-Path $PSScriptRoot "offline\$model")).Hash -ne $models[$model]) {
        throw "Wrong or incomplete $model. Check Git LFS."
    }
}
New-Item -ItemType Directory -Path "$stage\ffmpeg" -Force | Out-Null
& (Join-Path $PSScriptRoot 'build.ps1') -OutputPath "$stage\Reader.exe"
foreach ($file in 'README.txt','edge_voice.py','kokoro_voice.py','StreamDeck','edge_runtime','offline') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $stage -Recurse -Exclude '__pycache__','*.pyc','*.pyo'
}
Get-ChildItem -LiteralPath $stage -Recurse -Directory -Force -Filter '__pycache__' | Remove-Item -Recurse -Force
Copy-Item -LiteralPath $ff -Destination "$stage\ffmpeg\ffmpeg.exe"
foreach ($notice in 'LICENSE','README.txt') {
    Copy-Item -LiteralPath (Join-Path $vendor $notice) -Destination "$stage\ffmpeg"
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in (Get-ChildItem -LiteralPath $stage -Recurse -File -Force)) {
        $entry = $file.FullName.Substring($stage.Length + 1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally {
    $archive.Dispose()
}
Get-FileHash -LiteralPath $zip | Format-List Hash,Path
