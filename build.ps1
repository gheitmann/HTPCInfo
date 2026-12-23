param(
    [string]$MediaPortalPath = "C:\Program Files\Team MediaPortal\MediaPortal",
    [string]$Output = "dist"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$source = Join-Path $root "Source"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$core = Join-Path $MediaPortalPath "Core.dll"
$utils = Join-Path $MediaPortalPath "Utils.dll"
$commonUtils = Join-Path $MediaPortalPath "Common.Utils.dll"
$dialogs = Join-Path $MediaPortalPath "plugins\Windows\Dialogs.dll"
foreach ($file in @($core, $utils, $commonUtils, $dialogs)) { if (-not (Test-Path $file)) { throw "Missing $file" } }
if (-not (Test-Path $Output)) { New-Item -ItemType Directory -Path $Output | Out-Null }
$version = "2.0.17"
$dll = Join-Path $Output "HTPCInfo.dll"
& $csc /nologo /target:library /platform:anycpu /optimize+ /warn:0 "/out:$dll" `
    "/reference:$core" "/reference:$utils" "/reference:$commonUtils" "/reference:$dialogs" `
    /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    /reference:System.ServiceProcess.dll /reference:System.Management.dll /reference:System.Xml.dll `
    "/resource:$root\Resources\PluginIcon.png,HTPCInfo.PluginIcon.png" `
    "/resource:$root\Resources\PluginIconDisabled.png,HTPCInfo.PluginIconDisabled.png" `
    (Join-Path $source "HTPCInfoWindow.cs") `
    (Join-Path $source "SystemInfo.cs") `
    (Join-Path $source "SensorProvider.cs") `
    (Join-Path $source "LhmJson.cs") `
    (Join-Path $source "LhmHttpProvider.cs") `
    (Join-Path $source "TvInfoProvider.cs") `
    (Join-Path $source "HTPCInfoActions.cs") `
    (Join-Path $source "HTPCInfoSettings.cs") `
    (Join-Path $source "HTPCInfoSetupForm.cs") `
    (Join-Path $source "Properties\AssemblyInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
$stage = Join-Path $Output "package"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $stage "Plugins\Windows") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stage "Skins") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stage "Source") -Force | Out-Null
Copy-Item $dll (Join-Path $stage "Plugins\Windows\HTPCInfo.dll")
Copy-Item (Join-Path $root "Skins\*") (Join-Path $stage "Skins") -Recurse -Force
Copy-Item (Join-Path $root "README.md") (Join-Path $stage "README.md")
Copy-Item (Join-Path $root "SKINNING.md") (Join-Path $stage "SKINNING.md")
Copy-Item (Join-Path $root "LICENSE") (Join-Path $stage "LICENSE")
$langStage = Join-Path $stage "language\HTPCInfo"
New-Item -ItemType Directory -Path $langStage -Force | Out-Null
Copy-Item (Join-Path $source "Language\strings_*.xml") $langStage -Force
Copy-Item (Join-Path $source "*.cs") (Join-Path $stage "Source")
Copy-Item (Join-Path $source "Properties\AssemblyInfo.cs") (Join-Path $stage "Source")
$zip = Join-Path $Output "HTPCInfo-$version-AnyCPU.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -CompressionLevel Optimal
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
"$hash  HTPCInfo-$version-AnyCPU.zip" | Set-Content "$zip.sha256" -NoNewline
Write-Host "Built $dll"
Write-Host "Packaged $zip"
Write-Host "SHA256: $hash"
