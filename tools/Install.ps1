[CmdletBinding(SupportsShouldProcess=$true)]
param(
 [Parameter(Mandatory=$true)][string]$GameDir,
 [Parameter(Mandatory=$true)][string]$UiPackage,
 [switch]$ClientOnly,
 [switch]$InstallConfig
)
$ErrorActionPreference='Stop'
if($ClientOnly -and $InstallConfig){throw 'ClientOnly and InstallConfig cannot be combined'}
$gamePath=(Resolve-Path -LiteralPath $GameDir).Path
$packagePath=(Resolve-Path -LiteralPath $UiPackage).Path
$repoRoot=Split-Path -Parent $PSScriptRoot
if(-not (Test-Path -LiteralPath (Join-Path $gamePath 'hmw-mod.exe'))){throw 'hmw-mod.exe was not found'}
if(Get-Process -Name 'hmw-mod' -ErrorAction SilentlyContinue){throw 'Close HMW before installing'}
$files=@(@{source=$packagePath;relative='hmw-mod/zone/hmw_pre_gfx.ff'})
if(-not $ClientOnly){
 foreach($name in @('lan_admin.gsc','lan_bots.gsc','lan_ctf_visuals.gsc','lan_mapvote.gsc')){
  $files+=@{source=(Join-Path $repoRoot ('scripts/mp/'+$name));relative=('hmw-mod/user_scripts/mp/'+$name)}
  $files+=@{source=(Join-Path $repoRoot ('scripts/mp/'+$name));relative=('hmw-mod/zone/user_scripts/mp/'+$name)}
 }
 $legacy=Join-Path $gamePath 'zone/scripts/mp/spawbot.gsc'
 if(Test-Path -LiteralPath $legacy){
  $old=Get-Content -LiteralPath $legacy -Raw
  if($old.Contains('serverBotFill()') -and $old -match 'spawnBots\s*\(\s*11\s*\)'){
   $files+=@{source=(Join-Path $repoRoot 'compat/spawbot.gsc');relative='zone/scripts/mp/spawbot.gsc'}
  }
 }
 if($InstallConfig){$files+=@{source=(Join-Path $repoRoot 'config/server.example.cfg');relative='server.cfg'}}
}
foreach($file in $files){if(-not (Test-Path -LiteralPath $file.source -PathType Leaf)){throw ('Missing source: '+$file.source)}}
if(-not $PSCmdlet.ShouldProcess($gamePath,'Install HMW LAN Tools and save backups')){return}
$backupDir=Join-Path $gamePath ('hmw-lan-backups/'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $backupDir -Force
$records=@()
foreach($file in $files){
 $target=Join-Path $gamePath $file.relative
 $exists=Test-Path -LiteralPath $target
 $record=@{relative=$file.relative;existed=$exists;sha256=(Get-FileHash -LiteralPath $file.source -Algorithm SHA256).Hash}
 if($exists){$saved=Join-Path $backupDir $file.relative;$null=New-Item -ItemType Directory -Path (Split-Path -Parent $saved) -Force;Copy-Item -LiteralPath $target -Destination $saved}
 $records+=$record
}
$manifest=@{gameDir=$gamePath;files=$records}|ConvertTo-Json -Depth 5
[IO.File]::WriteAllText((Join-Path $backupDir 'manifest.json'),$manifest)
$written=@()
try{
 foreach($file in $files){
  $target=Join-Path $gamePath $file.relative
  $null=New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
  Copy-Item -LiteralPath $file.source -Destination $target -Force
  $written+=$file.relative
  if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $file.source -Algorithm SHA256).Hash){throw ('Hash mismatch '+$file.relative)}
 }
}catch{
 foreach($record in $records){
  if($written -contains $record.relative){
   $target=Join-Path $gamePath $record.relative
   if($record.existed){Copy-Item -LiteralPath (Join-Path $backupDir $record.relative) -Destination $target -Force}
   else{Remove-Item -LiteralPath $target -Force}
  }
 }
 throw
}
Write-Output ('Installed. Backup: '+$backupDir)
Write-Output 'Bind F12 in the game console: bind F12 "toggle lan_admin_request 0 1"'
