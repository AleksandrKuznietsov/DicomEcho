<#
.SYNOPSIS
    Публикация DicomEcho для win-x64: Native AOT, один исполняемый файл.

.DESCRIPTION
    Требуется Visual Studio 2022+ или Build Tools с workload "Desktop development with C++".
    Результат: <artifacts>\win-x64\DicomEcho.exe и <artifacts>\DicomEcho-<version>-win-x64.exe (+ .sha256),
    где <artifacts> — $env:DICOMECHO_ARTIFACTS или artifacts\ в корне репозитория.

.PARAMETER Version
    Версия сборки (по умолчанию — из Directory.Build.props).
#>
param([string]$Version = "")

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Rid = "win-x64"
$Artifacts = if ($env:DICOMECHO_ARTIFACTS) { $env:DICOMECHO_ARTIFACTS } else { Join-Path $Root "artifacts" }
Set-Location $Root

if (-not $Version) {
    $Version = (dotnet msbuild src/DicomEcho/DicomEcho.csproj -getProperty:Version).Trim()
}

Write-Host "==> Publishing DicomEcho $Version ($Rid)"
dotnet publish src/DicomEcho/DicomEcho.csproj -p:PublishProfile=$Rid -p:Version=$Version "-p:DicomEchoArtifactsDir=$Artifacts/" -nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$PublishDir = Join-Path $Artifacts $Rid
$Files = @(Get-ChildItem $PublishDir)
if ($Files.Count -ne 1 -or $Files[0].Name -ne "DicomEcho.exe") {
    throw "Expected exactly one file 'DicomEcho.exe' in $PublishDir, found: $($Files.Name -join ', ')"
}
$Exe = $Files[0].FullName

Write-Host "==> Self-test"
# GUI-приложение (WinExe): ждём завершения и забираем вывод через файл.
$Log = Join-Path ([IO.Path]::GetTempPath()) "dicomecho-selftest-$PID.txt"
$Process = Start-Process -FilePath $Exe -ArgumentList "--self-test" -Wait -PassThru -NoNewWindow -RedirectStandardOutput $Log
Get-Content $Log | Write-Host
Remove-Item $Log
if ($Process.ExitCode -ne 0) { throw "Self-test failed (exit code $($Process.ExitCode))" }

$Artifact = Join-Path $Artifacts "DicomEcho-$Version-$Rid.exe"
Copy-Item $Exe $Artifact -Force
$Hash = (Get-FileHash $Artifact -Algorithm SHA256).Hash.ToLowerInvariant()
# LF и без BOM — чтобы файл проверялся `sha256sum -c` на Linux.
[IO.File]::WriteAllText("$Artifact.sha256", "$Hash  $(Split-Path -Leaf $Artifact)`n")

Write-Host "==> Done"
Write-Host ("    {0} ({1:N1} MB)" -f $Artifact, ((Get-Item $Artifact).Length / 1MB))
