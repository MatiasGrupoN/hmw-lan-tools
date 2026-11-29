[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$UiPackage,
 [switch]$RunTests
)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$sourceDir=Join-Path $repoRoot 'installer'
$buildDir=Join-Path $repoRoot 'build/installer'
$outputDir=Join-Path $repoRoot 'dist'
$null=New-Item -ItemType Directory -Path $buildDir -Force
$null=New-Item -ItemType Directory -Path $outputDir -Force
$uiPath=(Resolve-Path -LiteralPath $UiPackage).Path
[xml]$compatibility=Get-Content -LiteralPath (Join-Path $sourceDir 'compatibility.xml') -Raw
if((Get-FileHash -LiteralPath $uiPath -Algorithm SHA256).Hash -ne $compatibility.compatibility.uiSha256){throw 'El paquete UI no coincide con la version de compatibilidad. Revisar y actualizar compatibility.xml antes de generar otra version.'}
$compiler=Join-Path ([Environment]::GetFolderPath('Windows')) 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if(-not (Test-Path -LiteralPath $compiler)){throw 'Se necesita el compilador de .NET Framework 4.x para Windows (csc.exe).'}
$payload=@{
 boot=$uiPath
 admin=(Join-Path $repoRoot 'scripts/mp/lan_admin.gsc')
 bots=(Join-Path $repoRoot 'scripts/mp/lan_bots.gsc')
 flags=(Join-Path $repoRoot 'scripts/mp/lan_ctf_visuals.gsc')
 votes=(Join-Path $repoRoot 'scripts/mp/lan_mapvote.gsc')
 config=(Join-Path $sourceDir 'default-server.cfg')
 legacybots=(Join-Path $repoRoot 'compat/spawbot.gsc')
}
$resources=@()
foreach($name in ($payload.Keys|Sort-Object)){
 $inputFile=$payload[$name]
 $compressed=Join-Path $buildDir ($name+'.gz')
 $output=[IO.File]::Create($compressed)
 try{
  $zip=[IO.Compression.GZipStream]::new($output,[IO.Compression.CompressionMode]::Compress,$true)
  try{$bytes=[IO.File]::ReadAllBytes($inputFile);$zip.Write($bytes,0,$bytes.Length)}finally{$zip.Dispose()}
 }finally{$output.Dispose()}
 $element=$compatibility.CreateElement('file')
 $element.SetAttribute('name',$name)
 $element.SetAttribute('sha256',(Get-FileHash -LiteralPath $inputFile -Algorithm SHA256).Hash.ToLowerInvariant())
 $null=$compatibility.compatibility.AppendChild($element)
 $resources+=('/resource:'+$compressed+',Payload.'+$name)
}
$packageManifest=Join-Path $buildDir 'package.xml'
$compatibility.Save($packageManifest)
$resources+=('/resource:'+$packageManifest+',Payload.Manifest')
$sources=@((Join-Path $sourceDir 'Core.cs'),(Join-Path $sourceDir 'Program.cs'),(Join-Path $sourceDir 'AssemblyInfo.cs'))
$references=@('/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xml.dll','/r:System.Xml.Linq.dll')
$version=[string]$compatibility.compatibility.version
if($version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:-[A-Za-z0-9.-]+)?$'){throw 'Version de paquete no valida'}
$executable=Join-Path $outputDir ('HMW-LAN-Tools-Setup-'+$version+'.exe')
& $compiler /nologo /utf8output /optimize+ /platform:x64 /target:winexe /main:HmwLanInstaller.Program ('/win32manifest:'+(Join-Path $sourceDir 'app.manifest')) ('/out:'+$executable) @references @resources @sources
if($LASTEXITCODE -ne 0){throw 'No se pudo compilar el instalador'}
if($RunTests){
 $testExe=Join-Path $buildDir 'InstallerTests.exe'
 & $compiler /nologo /utf8output /platform:x64 /target:exe /main:HmwLanInstaller.Tests ('/out:'+$testExe) @references @resources @sources (Join-Path $sourceDir 'Tests.cs')
 if($LASTEXITCODE -ne 0){throw 'No se pudieron compilar las pruebas'}
 & $testExe
 if($LASTEXITCODE -ne 0){throw 'Fallaron las pruebas del instalador'}
}
$hash=(Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $outputDir 'SHA256SUMS.txt'),($hash+'  '+[IO.Path]::GetFileName($executable)+[Environment]::NewLine))
Write-Output ('Instalador generado: '+$executable)
Write-Output ('SHA256: '+$hash)
