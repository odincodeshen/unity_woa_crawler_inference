[CmdletBinding()]
param(
    [string]$Player = (Join-Path (Split-Path $PSScriptRoot -Parent) 'Build-Crawler-ARM64\CrawlerTutorial.exe'),
    [string]$ResultsRoot = (Join-Path (Split-Path $PSScriptRoot -Parent) 'TestResults\Crawler'),
    [ValidateSet('walking','viewer','batch','ground','route')][string]$Mode = 'walking',
    [switch]$Capture
)

$ErrorActionPreference = 'Stop'
if ($Capture -and $Mode -in 'batch','ground') { throw 'Use walking, route or viewer for a scene capture.' }

$Player = (Resolve-Path -LiteralPath $Player).Path
$bytes = [IO.File]::ReadAllBytes($Player)
$offset = [BitConverter]::ToInt32($bytes,0x3c)
if ([BitConverter]::ToUInt32($bytes,$offset) -ne 0x4550 -or [BitConverter]::ToUInt16($bytes,$offset+4) -ne 0xAA64) {
    throw 'Expected an ARM64 Player executable.'
}

$runId = [Guid]::NewGuid().ToString('N')
$run = (New-Item -ItemType Directory -Path (Join-Path $ResultsRoot $runId)).FullName
Write-Output "Evidence: $run"
$report = Join-Path $run 'crawler-report.json'
$viewerReport = Join-Path $run 'viewer-report.json'
$batchReport = Join-Path $run 'batch-report.json'
$log = Join-Path $run 'player.log'
$trace = Join-Path $run 'trace.csv'
$scene = Join-Path $run 'scene.png'
$flags = "-batchmode -run-id $runId " + ('-logFile "{0}"' -f $log)
if ($Mode -eq 'batch') {
    $flags += ' -crawler-batch-selftest -batch-report "{0}"' -f $batchReport
} elseif ($Mode -eq 'route') {
    $flags += ' -crawler-route-selftest -report "{0}"' -f $report
    if ($Capture) { $flags += ' -capture "{0}"' -f $scene }
} else {
    $flags += ' -report "{0}" -trace "{1}"' -f $report,$trace
    if ($Mode -eq 'viewer') {
        $flags += ' -crawler-ui-selftest -ui-report "{0}"' -f $viewerReport
    } else {
        $flags += ' -crawler-selftest'
        if ($Mode -eq 'ground') { $flags += ' -crawler-inject-ground' }
    }
    if ($Capture) { $flags += ' -capture "{0}"' -f $scene }
}
$started = [DateTime]::UtcNow
Set-Content -LiteralPath (Join-Path $run 'launch-utc.txt') -Value $started.ToString('o')
Set-Content -LiteralPath (Join-Path $run 'arguments.txt') -Value $flags
$process = Start-Process -FilePath $Player -ArgumentList $flags -WindowStyle Hidden -PassThru
$limit = if ($Mode -eq 'batch') { 480000 } else { 200000 }
if (!$process.WaitForExit($limit)) {
    $process.Kill()
    throw "Player timeout. Evidence: $run"
}
$exitCode = $process.ExitCode
Set-Content -LiteralPath (Join-Path $run 'exit-code.txt') -Value $exitCode
$expectedExit = if ($Mode -eq 'ground') { 1 } else { 0 }
if ($exitCode -ne $expectedExit) { throw "Unexpected exit $exitCode. Inspect $log" }

function Read-CrawlerTestReport([string]$Path, [string]$Expected, [string]$Marker) {
    if ((Get-Item -LiteralPath $Path).LastWriteTimeUtc -lt $started) { throw "Stale report in $run" }
    $record = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    if ($record.result -ne $Expected -or $record.runId -ne $runId -or
        !(Select-String -LiteralPath $log -SimpleMatch $Marker -Quiet)) {
        throw "Inconsistent report or missing completion marker. Inspect $Path"
    }
    return $record
}

if ($Mode -eq 'route') {
    $r = Read-CrawlerTestReport $report 'PASS' 'CRAWLER_ROUTE_PASS'
    if ($r.architecture -ne 'Arm64' -or $r.single.reached -ne 1 -or $r.challenge.reached -ne 5 -or
        $r.sdkAtStart -ne $r.sdkAtFinish -or $r.challenge.unexpectedResets -ne 0) {
        throw "Route checks failed. Inspect $report"
    }
    if ($Capture -and (Get-Item -LiteralPath $scene).Length -eq 0) { throw 'Missing route capture.' }
    Write-Output "ARM64 routes PASS. 60 units and 5 x 25 units. No resets between goals."
    return
}

if ($Mode -eq 'batch') {
    $b = Read-CrawlerTestReport $batchReport 'PASS' 'CRAWLER_BATCH_PASS'
    if ($b.architecture -ne 'Arm64' -or $b.completed -ne 40 -or $b.trials.Count -ne 40 -or
        $b.successes + $b.timeouts -ne 40 -or $b.failures -ne 0 -or $b.unexpectedResets -ne 0) {
        throw "Batch stability check failed. Inspect $batchReport"
    }
    Write-Output "ARM64 batch PASS. Goals $($b.successes), timeouts $($b.timeouts), walking $($b.qualifiedWalking)/40."
    return
}

if ($Mode -eq 'ground') {
    $negative = Read-CrawlerTestReport $report 'FAIL' 'CRAWLER_FAIL'
    if ($negative.episodeOutcome -ne 'FAILED' -or !$negative.contactedBodyPart -or
        $negative.failuresDuringCheck -ne 1 -or $negative.unexpectedResets -ne 0 -or
        !(Select-String -LiteralPath $log -SimpleMatch 'CRAWLER_SYNTHETIC_GROUND_FIXTURE' -Quiet)) {
        throw "Missing physical failure evidence. Inspect $report"
    }
    Write-Output "Ground fixture PASS. Expected FAIL for $($negative.contactedBodyPart) contact, exit 1."
    return
}

if ($Mode -eq 'viewer') {
    $ui = Read-CrawlerTestReport $viewerReport 'PASS' 'CRAWLER_UI_PASS'
    if ($ui.checks.Count -lt 27) { throw "Incomplete viewer checks. Inspect $viewerReport" }
    Write-Output "Viewer PASS. $($ui.checks.Count) checks."
}
if ($Capture -and (Get-Item -LiteralPath $scene).Length -eq 0) { throw 'Missing scene capture.' }

$walk = Read-CrawlerTestReport $report 'PASS' 'CRAWLER_PASS'
$m = $walk.metrics[0]
if ($walk.processArchitecture -ne 'Arm64' -or $walk.actualBackend -ne 'CPU' -or
    $walk.inferenceObserved -ne $true -or $walk.agents -ne 1 -or $walk.metrics.Count -ne 1 -or
    $m.model -notmatch '^Crawler' -or $m.observations -ne 32 -or $m.actions -ne 20 -or
    $m.joints -ne 8 -or $m.dynamicBodies -ne 9 -or $m.minimumSolverIterations -lt 12 -or
    $m.minimumSolverVelocityIterations -lt 12 -or $m.actionChanges -lt 20 -or
    $walk.walkingAgents -ne 1 -or $walk.unexpectedResets -ne 0 -or $walk.failuresDuringCheck -ne 0 -or
    ($walk.simulatedSeconds -lt 20 -and $walk.episodeOutcome -ne 'SUCCESS')) {
    throw "ARM64, policy or walking checks failed. Inspect $report"
}
Write-Output "ARM64 CPU inference PASS. Walking PASS. Episode outcome $($walk.episodeOutcome)."
