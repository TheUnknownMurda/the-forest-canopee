# Construit Canopee : le mod, puis le lanceur-installateur qui le contient.
#   .\build.ps1                      trouve le jeu tout seul (Steam)
#   .\build.ps1 -GamePath "D:\...\The Forest"
# Besoin : le SDK .NET (dotnet). Le lanceur se compile avec le compilateur livre avec Windows.
param([string]$GamePath = "")
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

function Find-Game {
    $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { $steam = (Get-ItemProperty "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam" -ErrorAction SilentlyContinue).InstallPath }
    $libs = @()
    if ($steam) {
        $libs += $steam
        $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) { $libs += [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value.Replace("\\", "\") } }
    }
    foreach ($l in $libs) {
        $g = Join-Path $l "steamapps\common\The Forest"
        if (Test-Path (Join-Path $g "TheForest.exe")) { return $g }
    }
    return ""
}

# 1. dossier du jeu, garde dans local.props
$props = Join-Path $root "local.props"
if ($GamePath -eq "" -and (Test-Path $props)) {
    $m = [regex]::Match((Get-Content $props -Raw), "<GamePath>(.*?)</GamePath>")
    if ($m.Success) { $GamePath = $m.Groups[1].Value }
}
if ($GamePath -eq "") { $GamePath = Find-Game }
if (-not (Test-Path (Join-Path $GamePath "TheForest_Data\Managed\Assembly-CSharp.dll"))) { throw "The Forest introuvable. Lance : .\build.ps1 -GamePath <dossier>" }
Set-Content -Path $props -Encoding UTF8 -Value "<Project>`r`n  <PropertyGroup>`r`n    <GamePath>$GamePath</GamePath>`r`n  </PropertyGroup>`r`n</Project>"

# 2. le mod
$bin = Join-Path $root "bin\release"
if (Test-Path $bin) { Remove-Item $bin -Recurse -Force }
& dotnet build (Join-Path $root "src\Canopee\Canopee.csproj") -c Release -v q -nologo -o $bin
if ($LASTEXITCODE -ne 0) { throw "le mod ne compile pas" }

# 3. ce que le lanceur deballe
$lib = Join-Path $root "lib\BepInEx_win_x64"
$pay = Join-Path $root "bin\charge"
if (Test-Path $pay) { Remove-Item $pay -Recurse -Force }
New-Item -ItemType Directory -Force "$pay\BepInEx\plugins\Canopee" | Out-Null
Copy-Item "$lib\winhttp.dll" $pay
Copy-Item -Recurse "$lib\BepInEx\core" "$pay\BepInEx\core"
Remove-Item "$pay\BepInEx\core\*.xml" -ErrorAction SilentlyContinue
Copy-Item "$bin\Canopee.dll" "$pay\BepInEx\plugins\Canopee"
Copy-Item (Join-Path $root "LICENCES.txt"), (Join-Path $root "LGPL-2.1.txt") $pay
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function Zip($dir, $file) {
    for ($i = 0; (Test-Path $file) -and $i -lt 8; $i++) {
        try { Remove-Item $file -Force } catch { Start-Sleep -Milliseconds 500 }   # un antivirus peut le tenir un instant
    }
    $z = [IO.Compression.ZipFile]::Open($file, "Create")
    Get-ChildItem $dir -Recurse -File | ForEach-Object {
        $n = $_.FullName.Substring($dir.Length + 1).Replace("\", "/")
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $n, "Optimal") | Out-Null
    }
    $z.Dispose()
}
$zip = Join-Path $root "bin\charge.zip"
Zip $pay $zip

# 4. le lanceur
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$src = Join-Path $root "src\Lanceur"
$exe = Join-Path $dist "Canopee.exe"
$refs = "System.dll", "System.Core.dll", "System.Xaml.dll", "System.IO.Compression.dll", "System.Windows.Forms.dll", "WPF\WindowsBase.dll", "WPF\PresentationCore.dll", "WPF\PresentationFramework.dll" | ForEach-Object { "/r:" + (Join-Path $fw $_) }
& (Join-Path $fw "csc.exe") /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 "/out:$exe" "/win32icon:$src\canopee.ico" "/win32manifest:$src\app.manifest" "/resource:$zip,charge.zip" "/resource:$src\canopee.ico,canopee.ico" $refs (Get-ChildItem "$src\*.cs" | ForEach-Object { $_.FullName })
if ($LASTEXITCODE -ne 0) { throw "le lanceur ne compile pas" }

# l'installateur est le meme programme : il reconnait son nom
Copy-Item $exe (Join-Path $dist "CanopeeSetup.exe") -Force

# 5. version a poser a la main, pour qui a deja BepInEx 5
$man = Join-Path $root "bin\manuel"
if (Test-Path $man) { Remove-Item $man -Recurse -Force }
New-Item -ItemType Directory -Force "$man\BepInEx\plugins\Canopee" | Out-Null
Copy-Item "$bin\Canopee.dll" "$man\BepInEx\plugins\Canopee"
Zip $man (Join-Path $dist "Canopee-BepInEx.zip")

# 6. empreintes des fichiers publies
$sums = "Canopee-BepInEx.zip", "CanopeeSetup.exe" | ForEach-Object { (Get-FileHash (Join-Path $dist $_) -Algorithm SHA256).Hash.ToLower() + "  " + $_ }
[IO.File]::WriteAllText((Join-Path $dist "SHA256SUMS.txt"), ($sums -join "`n") + "`n")

Get-ChildItem $dist | ForEach-Object { "{0,10:N0}  {1}" -f $_.Length, $_.Name }
