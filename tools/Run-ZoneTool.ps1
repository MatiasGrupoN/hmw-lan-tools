param(
 [Parameter(Mandatory=$true)][string]$Tool,
 [Parameter(Mandatory=$true)][string]$WorkingDir,
 [string[]]$ToolArguments=@(),
 [Parameter(Mandatory=$true)][string]$LogPrefix,
 [int]$TimeoutSeconds=50,
 [string[]]$StdinCommands=@()
)
$ErrorActionPreference='Stop'
$start=[System.Diagnostics.ProcessStartInfo]::new()
$start.FileName=[System.IO.Path]::GetFullPath($Tool)
$start.WorkingDirectory=[System.IO.Path]::GetFullPath($WorkingDir)
foreach($argument in $ToolArguments){$start.ArgumentList.Add($argument)}
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.RedirectStandardInput=$true
$start.RedirectStandardOutput=$true
$start.RedirectStandardError=$true
$process=[System.Diagnostics.Process]::new()
$process.StartInfo=$start
$out=[System.IO.File]::Open([System.IO.Path]::GetFullPath("$LogPrefix-out.log"),[System.IO.FileMode]::Create,[System.IO.FileAccess]::Write,[System.IO.FileShare]::ReadWrite)
$err=[System.IO.File]::Open([System.IO.Path]::GetFullPath("$LogPrefix-err.log"),[System.IO.FileMode]::Create,[System.IO.FileAccess]::Write,[System.IO.FileShare]::ReadWrite)
try {
 $null=$process.Start()
 Write-Output "Started conversion tool PID $($process.Id)"
 $outTask=$process.StandardOutput.BaseStream.CopyToAsync($out)
 $errTask=$process.StandardError.BaseStream.CopyToAsync($err)
 $deadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
 $sent=$false
 while(!$process.WaitForExit(500) -and [DateTime]::UtcNow -lt $deadline){
  $out.Flush()
  if(!$sent -and $StdinCommands.Count -gt 0){
   $readerStream=[System.IO.File]::Open([System.IO.Path]::GetFullPath("$LogPrefix-out.log"),[System.IO.FileMode]::Open,[System.IO.FileAccess]::Read,[System.IO.FileShare]::ReadWrite)
   $reader=[System.IO.StreamReader]::new($readerStream)
   try{$snapshot=$reader.ReadToEnd()}finally{$reader.Dispose()}
   if($snapshot -match 'ZoneTool initialization complete!'){
    foreach($command in $StdinCommands){$process.StandardInput.WriteLine($command)}
    $process.StandardInput.Flush();$sent=$true
   }
  }
 }
 if(!$process.HasExited){
  Write-Output "Timeout after $TimeoutSeconds seconds"
  $process.Kill();$process.WaitForExit()
 }
 $outTask.Wait();$errTask.Wait()
 Write-Output "Tool exit code: $($process.ExitCode)"
}finally{$out.Dispose();$err.Dispose()}
Get-Content -LiteralPath "$LogPrefix-out.log" -Tail 30
Get-Content -LiteralPath "$LogPrefix-err.log" -Tail 10
