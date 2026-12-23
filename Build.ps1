[CmdletBinding()]
param(
    [string]$Game = 'D:\Steam\steamapps\common\Slay the Spire 2',
    [string]$BaseLib,
    [string]$Godot,
    [switch]$Integration
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$tools = Join-Path $root '.tools'
$dist = Join-Path $root 'dist'
$target = Join-Path $dist 'Graduate'
if (!$BaseLib) {
    $BaseLib = Join-Path $Game 'mods/BaseLib'
    if (!(Test-Path -LiteralPath "$BaseLib/BaseLib.dll")) {
        $BaseLib = Join-Path $Game '../../workshop/content/2868840/3737335127/BaseLib'
    }
}
if (!$Godot) { $Godot = Join-Path $tools 'Godot_v4.5.1-stable_win64_console.exe' }
$Game = (Resolve-Path -LiteralPath $Game).Path
$BaseLib = (Resolve-Path -LiteralPath $BaseLib).Path
$Godot = (Resolve-Path -LiteralPath $Godot).Path
$old = @{}
foreach ($key in 'PATH','DOTNET_ROOT','DOTNET_CLI_HOME','DOTNET_CLI_TELEMETRY_OPTOUT','NUGET_PACKAGES','APPDATA','LOCALAPPDATA','TMP','TEMP') {
    $old[$key] = [Environment]::GetEnvironmentVariable($key)
}
function Confirm-ExitCode([string]$operation) {
    if ($LASTEXITCODE -ne 0) { throw "$operation failed ($LASTEXITCODE)" }
}
function Invoke-ResourceBuild([string]$stage, [string[]]$arguments) {
    $log = Join-Path $tools "$stage.log"
    & $Godot --headless --path $PSScriptRoot @arguments *> $log
    Confirm-ExitCode $stage
    if (Select-String -Path $log -Pattern 'ERROR:|SCRIPT ERROR:' -Quiet) { throw "Check $log" }
}
Push-Location $PSScriptRoot
try {
    New-Item -Force -ItemType Directory -Path $target,"$tools/tmp","$tools/AppData","$tools/LocalAppData" | Out-Null
    if (Test-Path -LiteralPath "$tools/dotnet/dotnet.exe") {
        $env:DOTNET_ROOT = "$tools/dotnet"
        $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    }
    $env:DOTNET_CLI_HOME = $tools
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:NUGET_PACKAGES = "$tools/packages"
    $env:APPDATA = "$tools/AppData"
    $env:LOCALAPPDATA = "$tools/LocalAppData"
    $env:TEMP = $env:TMP = "$tools/tmp"
    dotnet build Graduate.csproj --disable-build-servers -c Release "-p:Sts2Path=$Game" "-p:BaseLibPath=$BaseLib" -v:q
    Confirm-ExitCode 'Mod compilation'
    dotnet run --project Tests/Rules.csproj -c Release -p:UseSharedCompilation=false
    Confirm-ExitCode 'Rules'
    Invoke-ResourceBuild 'import' @('--import')
    Invoke-ResourceBuild 'export' @('--export-pack','BasicExport',"$target/Graduate.pck")
    Copy-Item -LiteralPath 'bin/Release/net9.0/Graduate.dll','Graduate.json' -Destination $target
    if ($Integration) {
        $mono = "$tools/Godot_v4.5.1-stable_mono_win64/Godot_v4.5.1-stable_mono_win64_console.exe"
        if (!(Test-Path -LiteralPath $mono)) { throw "Godot .NET 4.5.1 required at $mono" }
        $smoke = "$tools/smoke"
        New-Item -Force -ItemType Directory -Path $smoke | Out-Null
        Copy-Item -Path 'Tests/Smoke/*' -Destination $smoke -Recurse -Force
        Copy-Item -LiteralPath "$Game/release_info.json" -Destination (Split-Path -Parent $mono)
        dotnet build "$smoke/Smoke.csproj" --disable-build-servers "-p:Data=$Game/data_sts2_windows_x86_64" "-p:Base=$BaseLib" -v:q
        Confirm-ExitCode 'Test harness'
        $log = "$tools/smoke.log"
        & $mono --headless --path $smoke --quit-after 600 -- $Game $BaseLib $target *> $log
        Confirm-ExitCode 'Integration tests'
        if (!(Select-String -Path $log -Pattern '^TESTS PASSED' -Quiet) -or
            (Select-String -Path $log -Pattern 'ERROR:|^FAIL|\[ERROR\]' -Quiet)) { throw "Check $log" }
        $count = (Select-String -Path $log -Pattern '^PASS ').Count
        Write-Output "PASS $count integration checks"
    }
    $version = (Get-Content -LiteralPath 'Graduate.json' -Raw -Encoding UTF8 | ConvertFrom-Json).version
    if ($version -notmatch '^v\d+\.\d+\.\d+$') { throw 'Invalid Graduate version' }
    $archive = "$dist/Graduate-$version.zip"
    $files = 'dll','json','pck' | ForEach-Object { "$target/Graduate.$_" }
    Add-Type -AssemblyName System.IO.Compression
    $tempArchive = "$tools/tmp/Graduate-$([guid]::NewGuid()).zip"
    $zip = [IO.Compression.ZipFile]::Open($tempArchive, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in $files) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file, "Graduate/$([IO.Path]::GetFileName($file))") | Out-Null
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $tempArchive -Destination $archive -Force
    Write-Output "Created $archive"
} finally {
    Pop-Location
    foreach ($key in $old.Keys) { [Environment]::SetEnvironmentVariable($key,$old[$key]) }
}
