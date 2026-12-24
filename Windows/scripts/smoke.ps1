param([Parameter(Mandatory)][string]$Exe, [int]$Pages = 17)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

$dir = Join-Path (Get-Location) 'smoke\Claudestrap'
New-Item -ItemType Directory -Force $dir | Out-Null
Copy-Item $Exe "$dir\Claudestrap.exe" -Force
$failed = @(); $seen = @()

function Test-Start([string]$name, [string[]]$arguments, [int]$page) {
    Remove-Item "$dir\*.json", "$dir\*.bak", "$dir\Logs\*" -Force -ErrorAction SilentlyContinue
    Set-Content "$dir\State.json" "{`"LastPage`":$page}"
    Set-Content "$dir\AppSettings.json" '{"CheckForUpdates":false,"VoidRPC":false}'

    $opt = @{ FilePath = "$dir\Claudestrap.exe"; PassThru = $true }
    if ($arguments) { $opt.ArgumentList = $arguments }
    $p = Start-Process @opt

    for ($i = 0; $i -lt 90 -and -not $p.HasExited -and $p.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 500; $p.Refresh() }
    Start-Sleep 4

    $log = Get-Content "$dir\Logs\*.log" -Raw -ErrorAction SilentlyContinue | Out-String
    $text = ''
    if ($p.HasExited) { $script:failed += "${name}: exited with $($p.ExitCode)" }
    elseif ($p.MainWindowHandle -eq 0) { $script:failed += "${name}: no window" }
    else {
        $root = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
        $cond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Text)
        $all = $root.FindAll('Descendants', $cond)
        $text = (@($all | ForEach-Object { $_.Current.Name } | Where-Object { $_ }) | Select-Object -Last 3) -join ' / '
        $script:seen += "${name}: $($all.Count) texts, $text"
    }
    if ($log -match '(?m)^.*(An exception occurred|FinalizeExceptionHandling).*(\r?\n.*){0,6}') { $script:failed += "${name}: $($Matches[0])" }
    if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit() }
}

Test-Start 'launch menu' @() 0
foreach ($n in 0..($Pages - 1)) { Test-Start "settings $n" @('-settings') $n }

Write-Host "::notice title=Start check::$(($seen -join '%0A'))"
if ($failed) {
    Write-Host "::error title=Start check::$((($failed -join '%0A') -replace '\r?\n', '%0A'))"
    exit 1
}
