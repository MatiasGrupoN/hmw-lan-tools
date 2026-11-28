[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$ZoneTool,
 [Parameter(Mandatory=$true)][string]$Workspace,
 [Parameter(Mandatory=$true)][string]$Dump
)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path -Parent $PSScriptRoot
$workspacePath=(Resolve-Path -LiteralPath $Workspace).Path
$toolPath=(Resolve-Path -LiteralPath $ZoneTool).Path
& node (Join-Path $PSScriptRoot 'prepare-ui-build.mjs') --dump $Dump --workspace $workspacePath
if($LASTEXITCODE -ne 0){throw 'Prepare failed'}
function Invoke-CheckedTool($label,$arguments,$commands){
 $parameters=@{Tool=$toolPath;WorkingDir=$workspacePath;ToolArguments=$arguments;LogPrefix=(Join-Path $workspacePath ('hmw-lan-'+$label));TimeoutSeconds=90}
 if($commands){$parameters.StdinCommands=$commands}
 $result=& (Join-Path $PSScriptRoot 'Run-ZoneTool.ps1') @parameters
 $result | Write-Output
 if(-not ($result -match '^Tool exit code: 0$')){throw ('ZoneTool failed: '+$label)}
}
Invoke-CheckedTool 'build' @('-unbuffered-io') @('buildzone hmw_pre_gfx','quit')
$built=Join-Path $workspacePath 'zone/hmw_pre_gfx.ff'
$loadPath=Join-Path $workspacePath 'hmw_pre_gfx.ff'
if(Test-Path -LiteralPath $loadPath){Copy-Item -LiteralPath $loadPath -Destination ($loadPath+'.backup-'+[guid]::NewGuid().ToString('N'))}
Copy-Item -LiteralPath $built -Destination $loadPath -Force
Invoke-CheckedTool 'verify' @('-unbuffered-io','-verifyzone','hmw_pre_gfx') @()
Invoke-CheckedTool 'roundtrip' @('-unbuffered-io') @('dumpzone h1 hmw_pre_gfx','quit')
& node (Join-Path $PSScriptRoot 'verify-ui-build.mjs') $workspacePath
if($LASTEXITCODE -ne 0){throw 'Roundtrip failed: no package exported'}
$outputDir=Join-Path $repoRoot 'build'
$null=New-Item -ItemType Directory -Path $outputDir -Force
Copy-Item -LiteralPath $built -Destination (Join-Path $outputDir 'hmw_pre_gfx.ff') -Force
Write-Output 'Build ready in build/hmw_pre_gfx.ff'
