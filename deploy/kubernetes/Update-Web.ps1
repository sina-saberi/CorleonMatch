[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]*@[A-Za-z0-9][A-Za-z0-9.-]*$')]
    [string]$SshTarget = 'sina@192.168.0.219',
    [switch]$IncludeWorkingTree
)

$ErrorActionPreference = 'Stop'

function Invoke-Checked([string]$Command, [string[]]$Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command exited with code $LASTEXITCODE."
    }
}

$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$revision = Invoke-Checked git @('-C', $repository, 'rev-parse', '--short=12', 'HEAD')
if ($revision -notmatch '^[0-9a-f]{12,40}$') {
    throw 'Could not determine the committed revision to deploy.'
}

$tempRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$workName = 'corleonmatch-update-' + [Guid]::NewGuid().ToString('N')
$work = Join-Path $tempRoot $workName
$archiveName = "$workName.tar"
$remoteScriptName = "$workName.sh"

try {
    $source = Join-Path $work 'source'
    New-Item -ItemType Directory -Path $source | Out-Null
    $sourceArchive = Join-Path $work 'source.tar'
    $imageArchive = Join-Path $work $archiveName
    if ($IncludeWorkingTree) {
        # Snapshot local source without changing the checkout, real staging area or branch.
        $originalIndex = $env:GIT_INDEX_FILE
        try {
            $env:GIT_INDEX_FILE = Join-Path $work 'source.index'
            Invoke-Checked git @('-C', $repository, 'read-tree', 'HEAD')
            $changed = Invoke-Checked git @('-C', $repository, '-c', 'core.safecrlf=false', 'diff', '--name-only', 'HEAD', '--', '.')
            # Include new source files and generated client types, excluding local configuration and artifacts.
            $newSources = Invoke-Checked git @('-C', $repository, 'ls-files', '--others', '--exclude-standard', '--',
                'src/CorleonMatch.Application/*.cs', 'src/CorleonMatch.Infrastructure/*.cs',
                'src/CorleonMatch.Web/*.cs', 'src/CorleonMatch.Web/ClientApp/src/*.ts',
                'src/CorleonMatch.Web/ClientApp/src/*.tsx')
            $paths = @($changed) + @($newSources) | Where-Object { $_ }
            if ($paths) {
                Invoke-Checked git (@('-C', $repository, '-c', 'core.safecrlf=false', '--literal-pathspecs', 'add', '-A', '--') + @($paths))
            }
            $tree = Invoke-Checked git @('-C', $repository, 'write-tree')
        }
        finally {
            $env:GIT_INDEX_FILE = $originalIndex
        }
        if ($tree -notmatch '^[0-9a-f]{40,64}$') { throw 'Could not snapshot the working tree.' }
        $revision = 'local-' + $tree.Substring(0, 12)
        $archiveSource = $tree
        Write-Host "Building local source snapshot $revision."
    }
    else {
        $archiveSource = $revision
        Write-Host "Building committed revision $revision."
    }
    $image = "docker.io/library/corleonmatch-web:$revision"
    Invoke-Checked git @('-C', $repository, 'archive', '--format=tar', "--output=$sourceArchive", $archiveSource)
    Invoke-Checked tar @('-xf', $sourceArchive, '-C', $source)
    $extractorBuild = Join-Path $source 'src/CorleonMatch.NativeExtractor/build.sh'
    $shellSource = [IO.File]::ReadAllText($extractorBuild).Replace("`r`n", "`n")
    [IO.File]::WriteAllText($extractorBuild, $shellSource, [Text.UTF8Encoding]::new($false))
    Invoke-Checked docker @('build', '--platform', 'linux/amd64', '--tag', $image, $source)
    Invoke-Checked docker @('image', 'save', '--output', $imageArchive, $image)

    $remote = @'
set -eu
archive="$HOME/corleonmatch-migration/__ARCHIVE__"
image="__IMAGE__"
trap 'rm -f -- "$archive" "$0"' EXIT
deployment=deployment/corleonmatch-web
replicas=$(kubectl -n counter get "$deployment" -o 'jsonpath={.spec.replicas}')
if [ "$replicas" != 1 ]; then
    printf 'Expected one running Web replica, deployment specifies %s.\n' "$replicas" >&2
    exit 1
fi
sudo k3s ctr -n k8s.io images import --platform linux/amd64 "$archive"
kubectl -n counter set image "$deployment" "web=$image"
kubectl -n counter rollout status "$deployment" --timeout=180s
deployed=$(kubectl -n counter get "$deployment" -o 'jsonpath={.spec.template.spec.containers[?(@.name=="web")].image}')
test "$deployed" = "$image"
'@
    $remote = $remote.Replace('__ARCHIVE__', $archiveName).Replace('__IMAGE__', $image)
    $remote = $remote.Replace("`r", '')
    $remoteScript = Join-Path $work $remoteScriptName
    [IO.File]::WriteAllText($remoteScript, $remote + "`n", [Text.UTF8Encoding]::new($false))

    Write-Host "Uploading $image to $SshTarget."
    Invoke-Checked scp @($imageArchive, $remoteScript, "${SshTarget}:~/corleonmatch-migration/")
    Invoke-Checked ssh @('-tt', $SshTarget, "bash ~/corleonmatch-migration/$remoteScriptName")
    Write-Host "Kubernetes Web is ready on $image."
}
finally {
    if (Test-Path -LiteralPath $work) {
        $resolved = (Resolve-Path -LiteralPath $work).Path
        if ((Split-Path -Parent $resolved) -eq $tempRoot -and (Split-Path -Leaf $resolved) -eq $workName) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
