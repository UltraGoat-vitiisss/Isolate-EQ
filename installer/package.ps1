$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet publish src/IsolateEQ -c Release -r win-x64 --self-contained true -o dist/windows-x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$target = 'dist/windows-x64'
Copy-Item LICENSE,NAudio-LICENSE.txt,THIRD-PARTY-NOTICES.md,README.md,README.fr.md -Destination $target
Copy-Item docs,Examples -Recurse -Destination $target -Force
New-Item -ItemType Directory -Force "$target/notices" | Out-Null
$versionInfo = (Get-Content "$target/IsolateEQ.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks
$runtimeVersion = ($versionInfo | Where-Object name -eq 'Microsoft.NETCore.App').version
$desktopVersion = ($versionInfo | Where-Object name -eq 'Microsoft.WindowsDesktop.App').version
$packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
Copy-Item "$packages/microsoft.netcore.app.runtime.win-x64/$runtimeVersion/LICENSE.TXT" "$target/notices/dotnet-runtime-LICENSE.txt"
Copy-Item "$packages/microsoft.netcore.app.runtime.win-x64/$runtimeVersion/THIRD-PARTY-NOTICES.TXT" "$target/notices/dotnet-runtime-THIRD-PARTY-NOTICES.txt"
Copy-Item "$packages/microsoft.windowsdesktop.app.runtime.win-x64/$desktopVersion/LICENSE" "$target/notices/dotnet-desktop-LICENSE.txt"
$hostNotice = "$packages/microsoft.netcore.app.host.win-x64/$runtimeVersion/THIRD-PARTY-NOTICES.TXT"
$runtimeNotice = "$packages/microsoft.netcore.app.runtime.win-x64/$runtimeVersion/THIRD-PARTY-NOTICES.TXT"

if (Test-Path -LiteralPath $hostNotice) {
    Copy-Item $hostNotice "$target/notices/dotnet-host-THIRD-PARTY-NOTICES.txt"
} elseif ($runtimeVersion -eq '10.0.16' -and (Get-FileHash $runtimeNotice -Algorithm SHA256).Hash -eq '30223B42688D7BD349B4DCF0008EE14B4F2364A6A7FC504EE2E4276F873C7E20') {
    Copy-Item $runtimeNotice "$target/notices/dotnet-host-THIRD-PARTY-NOTICES.txt"
} else {
    throw 'Unable to locate verified .NET host third-party notices.'
}
# Preserve the original official donationware ZIP byte-for-byte; never repackage its files.
$vendor = 'installer/vendor/VBCABLE_Driver_Pack46.zip'
$expected = 'BC44E8974191A5A2427D6C979E2DAB08DBB09925F3F435DFA2F0BA3E45B6EB90'
New-Item -ItemType Directory -Force 'installer/vendor' | Out-Null
if (-not (Test-Path -LiteralPath $vendor)) {
    Invoke-WebRequest -Uri 'https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip' -OutFile $vendor
}
if ((Get-FileHash -LiteralPath $vendor -Algorithm SHA256).Hash -ne $expected) {
    throw 'VB-CABLE archive hash differs. Verify the official package before updating the pinned version/hash.'
}
Push-Location installer
try {
    & "${env:ProgramFiles(x86)}\NSIS\makensis.exe" IsolateEQ.nsi
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally { Pop-Location }
Get-FileHash dist/IsolateEQ-Setup-0.4.0-beta.4-x64.exe -Algorithm SHA256 | Format-List | Out-File dist/SHA256.txt


v