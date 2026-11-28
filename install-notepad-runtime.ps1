#Requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('9', '10', '11')] [string] $Version,
    [ValidateSet('Core', 'Desktop')] [string] $Runtime,
    [ValidateSet('x64', 'arm64', 'x86')] [string] $Architecture,
    [string] $RuntimeConfig,
    [switch] $CheckOnly
)

$ErrorActionPreference = 'Stop'

function Get-ExecutableArchitecture([string] $Path) {
    if (-not [IO.File]::Exists($Path)) { return }
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($Path))
    try {
        if ($reader.BaseStream.Length -lt 64 -or $reader.ReadUInt16() -ne 0x5a4d) { return }
        $reader.BaseStream.Position = 0x3c
        $header = $reader.ReadInt32()
        if ($header -lt 64 -or $header -gt $reader.BaseStream.Length - 6) { return }
        $reader.BaseStream.Position = $header
        if ($reader.ReadUInt32() -ne 0x4550) { return }
        switch ($reader.ReadUInt16()) {
            (0x8664) { 'x64' }
            (0xaa64) { 'arm64' }
            (0x014c) { 'x86' }
        }
    }
    finally { $reader.Dispose() }
}

function Get-RuntimeLocations([string] $Arch, [string] $NativeArch) {
    $views = if ([Environment]::Is64BitOperatingSystem) { 'Registry64', 'Registry32' } else { 'Registry32' }
    foreach ($view in $views) {
        $registry = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $view)
        try {
            $key = $registry.OpenSubKey("SOFTWARE\dotnet\Setup\InstalledVersions\$Arch")
            if ($null -eq $key) { continue }
            try { $key.GetValue('InstallLocation') }
            finally { $key.Dispose() }
        }
        finally { $registry.Dispose() }
    }
    $programFiles = if ($Arch -eq 'x86' -and [Environment]::Is64BitOperatingSystem) {
        [Environment]::GetEnvironmentVariable('ProgramFiles(x86)')
    } elseif ($env:ProgramW6432) { $env:ProgramW6432 }
    else { $env:ProgramFiles }
    if ($programFiles) {
        $root = Join-Path $programFiles 'dotnet'
        if ($NativeArch -eq 'arm64' -and $Arch -eq 'x64') { $root = Join-Path $root 'x64' }
        $root
    }
}

function Find-InstalledRuntime([string[]] $Locations, [string] $Framework, [string] $Assembly, [version] $Minimum) {
    foreach ($location in $Locations) {
        $shared = Join-Path $location "shared\$Framework"
        foreach ($folder in (Get-ChildItem -LiteralPath $shared -Directory -ErrorAction SilentlyContinue)) {
            if ($folder.Name -notmatch '^\d+\.\d+\.\d+$') { continue }
            $installed = [version] $folder.Name
            if ($installed.Major -eq $Minimum.Major -and $installed.Minor -eq $Minimum.Minor -and
                $installed -ge $Minimum -and [IO.File]::Exists((Join-Path $folder.FullName $Assembly))) {
                $installed
            }
        }
    }
}

function Find-MicrosoftInstaller([version] $Minimum, [string] $Arch, [string] $Component) {
    $channel = "$($Minimum.Major).$($Minimum.Minor)"
    $metadata = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/$channel/releases.json"
    $feed = Invoke-RestMethod -UseBasicParsing -TimeoutSec 30 -Uri $metadata
    $desktop = $Component -eq 'Desktop'
    $node = if ($desktop) { 'windowsdesktop' } else { 'runtime' }
    $product = if ($desktop) { 'windowsdesktop-runtime' } else { 'dotnet-runtime' }
    $rid = "win-$Arch"
    $releases = $feed.releases | ForEach-Object { $_.$node } | Where-Object {
        $_.version -match '^\d+\.\d+\.\d+$' -and
        $_.version.StartsWith("$channel.") -and [version] $_.version -ge $Minimum
    } | Sort-Object { [version] $_.version } -Descending
    foreach ($release in $releases) {
        $package = $release.files | Where-Object { $_.rid -eq $rid -and $_.name -eq "$product-$rid.exe" } |
            Select-Object -First 1
        if ($null -eq $package) { continue }
        $uri = [uri] $package.url
        if ($uri.Scheme -ne 'https' -or $uri.Host -notin @('builds.dotnet.microsoft.com', 'dotnetcli.blob.core.windows.net') -or
            -not $uri.AbsolutePath.EndsWith("/$product-$($release.version)-$rid.exe") -or $package.hash -notmatch '^[a-f0-9]{128}$') {
            throw "The Microsoft release feed returned an unexpected installer record."
        }
        return [pscustomobject] @{ Uri = $uri; Hash = $package.hash; Version = $release.version }
    }
    throw "Microsoft's release feed has no stable $Component installer for .NET $channel ($Arch)."
}

