[CmdletBinding()]
param([switch]$RunTests,[string]$MapImageDir)
$ErrorActionPreference='Stop'
$sourceDir=$PSScriptRoot
$version='0.1.1-preview'
$outputDir=Join-Path (Split-Path -Parent $sourceDir) ('dist/HMW-LAN-Console-'+$version)
$null=New-Item -ItemType Directory -Path $outputDir -Force
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw 'Se necesita .NET Framework 4.8 para Windows de 64 bits.'}
$references=@('/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xml.dll','/r:System.Security.dll')
$exe=Join-Path $outputDir ('HMW-LAN-Console-'+$version+'.exe')
& $compiler /nologo /utf8output /optimize+ /platform:x64 /target:winexe ('/out:'+$exe) @references (Join-Path $sourceDir 'Core.cs') (Join-Path $sourceDir 'App.cs')
if($LASTEXITCODE -ne 0){throw 'Falló la compilación'}
Copy-Item -LiteralPath (Join-Path $sourceDir 'LEEME.txt') -Destination $outputDir -Force
if($MapImageDir){
 $imageDir=(Resolve-Path -LiteralPath $MapImageDir).Path
 $destination=Join-Path $outputDir 'MapImages';$null=New-Item -ItemType Directory -Path $destination -Force
 Get-ChildItem -LiteralPath $imageDir -File | Where-Object {$_.Name -match '^mp_[a-z0-9_]+\.(jpg|png|jpeg|bmp)$' -or $_.Name -eq 'LEEME.txt'} | ForEach-Object {Copy-Item -LiteralPath $_.FullName -Destination $destination -Force}
}
if($RunTests){
 $testDir=Join-Path (Split-Path -Parent $sourceDir) 'build/external-console'
 $null=New-Item -ItemType Directory -Path $testDir -Force
 $testExe=Join-Path $testDir 'ConsoleTests.exe'
 & $compiler /nologo /utf8output /platform:x64 /target:exe ('/out:'+$testExe) @references (Join-Path $sourceDir 'Core.cs') (Join-Path $sourceDir 'Tests.cs')
 if($LASTEXITCODE -ne 0){throw 'Falló la compilación de pruebas'}
 & $testExe $testDir
 if($LASTEXITCODE -ne 0){throw 'Fallaron las pruebas'}
 $previewDir=Join-Path $testDir 'previews'
 $process=Start-Process -FilePath $exe -ArgumentList @('--preview',('"'+$previewDir+'"')) -WindowStyle Hidden -PassThru -Wait
 if($process.ExitCode -ne 0){throw 'Falló la vista previa'}
}
$hash=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $outputDir 'SHA256SUMS.txt'),$hash+'  '+[IO.Path]::GetFileName($exe)+[Environment]::NewLine)
Write-Output ('Generado: '+$exe)
