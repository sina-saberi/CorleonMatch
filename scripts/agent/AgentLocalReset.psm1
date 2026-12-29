function Reset-AgentLocalData {
    [CmdletBinding(SupportsShouldProcess)]
    param(
        [Parameter(Mandatory)]
        [ValidateSet('Release', 'Debug')]
        [string]$Mode
    )

    $ErrorActionPreference = 'Stop'
    $localAppData = [Environment]::GetFolderPath('LocalApplicationData')
    if (-not $localAppData) { throw 'Windows Local AppData is unavailable.' }

    $agentPath = Join-Path $localAppData 'CorleonMatch'
    if (-not (Test-Path -LiteralPath $agentPath)) {
        Write-Host 'No local Agent data was found.'
        return
    }

    $agentDirectory = Get-Item -LiteralPath $agentPath -Force
    if (-not $agentDirectory.PSIsContainer -or ($agentDirectory.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected an ordinary Agent directory at $agentPath."
    }

    # Both builds use these preferences and fall back to Data when storage-path.txt is absent.
    $names = @('Data', 'Logs', 'backend-url.txt', 'game-path.txt', 'language.txt', 'session.dat', 'storage-path.txt')
    if ($Mode -eq 'Release') { $names += 'Data-Production' }
    $items = @(Get-ChildItem -LiteralPath $agentPath -Force | Where-Object {
        $_.Name -in $names -or $_.Name -match '^(session-|storage-path-|backend-url\.txt\.)[0-9a-f]{32}\.tmp$'
    })
    if (-not $items) {
        Write-Host "No local Agent data was found for $Mode."
        return
    }

    $storagePreference = $items | Where-Object Name -eq 'storage-path.txt'
    if ($storagePreference -and -not $storagePreference.PSIsContainer -and
        -not ($storagePreference.Attributes -band [IO.FileAttributes]::ReparsePoint) -and
        $storagePreference.Length -le 32768) {
        $configuredPath = [IO.File]::ReadAllText($storagePreference.FullName).Trim().Trim('"').TrimEnd('\', '/')
        $knownPaths = $names | ForEach-Object { Join-Path $agentPath $_ }
        if ($configuredPath -and $configuredPath -notin $knownPaths) {
            Write-Warning 'The saved storage folder is outside this reset. Its contents will stay in place and the Agent will revert to its default storage folder.'
        }
    }

    $target = "$agentPath ($($items.Name -join ', '))"
    if (-not $PSCmdlet.ShouldProcess($target, "Archive $Mode Agent state for a first launch")) { return }

    $instance = [Threading.Mutex]::new($false, 'Local\CorleonMatch.Agent.v1')
    $ownsInstance = $false
    try {
        try { $ownsInstance = $instance.WaitOne(0) }
        catch [Threading.AbandonedMutexException] { $ownsInstance = $true }
        $running = Get-Process -Name '*CorleonMatch.Agent*', 'srcds', 'srcds_win64' -ErrorAction SilentlyContinue
        if (-not $ownsInstance -or $running) {
            throw 'Exit the Agent from its system tray, stop any Agent debug session, and close the dedicated server before resetting.'
        }

        $backupName = 'CorleonMatch-AgentReset-{0}-{1}-{2}' -f $Mode, (Get-Date -Format 'yyyyMMdd-HHmmss'), [Guid]::NewGuid().ToString('N')
        $backup = Join-Path $localAppData $backupName
        New-Item -ItemType Directory -Path $backup | Out-Null
        try {
            foreach ($item in $items) {
                Move-Item -LiteralPath $item.FullName -Destination (Join-Path $backup $item.Name)
            }
        }
        catch {
            throw "Reset stopped. Items already moved are in $backup. Retry after resolving the error. $($_.Exception.Message)"
        }
        Write-Host "$Mode Agent data was reset. Backup: $backup"
    }
    finally {
        if ($ownsInstance) { $instance.ReleaseMutex() }
        $instance.Dispose()
    }
}

Export-ModuleMember -Function Reset-AgentLocalData