$temporaryDirectory = $null
$installer = $null
try {
    if ($env:OS -ne 'Windows_NT') { throw 'This installer runs on Windows.' }
    $explicitConfig = -not [string]::IsNullOrWhiteSpace($RuntimeConfig)
    if (-not $explicitConfig) { $RuntimeConfig = Join-Path $PSScriptRoot 'Notepad.runtimeconfig.json' }
    $RuntimeConfig = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($RuntimeConfig)
    $exe = $RuntimeConfig -replace '\.runtimeconfig\.json$', '.exe'
    $requirements = @()
    if ([IO.File]::Exists($RuntimeConfig)) {
        $config = (Get-Content -LiteralPath $RuntimeConfig -Raw | ConvertFrom-Json).runtimeOptions
        if (-not $Version -and $config.includedFrameworks) {
            Write-Host 'This Notepad build includes its runtime. You can open Notepad now.'
            exit 0
        }
        $requirements = @($config.framework; $config.frameworks) | Where-Object {
            $_.name -in @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')
        }
        if (-not $Version -and -not $requirements) {
            throw 'The runtime configuration does not specify a .NET framework.'
        }
    }
    elseif ($explicitConfig) { throw "The specified runtime configuration does not exist." }
    elseif (-not $Version -and [IO.File]::Exists($exe) -and -not [IO.File]::Exists((Join-Path $PSScriptRoot 'Notepad.dll'))) {
        Write-Host 'This Notepad release includes its runtime. You can open Notepad now.'
        exit 0
    }

    $major = if ($Version) { $Version } elseif ($requirements) {
        $frameworkVersion = ($requirements | Select-Object -First 1).version
        if ($frameworkVersion -notmatch '^(9|10|11)\.0\.\d+$') {
            throw "This script supports stable .NET 9, 10, and 11 runtimes."
        }
        $Matches[1]
    } else { '9' }
    $minimum = [version] "$major.0.0"
    foreach ($requirement in $requirements) {
        if ($requirement.version -match "^$major\.0\.\d+$" -and [version] $requirement.version -gt $minimum) {
            $minimum = [version] $requirement.version
        }
    }
    if (-not $Runtime) {
        $Runtime = if ($requirements | Where-Object name -eq 'Microsoft.WindowsDesktop.App') { 'Desktop' } else { 'Core' }
    }
    $platform = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    $nativeArchitecture = switch ($platform) { 'AMD64' { 'x64' } 'ARM64' { 'arm64' } 'x86' { 'x86' } }
    $detectedArchitecture = if ($Architecture) { $Architecture } else { Get-ExecutableArchitecture $exe }
    if (-not $detectedArchitecture) { $detectedArchitecture = $nativeArchitecture }
    if (-not $detectedArchitecture) { throw 'Unable to determine the Windows processor architecture.' }
    $Architecture = $detectedArchitecture.ToLowerInvariant()
    if (-not $nativeArchitecture -or ($Architecture -ne $nativeArchitecture -and
        -not ($Architecture -eq 'x86' -and $nativeArchitecture -in @('x64', 'arm64')) -and
        -not ($Architecture -eq 'x64' -and $nativeArchitecture -eq 'arm64' -and [Environment]::OSVersion.Version.Build -ge 22000))) {
        throw "Windows on $platform cannot run this $Architecture build."
    }

    $locations = @(Get-RuntimeLocations $Architecture $nativeArchitecture | Where-Object { $_ } | Select-Object -Unique)
    $core = Find-InstalledRuntime $locations 'Microsoft.NETCore.App' 'coreclr.dll' $minimum | Sort-Object -Descending | Select-Object -First 1
    $installed = if ($Runtime -eq 'Desktop') {
        Find-InstalledRuntime $locations 'Microsoft.WindowsDesktop.App' 'PresentationFramework.dll' $minimum |
            Sort-Object -Descending | Select-Object -First 1
    } else { $core }
    $description = if ($Runtime -eq 'Desktop') { '.NET Desktop Runtime' } else { '.NET Runtime' }
    if ($core -and $installed) {
        Write-Host "$description $installed ($Architecture) is already installed."
        exit 0
    }
    if ($CheckOnly) {
        Write-Host "$description $($minimum.Major).0 ($Architecture) is missing."
        exit 1
    }

    if ($major -eq '9') { Write-Warning '.NET 9 has reached end of support. Use the self-contained Notepad release if possible.' }
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $package = Find-MicrosoftInstaller $minimum $Architecture $Runtime
    Write-Host "Downloading $description $($package.Version) ($Architecture) from Microsoft..."
    $temporaryDirectory = Join-Path ([IO.Path]::GetTempPath()) ('NotepadRuntime-' + [guid]::NewGuid().ToString('N'))
    [void] [IO.Directory]::CreateDirectory($temporaryDirectory)
    $installer = Join-Path $temporaryDirectory 'runtime-installer.exe'
    Invoke-WebRequest -Uri $package.Uri -UseBasicParsing -TimeoutSec 180 -OutFile $installer
    if ((Get-FileHash -LiteralPath $installer -Algorithm SHA512).Hash -ine $package.Hash) {
        throw 'The downloaded installer did not match the Microsoft checksum.'
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $installer
    if ($signature.Status -ne 'Valid' -or $null -eq $signature.SignerCertificate -or
        $signature.SignerCertificate.Subject -notmatch '(?:^|,\s*)O=Microsoft Corporation(?:,|$)') {
        throw 'Windows could not verify the Microsoft installer signature.'
    }
    Write-Host 'Approve the Windows permission prompt to install the runtime.'
    $setup = Start-Process -FilePath $installer -Verb RunAs -ArgumentList '/install', '/passive', '/norestart' -PassThru -Wait
    if ($setup.ExitCode -notin @(0, 1641, 3010)) { throw "Microsoft setup failed (exit code $($setup.ExitCode))." }
    if ($setup.ExitCode -in @(1641, 3010)) {
        Write-Host 'Installation finished. Restart Windows before opening Notepad.'
    }
    else {
        Write-Host 'Installation finished. You can open Notepad now.'
    }
    exit 0
}
catch {
    Write-Host "Could not install the runtime. $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'Microsoft installer downloads are available at https://dotnet.microsoft.com/download/dotnet'
    exit 1
}
finally {
    if ($installer) { Remove-Item -LiteralPath $installer -ErrorAction SilentlyContinue }
    if ($temporaryDirectory) { Remove-Item -LiteralPath $temporaryDirectory -ErrorAction SilentlyContinue }
}
