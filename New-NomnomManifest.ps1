[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Dll,
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9-]{0,38}$')][string]$Owner,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$Author,
    [ValidatePattern('^[a-zA-Z0-9_-][a-zA-Z0-9_.-]*$')][string]$Repo = 'RuWing',
    [ValidatePattern('^[0-9]+(\.[0-9]+){1,3}$')][string]$GameVersion = '0.35',
    [string]$OutDir = '.',
    [switch]$Stable
)
$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Dll
if ($file.Name -cne 'RuWing.dll') { throw 'Expected RuWing.dll' }
$asm = [System.Reflection.AssemblyName]::GetAssemblyName($file.FullName)
if ($asm.Name -cne 'RuWing' -or $asm.Version -eq [version]'0.0.0.0') {
    throw 'Check AssemblyName and AssemblyVersion in the release build.'
}
if ([string]::IsNullOrWhiteSpace($Author)) { throw 'Missing author.' }
$version = if ($asm.Version.Revision -gt 0) { $asm.Version.ToString() } else { $asm.Version.ToString(3) }
$null = [Version]$GameVersion
$hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$base = "https://github.com/$Owner/$Repo"
$category = if ($Stable) { 'release' } else { 'preRelease' }
$mod = [ordered]@{
    id = 'com.ruwing.nuclearoption'
    displayName = 'RuWing • Русификатор Nuclear Option'
    description = 'Русификатор Nuclear Option. Переключение языка в настройках игры, кириллица и подгонка подписей под размер элементов интерфейса.'
    tags = @('mod', 'QoL', 'Localization')
    urls = @([ordered]@{ name = 'info'; url = $base })
    authors = @($Author.Trim())
    githubOwner = $Owner
    githubRepoName = $Repo
    autoUpdateArtifacts = 'True'
    isClientOrServer = 'Client'
    isAiAssisted = 'True'
    releaseAssetName = 'RuWing.dll'
    artifacts = @([ordered]@{
        fileName = $file.Name
        version = $version
        category = $category
        type = 'plugin'
        gameVersion = $GameVersion
        downloadUrl = "$base/releases/download/v$version/RuWing.dll"
        hash = "sha256:$hash"
        dependencies = @()
        incompatibilities = @([ordered]@{ id = 'Rusifikator-NuclearOption-GroundControl'; version = '1.0.1' }, [ordered]@{ id = 'LocalizationPatch.Russian'; version = '3.5.1' })
    })
}
$dir = Get-Item -LiteralPath $OutDir
if (-not $dir.PSIsContainer) { throw 'OutDir must be a directory.' }
$dest = Join-Path $dir.FullName ($mod.id + '.json')
$json = $mod | ConvertTo-Json -Depth 10
$bytes = [System.Text.Encoding]::UTF8.GetBytes($json + [Environment]::NewLine)
$stream = [System.IO.File]::Open($dest,'CreateNew','Write','None')
try { $stream.Write($bytes,0,$bytes.Length) } finally { $stream.Dispose() }
Write-Output $dest
Write-Output "Tag v$version ($category), sha256:$hash"


