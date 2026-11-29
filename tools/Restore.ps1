[CmdletBinding(SupportsShouldProcess=$true)]
param([Parameter(Mandatory=$true)][string]$BackupDir)
$ErrorActionPreference='Stop'
$backupPath=(Resolve-Path -LiteralPath $BackupDir).Path
$manifest=Get-Content -LiteralPath (Join-Path $backupPath 'manifest.json') -Raw|ConvertFrom-Json
$gamePath=[IO.Path]::GetFullPath($manifest.gameDir)
if(Get-Process -Name 'hmw-mod' -ErrorAction SilentlyContinue){throw 'Close HMW before restoring'}
$prefix=$gamePath.TrimEnd('\','/')+[IO.Path]::DirectorySeparatorChar
$backupPrefix=$backupPath.TrimEnd('\','/')+[IO.Path]::DirectorySeparatorChar
$allowed=@('hmw-mod/zone/hmw_pre_gfx.ff','hmw-mod/user_scripts/mp/lan_admin.gsc','hmw-mod/user_scripts/mp/lan_bots.gsc','hmw-mod/user_scripts/mp/lan_ctf_visuals.gsc','hmw-mod/user_scripts/mp/lan_mapvote.gsc','server.cfg','hmw-mod/zone/user_scripts/mp/lan_admin.gsc','hmw-mod/zone/user_scripts/mp/lan_bots.gsc','hmw-mod/zone/user_scripts/mp/lan_ctf_visuals.gsc','hmw-mod/zone/user_scripts/mp/lan_mapvote.gsc','zone/scripts/mp/spawbot.gsc')
foreach($record in $manifest.files){
 if($record.relative -notin $allowed){throw 'Unexpected path in backup manifest'}
 $target=[IO.Path]::GetFullPath((Join-Path $gamePath $record.relative))
 $source=[IO.Path]::GetFullPath((Join-Path $backupPath $record.relative))
 if(-not $target.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) -or -not $source.StartsWith($backupPrefix,[StringComparison]::OrdinalIgnoreCase)){throw 'Path outside expected directory'}
 if((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $record.sha256){throw ('File changed after installation: '+$target)}
 if($record.existed -and -not (Test-Path -LiteralPath $source)){throw ('Missing backup: '+$source)}
}
if(-not $PSCmdlet.ShouldProcess($gamePath,'Restore HMW LAN Tools backup')){return}
foreach($record in $manifest.files){
 $target=Join-Path $gamePath $record.relative
 if($record.existed){Copy-Item -LiteralPath (Join-Path $backupPath $record.relative) -Destination $target -Force}
 elseif(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Force}
}
Write-Output 'Backup restored. F12 binding was not changed by the installer.'
