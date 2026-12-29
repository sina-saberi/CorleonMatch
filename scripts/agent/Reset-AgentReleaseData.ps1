[CmdletBinding(SupportsShouldProcess)]
param()

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'AgentLocalReset.psm1') -ErrorAction Stop
Reset-AgentLocalData -Mode Release @PSBoundParameters
