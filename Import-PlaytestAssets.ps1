param([string]$Cache = (Join-Path $env:APPDATA 'Unity/Asset Store-5.x'))

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$packages = @{
    Robots = '3D Character Sci-Fi Robots Bundle'
    Aim = 'FPS Shooter Aiming'
    Motion = 'MC Sample - Believable 3D Animations by MoCap Central'
    Weapons = 'Low Poly Weapon Series V 1'
}
$downloads = Get-ChildItem -LiteralPath $Cache -Recurse -File -Filter '*.unitypackage'
$stage = Join-Path $root ('Builds/LocalAssetImport-' + [guid]::NewGuid().ToString('N'))
foreach ($kind in $packages.Keys) {
    $package = $downloads | Where-Object BaseName -eq $packages[$kind] | Select-Object -First 1
    if (!$package) { throw "Download $($packages[$kind]) in Unity Package Manager first." }
    $folder = Join-Path $stage $kind
    New-Item -ItemType Directory -Force $folder | Out-Null
    tar -xf $package.FullName -C $folder
    if ($LASTEXITCODE -ne 0) { throw "Could not extract $($package.Name)." }
}

$localStore = 'Assets/Format/Resources/LocalStore'
$assets = @{}
$queue = [Collections.Generic.Queue[object]]::new()
Get-ChildItem -LiteralPath $stage -Recurse -File -Filter pathname | ForEach-Object {
    $source = Join-Path $_.DirectoryName 'asset'
    $meta = "$source.meta"
    if (!(Test-Path -LiteralPath $source -PathType Leaf) -or !(Test-Path -LiteralPath $meta)) { return }
    $path = ([IO.File]::ReadAllText($_.FullName) -split '[\x00\r\n]')[0]
    $id = [regex]::Match([IO.File]::ReadAllText($meta), '(?m)^guid: ([a-f0-9]{32})').Groups[1].Value
    if (!$id) { return }
    $entry = @{ Source = $source; Path = $path; Id = $id }
    $assets[$id] = $entry
    if ($path -match 'Robots Bundle/Prefabs/(Catherine|Paperman)\.prefab$') {
        $entry.Path = "$localStore/Robots/$($Matches[1]).prefab"
    } elseif ($path -match '/Weapon_PreSet/(AR_W|AR_X|Pistol_R)_PreSet\.prefab$') {
        $entry.Path = "$localStore/Weapons/$($Matches[1]).prefab"
    } elseif ($path -match '(Swagger_NoRM|Stand_Idle_03_LookAround|InjuredBelly_DropToFloor|InjuredBelly_Loco_Walk_Fwd_NoRM)\.FBX$') {
        $entry.Path = "$localStore/Motion/$([IO.Path]::GetFileName($path))"
    } elseif ($path -notmatch '/(rig_MCUnity\.fbx|AnimToolkitLib\.cs|TargetAimData\.cs)$' -and
              $path -notmatch 'Robots Bundle/Materials/URP/') {
        return
    }
    $queue.Enqueue($entry)
}

$seen = [Collections.Generic.HashSet[string]]::new()
while ($queue.Count) {
    $asset = $queue.Dequeue()
    if (!$seen.Add($asset.Id)) { continue }
    if ($asset.Path -notmatch '^Assets/' -or $asset.Path -match '(^|/)\.\.(/|$)') { throw "Invalid asset path: $($asset.Path)" }
    $destination = Join-Path $root $asset.Path
    New-Item -ItemType Directory -Force (Split-Path $destination) | Out-Null
    Copy-Item -LiteralPath $asset.Source -Destination $destination
    Copy-Item -LiteralPath "$($asset.Source).meta" -Destination "$destination.meta"
    if ($asset.Path -match '\.(prefab|mat)$') {
        foreach ($match in [regex]::Matches([IO.File]::ReadAllText($asset.Source), 'guid: ([a-f0-9]{32})')) {
            $id = $match.Groups[1].Value
            if ($assets.ContainsKey($id)) { $queue.Enqueue($assets[$id]) }
        }
    }
}
$materials = Join-Path $root 'Assets/Same Gev Dudios/Sci-Fi Robots Bundle/Materials'
$prefabs = Get-ChildItem -LiteralPath (Join-Path $root "$localStore/Robots") -Filter '*.prefab'
foreach ($material in (Get-ChildItem -LiteralPath (Join-Path $materials 'URP') -Filter '*.mat')) {
    $sourceMeta = Join-Path $materials "SRP/$($material.Name).meta"
    if (!(Test-Path -LiteralPath $sourceMeta)) { continue }
    $old = (Select-String -LiteralPath $sourceMeta -Pattern '^guid: ').Line.Substring(6)
    $new = (Select-String -LiteralPath "$($material.FullName).meta" -Pattern '^guid: ').Line.Substring(6)
    foreach ($prefab in $prefabs) {
        $data = [IO.File]::ReadAllText($prefab.FullName)
        if ($data.Contains($old)) { [IO.File]::WriteAllText($prefab.FullName, $data.Replace($old, $new)) }
    }
}
Write-Output "Prepared $($seen.Count) local playtest assets. Refresh Unity before building."
