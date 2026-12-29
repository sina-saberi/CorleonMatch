[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]*@[A-Za-z0-9][A-Za-z0-9.-]*$')]
    [string]$SshTarget = 'sina@192.168.0.219',
    [string]$ReplayAssetsDirectory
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

$image = "docker.io/library/corleonmatch-web:$revision"
$tempRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path
$workName = 'corleonmatch-update-' + [Guid]::NewGuid().ToString('N')
$work = Join-Path $tempRoot $workName
$archiveName = "$workName.tar"
$assetArchiveName = "$workName-assets.tar"
$remoteScriptName = "$workName.sh"
$assetSet = ''

if ($ReplayAssetsDirectory) {
    $assetDirectory = (Resolve-Path -LiteralPath $ReplayAssetsDirectory).ProviderPath
    $assetFiles = @('t.glb', 'ct.glb', 'gear.glb', 'de_dust2.glb', 'de_inferno.glb', 'de_mirage.glb',
        'de_nuke.glb', 'de_train.glb', 'de_aztec.glb', 'de_cache.glb', 'de_overpass.glb')
    $checksums = foreach ($asset in $assetFiles) {
        $file = Get-Item -LiteralPath (Join-Path $assetDirectory $asset) -ErrorAction SilentlyContinue
        if ($null -eq $file -or $file.PSIsContainer -or $file.Length -lt 12) {
            throw "Missing or invalid replay asset: $asset"
        }
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $asset"
    }
}

try {
    $source = Join-Path $work 'source'
    New-Item -ItemType Directory -Path $source | Out-Null
    $sourceArchive = Join-Path $work 'source.tar'
    $imageArchive = Join-Path $work $archiveName
    $uploads = @($imageArchive)

    if ($ReplayAssetsDirectory) {
        $checksumFile = Join-Path $work 'SHA256SUMS'
        [IO.File]::WriteAllText($checksumFile, ($checksums -join "`n") + "`n", [Text.Encoding]::ASCII)
        $assetSet = (Get-FileHash -LiteralPath $checksumFile -Algorithm SHA256).Hash.ToLowerInvariant()
        $assetArchive = Join-Path $work $assetArchiveName
        & ssh -o BatchMode=yes $SshTarget "test -d /var/lib/corleonmatch/replay-assets/$assetSet"
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Packaging replay assets $assetSet."
            Invoke-Checked tar (@('-cf', $assetArchive, '-C', $work, 'SHA256SUMS', '-C', $assetDirectory) + $assetFiles)
            $uploads += $assetArchive
        }
    }

    Write-Host "Building committed revision $revision."
    Invoke-Checked git @('-C', $repository, 'archive', '--format=tar', "--output=$sourceArchive", $revision)
    Invoke-Checked tar @('-xf', $sourceArchive, '-C', $source)
    $extractorBuild = Join-Path $source 'src/CorleonMatch.NativeExtractor/build.sh'
    $shellSource = [IO.File]::ReadAllText($extractorBuild).Replace("`r`n", "`n")
    [IO.File]::WriteAllText($extractorBuild, $shellSource, [Text.UTF8Encoding]::new($false))
    Invoke-Checked docker @('build', '--platform', 'linux/amd64', '--tag', $image, $source)
    Invoke-Checked docker @('image', 'save', '--output', $imageArchive, $image)

    $remote = @'
set -eu
archive="$HOME/corleonmatch-migration/__ARCHIVE__"
asset_archive="$HOME/corleonmatch-migration/__ASSET_ARCHIVE__"
asset_set="__ASSET_SET__"
image="__IMAGE__"
deployment=deployment/corleonmatch-web
replicas=$(kubectl -n counter get "$deployment" -o 'jsonpath={.spec.replicas}')
if [ "$replicas" != 1 ]; then
    printf 'Expected one running Web replica, deployment specifies %s.\n' "$replicas" >&2
    exit 1
fi
sudo k3s ctr -n k8s.io images import --platform linux/amd64 "$archive"
if [ -n "$asset_set" ]; then
    asset_root=/var/lib/corleonmatch/replay-assets
    asset_path="$asset_root/$asset_set"
    sudo install -d -m 0755 "$asset_root"
    if [ ! -d "$asset_path" ]; then
        stage=$(mktemp -d "$HOME/corleonmatch-migration/replay-assets.XXXXXXXX")
        pending=''
        trap 'rm -rf -- "$stage"; if [ -n "$pending" ]; then sudo rm -rf -- "$pending"; fi' EXIT
        tar -xf "$asset_archive" -C "$stage"
        (
            cd "$stage"
            printf '%s  SHA256SUMS\n' "$asset_set" | sha256sum --check --status
            sha256sum --check --status SHA256SUMS
        )
        pending=$(sudo mktemp -d "$asset_root/.pending.XXXXXXXX")
        sudo install -m 0644 "$stage"/*.glb "$stage/SHA256SUMS" "$pending/"
        sudo chmod 0755 "$pending"
        sudo mv -nT -- "$pending" "$asset_path"
    fi
    (
        cd "$asset_path"
        printf '%s  SHA256SUMS\n' "$asset_set" | sha256sum --check
        sha256sum --check SHA256SUMS
    )
    kubectl -n counter patch "$deployment" --type=strategic --patch "$(cat <<EOF
spec:
  template:
    spec:
      containers:
      - name: web
        image: $image
        env:
        - name: ReplayAssets__Directory
          value: /app/ReplayAssets
        volumeMounts:
        - name: replay-assets
          mountPath: /app/ReplayAssets
          readOnly: true
      volumes:
      - name: replay-assets
        hostPath:
          path: $asset_path
          type: Directory
EOF
)"
else
    kubectl -n counter set image "$deployment" "web=$image"
fi
kubectl -n counter rollout status "$deployment" --timeout=180s
deployed=$(kubectl -n counter get "$deployment" -o 'jsonpath={.spec.template.spec.containers[?(@.name=="web")].image}')
test "$deployed" = "$image"
if [ -n "$asset_set" ]; then
    kubectl -n counter exec "$deployment" -c web -- sh -ec '
        cd /app/ReplayAssets
        while read -r hash file; do test -r "$file"; done < SHA256SUMS
    '
fi
rm -f -- "$archive" "$asset_archive" "$0"
'@
    $remote = $remote.Replace('__ARCHIVE__', $archiveName).Replace('__IMAGE__', $image)
    $remote = $remote.Replace('__ASSET_ARCHIVE__', $assetArchiveName).Replace('__ASSET_SET__', $assetSet).Replace("`r", '')
    $remoteScript = Join-Path $work $remoteScriptName
    [IO.File]::WriteAllText($remoteScript, $remote + "`n", [Text.UTF8Encoding]::new($false))

    Write-Host "Uploading $image to $SshTarget."
    Invoke-Checked scp ($uploads + @($remoteScript, "${SshTarget}:~/corleonmatch-migration/"))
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
