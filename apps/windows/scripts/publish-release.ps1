param(
    [Parameter(Mandatory=$true)][ValidatePattern('^windows-v\d+\.\d+\.\d+$')][string]$Tag,
    [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{40}$')][string]$ExpectedSourceSha,
    [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{64}$')][string]$ExpectedSetupSha256,
    [switch]$ValidateOnly,
    # Offline tests replace every HTTP call and asset download; never use credentials.
    [string]$FixtureRoot
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'release-lookup.ps1')
$app=Split-Path -Parent $PSScriptRoot
$version=(Get-Content (Join-Path $app 'VERSION') -Raw).Trim()
if($env:GITHUB_EVENT_NAME -ne 'workflow_dispatch' -or $env:GITHUB_REF -ne 'refs/heads/main' -or $env:GITHUB_REPOSITORY -ne 'no-colours-fabric/ncf-image-upscaler'){throw 'Publication requires a manual dispatch from this repository main branch'}
if($Tag -cne ('windows-v'+$version)){throw 'Windows tag/VERSION mismatch'}
$repo=Split-Path -Parent (Split-Path -Parent $app)
$head=(& git -C $repo rev-parse HEAD).Trim()
if($LASTEXITCODE -ne 0 -or $head -cne $env:GITHUB_SHA){throw 'Workflow source checkout mismatch'}
if(!$FixtureRoot -and !$env:GITHUB_TOKEN){throw 'The trusted manual workflow must provide its scoped built-in token'}
$api='https://api.github.com/repos/no-colours-fabric/ncf-image-upscaler'
$headers=@{Accept='application/vnd.github+json';'X-GitHub-Api-Version'='2022-11-28'}
if(!$FixtureRoot){$headers.Authorization='Bearer '+$env:GITHUB_TOKEN}
function Get-ReleaseApi([string]$path,[string]$fixture){
    if($FixtureRoot -and $path.StartsWith('/releases/tags/')){throw 'Controlled HTTP 404: tag lookup only returns published releases'}
    if($FixtureRoot){return Get-Content (Join-Path $FixtureRoot $fixture) -Raw | ConvertFrom-Json}
    return Invoke-RestMethod -Uri ($api+$path) -Headers $headers
}
function Read-TagSource {
    $ref=Get-ReleaseApi ('/git/ref/tags/'+$Tag) 'tag.json'
    if($ref.ref -cne ('refs/tags/'+$Tag)){throw 'Unexpected Windows tag ref'}
    $object=$ref.object
    for($depth=0;$object.type -eq 'tag' -and $depth -lt 4;$depth++){
        if($object.sha -cnotmatch '^[0-9a-f]{40}$'){throw 'Invalid annotated tag object'}
        $annotated=Get-ReleaseApi ('/git/tags/'+$object.sha) 'annotated-tag.json';$object=$annotated.object
    }
    if($object.type -ne 'commit' -or $object.sha -cne $ExpectedSourceSha){throw 'Windows tag target differs from the expected reviewed source'}
}
function Assert-Release($release){
    if($release.tag_name -cne $Tag -or $release.target_commitish -cne $ExpectedSourceSha -or $release.name -cne ('NCF Image Upscaler for Windows '+$version) -or $release.prerelease -ne $false -or $release.draft -isnot [bool] -or [long]$release.id -le 0){throw 'Release identity/source/flags mismatch'}
    $files=@($release.assets)
    if($files.Count -ne 2 -or (Compare-Object -CaseSensitive @($setup,'SHA256SUMS.txt') ($files.name))){throw 'Release must contain exactly the setup and SHA256SUMS.txt'}
    foreach($file in $files){if($file.state -ne 'uploaded' -or [long]$file.id -le 0 -or [long]$file.size -le 0){throw 'Release asset is incomplete'}}
}
function Release-Identity($release){
    return (@($release.assets | Sort-Object name | ForEach-Object {[ordered]@{id=$_.id;name=$_.name;size=$_.size;digest=$_.digest;updated_at=$_.updated_at}}) | ConvertTo-Json -Compress)
}
function Download-ReleaseAsset($asset,[string]$destination){
    if($FixtureRoot){Copy-Item -LiteralPath (Join-Path $FixtureRoot $asset.name) -Destination $destination;return}
    $downloadHeaders=$headers.Clone();$downloadHeaders.Accept='application/octet-stream'
    Invoke-WebRequest -UseBasicParsing -Uri ($api+'/releases/assets/'+[long]$asset.id) -Headers $downloadHeaders -OutFile $destination | Out-Null
}
function Publish-ExistingDraft([long]$id){
    $body=@{draft=$false;prerelease=$false;make_latest='false'} | ConvertTo-Json -Compress
    if($FixtureRoot){[IO.File]::WriteAllText((Join-Path $FixtureRoot 'patch.json'),$body);Copy-Item -LiteralPath (Join-Path $FixtureRoot 'published.json') -Destination (Join-Path $FixtureRoot 'release.json') -Force;return}
    Invoke-RestMethod -Method Patch -Uri ($api+'/releases/'+$id) -Headers $headers -ContentType 'application/json' -Body $body | Out-Null
}
$setup='NCFImageUpscaler-'+$version+'-windows-x64-setup.exe'
Read-TagSource
$runs=Get-ReleaseApi ('/actions/workflows/windows.yml/runs?event=push&head_sha='+$ExpectedSourceSha+'&status=success&per_page=100') 'runs.json'
$run=@($runs.workflow_runs | Where-Object {$_.event -eq 'push' -and $_.head_branch -ceq $Tag -and $_.head_sha -ceq $ExpectedSourceSha -and $_.path -ceq '.github/workflows/windows.yml' -and $_.status -eq 'completed' -and $_.conclusion -eq 'success'} | Sort-Object id -Descending | Select-Object -First 1)
if($run.Count -ne 1 -or [long]$run[0].id -le 0){throw 'No successful exact-tag Windows build/draft run found'}
$jobs=Get-ReleaseApi ('/actions/runs/'+[long]$run[0].id+'/jobs?per_page=100') 'jobs.json'
foreach($name in @('installer','draft-release')){
    $job=@($jobs.jobs | Where-Object {$_.name -ceq $name})
    if($job.Count -ne 1 -or $job[0].status -ne 'completed' -or $job[0].conclusion -ne 'success'){throw ('Required tagged job did not succeed: '+$name)}
}
$known=Find-WindowsRelease $Tag {param($page)Get-ReleaseApi ('/releases?per_page=100&page='+$page) ('releases-'+$page+'.json')}
if(!$known){throw 'The existing Windows draft/release was not found; nothing created'}
$release=Get-ReleaseApi ('/releases/'+[long]$known.id) 'release.json';Assert-Release $release
if([long]$release.id -ne [long]$known.id){throw 'Release ID readback differs from the unique list match'}
$identity=Release-Identity $release;$releaseId=[long]$release.id
$latest=Get-ReleaseApi '/releases/latest' 'latest.json'
if($latest.tag_name -cnotmatch '^v' -or $latest.tag_name -ceq $Tag){throw 'Latest must remain a macOS release'}
$latestId=[long]$latest.id
$temporaryBase=if($FixtureRoot){$FixtureRoot}else{$env:RUNNER_TEMP}
if(!$temporaryBase){throw 'Missing workflow scratch directory'}
$scratch=Join-Path $temporaryBase ('ncf-publish-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
try{
    foreach($asset in $release.assets){
        $destination=Join-Path $scratch $asset.name;Download-ReleaseAsset $asset $destination
        if((Get-Item -LiteralPath $destination).Length -ne [long]$asset.size){throw 'Downloaded asset size mismatch'}
        $hash=(Get-FileHash -LiteralPath $destination).Hash.ToLowerInvariant()
        if($asset.digest -and $asset.digest -cne ('sha256:'+$hash)){throw 'Server/downloaded asset digest mismatch'}
    }
    if((Get-FileHash -LiteralPath (Join-Path $scratch $setup)).Hash.ToLowerInvariant() -cne $ExpectedSetupSha256){throw 'Downloaded setup differs from the reviewed checksum'}
    $checksumText=$ExpectedSetupSha256+'  '+$setup+"`r`n"
    $checksumFile=Join-Path $scratch 'SHA256SUMS.txt'
    $actualBytes=[IO.File]::ReadAllBytes($checksumFile);$expectedBytes=[Text.Encoding]::ASCII.GetBytes($checksumText)
    if([Convert]::ToBase64String($actualBytes) -cne [Convert]::ToBase64String($expectedBytes)){throw 'Downloaded SHA256SUMS does not exactly describe the reviewed setup'}
    $checksumHash=(Get-FileHash -LiteralPath $checksumFile).Hash.ToLowerInvariant()
    Read-TagSource
    $fresh=Get-ReleaseApi ('/releases/'+$releaseId) 'release.json';Assert-Release $fresh
    if([long]$fresh.id -ne $releaseId -or (Release-Identity $fresh) -cne $identity -or $fresh.draft -ne $release.draft){throw 'Release changed during verification; nothing published'}
    if($ValidateOnly){Write-Output 'Tag/source/successful build/draft/assets/downloaded checksums verified; no publication';return}
    if($fresh.draft){Publish-ExistingDraft $releaseId}
    $published=Get-ReleaseApi ('/releases/'+$releaseId) 'release.json';Assert-Release $published
    if($published.draft -ne $false -or !$published.published_at -or [long]$published.id -ne $releaseId -or (Release-Identity $published) -cne $identity){throw 'Published release readback differs from the verified release'}
    $latestAfter=Get-ReleaseApi '/releases/latest' 'latest.json'
    if([long]$latestAfter.id -ne $latestId -or $latestAfter.tag_name -cne $latest.tag_name){throw 'Latest changed during publication; inspect release flags'}
    Write-Output ('Verified published release: '+$published.html_url)
    Write-Output ('Source '+$ExpectedSourceSha+'; setup SHA256 '+$ExpectedSetupSha256+'; checksums SHA256 '+$checksumHash)
    Write-Output 'Existing assets preserved; prerelease=false; make_latest=false; latest macOS unchanged. A published identical release is verification-only.'
}finally{
    # Only the two exact downloads in our newly-created private directory are removed.
    foreach($name in @($setup,'SHA256SUMS.txt')){$path=Join-Path $scratch $name;if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}}
    Remove-Item -LiteralPath $scratch
}
