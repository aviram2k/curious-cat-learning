[CmdletBinding(SupportsShouldProcess)]
param()

$ErrorActionPreference = 'Stop'
$projectRoot = (Get-Item -LiteralPath (Split-Path -Parent $PSScriptRoot) -Force).FullName
$buildRoot = Join-Path $projectRoot 'Build'
$versionText = [IO.File]::ReadAllText((Join-Path $projectRoot 'VERSION')).Trim()
$versionPattern = '(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)'
if ($versionText -notmatch ('\A' + $versionPattern + '\z')) { throw 'Invalid VERSION.' }
$latestVersion = [version]$versionText
$latest = Join-Path $buildRoot ('Release-v' + $versionText)
$githubReleases = 'https://github.com/aviram2k/curious-cat-learning/releases/tag/'

function Get-BuildItem([string]$Path) {
    $fullPath = [IO.Path]::GetFullPath($Path)
    if (!$fullPath.StartsWith($buildRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Cleanup must stay inside the project Build folder.'
    }
    $item = Get-Item -LiteralPath $fullPath -Force
    $parent = $item
    while ($parent) {
        if ($parent.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Cleanup cannot follow filesystem links.' }
        if ($parent.FullName -eq $projectRoot) { break }
        $parentPath = Split-Path -LiteralPath $parent.FullName
        $parent = Get-Item -LiteralPath $parentPath -Force
    }
    return $item
}

function Get-ReleaseHash([string]$Directory, [string]$Version) {
    $publicPath = Join-Path $Directory 'public-download-verified.json'
    $publishedPath = Join-Path $Directory 'published.json'
    if (!(Test-Path -LiteralPath $publicPath -PathType Leaf) -or !(Test-Path -LiteralPath $publishedPath -PathType Leaf)) { return }
    $public = Get-Content -LiteralPath (Get-BuildItem $publicPath).FullName -Raw | ConvertFrom-Json
    $published = Get-Content -LiteralPath (Get-BuildItem $publishedPath).FullName -Raw | ConvertFrom-Json
    $tag = 'v' + $Version
    if ($public.tag -eq $tag -and $published.tag -eq $tag -and $public.release -eq ($githubReleases + $tag) -and
        $published.url -eq $public.release -and $public.sha256 -match '\A[a-f0-9A-F]{64}\z') {
        return $public.sha256
    }
}

function Test-Package([string]$Folder, [string]$Name, [string]$ExpectedHash) {
    $zip = Join-Path $Folder ($Name + '.zip')
    $checksums = Join-Path $Folder 'SHA256SUMS.txt'
    if (!(Test-Path -LiteralPath $zip -PathType Leaf) -or !(Test-Path -LiteralPath $checksums -PathType Leaf)) { return $false }
    $sum = (Get-Content -LiteralPath (Get-BuildItem $checksums).FullName -Raw).Trim()
    return $sum -eq ($ExpectedHash + '  ' + $Name + '.zip') -and
        (Get-FileHash -LiteralPath (Get-BuildItem $zip).FullName -Algorithm SHA256).Hash -eq $ExpectedHash
}

function Test-ArtifactTree($Item, [bool]$UnderData = $false) {
    if ($Item.Attributes -band [IO.FileAttributes]::ReparsePoint) { return $false }
    if (!$Item.PSIsContainer) {
        return !$UnderData -and $Item.Name -notmatch '^(codex-model\.json|_student\.json|_exam_.*|_quiz_.*|_describe\.txt)$'
    }
    $underPrivateFolder = $UnderData -or $Item.Name -in @('מבחנים', 'תלמידים', 'נסיונות', '_drafts', '_materials')
    foreach ($child in Get-ChildItem -LiteralPath $Item.FullName -Force) {
        if (!(Test-ArtifactTree $child $underPrivateFolder)) { return $false }
    }
    return $true
}

$latestName = 'CuriousCatLearning-' + $versionText + '-windows-x64'
$latestHash = Get-ReleaseHash $latest $versionText
if (!$latestHash -or !(Test-Package (Join-Path $latest 'Packages') $latestName $latestHash)) {
    throw 'Keep the release artifacts until the latest public download and local ZIP have been verified.'
}

Add-Type -AssemblyName Microsoft.VisualBasic
$running = @(Get-CimInstance Win32_Process | ForEach-Object { $_.ExecutablePath } | Where-Object { $_ })

function Move-ArtifactToRecycleBin([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) { return }
    $item = Get-BuildItem $Path
    $fullPath = $item.FullName
    $prefix = $fullPath + [IO.Path]::DirectorySeparatorChar
    if (@($running | Where-Object { $_ -eq $fullPath -or $_.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase) }).Count) {
        Write-Warning "Kept an artifact with an application still running: $fullPath"
        return
    }
    if (!(Test-ArtifactTree $item)) {
        Write-Warning "Kept an artifact containing study or student data, model settings, or a filesystem link: $fullPath"
        return
    }
    if ($PSCmdlet.ShouldProcess($fullPath, 'Send release artifact to the Recycle Bin')) {
        if ($item.PSIsContainer) {
            [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory($fullPath, 'OnlyErrorDialogs', 'SendToRecycleBin', 'ThrowException')
        } else {
            [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteFile($fullPath, 'OnlyErrorDialogs', 'SendToRecycleBin', 'ThrowException')
        }
    }
}

foreach ($reportName in @('tests.txt', 'app-update-check.json')) {
    $report = Join-Path $latest ('Source\Build\' + $reportName)
    $retained = Join-Path $latest $reportName
    if ((Test-Path -LiteralPath $report -PathType Leaf) -and !(Test-Path -LiteralPath $retained)) {
        $sourceReport = (Get-BuildItem $report).FullName
        if ($PSCmdlet.ShouldProcess($retained, 'Preserve release verification report')) { [IO.File]::Copy($sourceReport, $retained) }
    }
}

foreach ($directory in Get-ChildItem -LiteralPath $buildRoot -Directory -Filter 'Release-v*') {
    if ($directory.Name -notmatch ('\ARelease-v(' + $versionPattern + ')\z') -or ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) { continue }
    $releaseVersion = $Matches[1]
    if ([version]$releaseVersion -gt $latestVersion) { continue }
    $hash = Get-ReleaseHash $directory.FullName $releaseVersion
    if (!$hash) { continue }

    $name = 'CuriousCatLearning-' + $releaseVersion + '-windows-x64'
    $packages = Join-Path $directory.FullName 'Packages'
    foreach ($relativePath in @('Source', 'LocalBuild', 'protected-before.json', 'staged-source.zip', ('Packages\' + $name))) {
        Move-ArtifactToRecycleBin (Join-Path $directory.FullName $relativePath)
    }
    if ([version]$releaseVersion -lt $latestVersion -and (Test-Package $packages $name $hash)) {
        Move-ArtifactToRecycleBin (Join-Path $packages ($name + '.zip'))
        Move-ArtifactToRecycleBin (Join-Path $packages 'SHA256SUMS.txt')
    }
}
