param([Parameter(Mandatory=$true)][string]$TestRoot)
$ErrorActionPreference='Stop'
$app=Split-Path -Parent $PSScriptRoot
$repo=Split-Path -Parent (Split-Path -Parent $app)
$version=(Get-Content (Join-Path $app 'VERSION') -Raw).Trim()
$tag='windows-v'+$version;$setup='NCFImageUpscaler-'+$version+'-windows-x64-setup.exe'
$source=(& git -C $repo rev-parse HEAD).Trim()
if(Test-Path -LiteralPath $TestRoot){throw 'Use a fresh external test directory'}
New-Item -ItemType Directory -Path $TestRoot | Out-Null
$saved=@{};foreach($name in @('GITHUB_EVENT_NAME','GITHUB_REF','GITHUB_REPOSITORY','GITHUB_SHA')){$saved[$name]=[Environment]::GetEnvironmentVariable($name)}
$report=New-Object 'System.Collections.Generic.List[string]'
function Json-File([string]$path,$data){[IO.File]::WriteAllText($path,($data | ConvertTo-Json -Depth 12),[Text.UTF8Encoding]::new($false))}
function Edit-Json([string]$dir,[string]$name,[scriptblock]$edit){$value=Get-Content (Join-Path $dir $name) -Raw | ConvertFrom-Json;& $edit $value;Json-File (Join-Path $dir $name) $value}
function Fixture([string]$directory){
    New-Item -ItemType Directory -Path $directory | Out-Null
    [IO.File]::WriteAllText((Join-Path $directory $setup),'NOT AN EXECUTABLE: controlled publication bytes')
    $sha=(Get-FileHash (Join-Path $directory $setup)).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText((Join-Path $directory 'SHA256SUMS.txt'),($sha+'  '+$setup+"`r`n"),[Text.Encoding]::ASCII)
    $assets=@();$id=300
    foreach($name in @($setup,'SHA256SUMS.txt')){$file=Get-Item (Join-Path $directory $name);$id++;$assets+=@{id=$id;name=$name;state='uploaded';size=$file.Length;digest=('sha256:'+(Get-FileHash $file.FullName).Hash.ToLowerInvariant());updated_at='2026-12-08T00:00:00Z'}}
    Json-File (Join-Path $directory 'tag.json') @{ref=('refs/tags/'+$tag);object=@{type='commit';sha=$source}}
    Json-File (Join-Path $directory 'runs.json') @{workflow_runs=@(@{id=201;event='push';head_branch=$tag;head_sha=$source;path='.github/workflows/windows.yml';status='completed';conclusion='success'})}
    Json-File (Join-Path $directory 'jobs.json') @{jobs=@(@{name='installer';status='completed';conclusion='success'},@{name='draft-release';status='completed';conclusion='success'})}
    $release=@{id=101;tag_name=$tag;target_commitish=$source;name=('NCF Image Upscaler for Windows '+$version);draft=$true;prerelease=$false;assets=$assets;published_at=$null;html_url=('https://github.com/no-colours-fabric/ncf-image-upscaler/releases/tag/'+$tag)}
    Json-File (Join-Path $directory 'release.json') $release
    Json-File (Join-Path $directory 'releases-1.json') @(@{id=101;tag_name=$tag})
    $release.draft=$false;$release.published_at='2026-12-08T00:00:00Z';Json-File (Join-Path $directory 'published.json') $release
    Json-File (Join-Path $directory 'latest.json') @{id=17;tag_name='v0.4.0'}
    return $sha
}
function Case([string]$name,[scriptblock]$change,[bool]$success,[int]$patches=0,[bool]$validate=$false,[string]$failurePattern=''){
    $directory=Join-Path $TestRoot ($report.Count.ToString('00')+'-'+$name)
    $sha=Fixture $directory
    $env:GITHUB_EVENT_NAME='workflow_dispatch';$env:GITHUB_REF='refs/heads/main';$env:GITHUB_REPOSITORY='no-colours-fabric/ncf-image-upscaler';$env:GITHUB_SHA=$source
    if($change){& $change $directory}
    $actual=$true;$message=''
    try{& (Join-Path $PSScriptRoot 'publish-release.ps1') -Tag $tag -ExpectedSourceSha $source -ExpectedSetupSha256 $sha -FixtureRoot $directory -ValidateOnly:$validate | Out-Null}catch{$actual=$false;$message=$_.Exception.Message}
    if($actual -ne $success){throw ('Unexpected policy outcome for '+$name+': '+$message)}
    if(!$actual -and $failurePattern -and $message -notmatch $failurePattern){throw ('Unexpected failure reason for '+$name+': '+$message)}
    $patch=Join-Path $directory 'patch.json';$written=if(Test-Path -LiteralPath $patch){1}else{0}
    if($written -ne $patches){throw ('Unexpected publish mutation count for '+$name)}
    if($written){$body=Get-Content $patch -Raw|ConvertFrom-Json;if($body.draft -ne $false -or $body.prerelease -ne $false -or $body.make_latest -cne 'false' -or (Compare-Object @('draft','prerelease','make_latest') @($body.PSObject.Properties.Name))){throw 'Publisher may only clear draft with ordinary/nonlatest flags'}}
    $line='PASS '+$name;$report.Add($line);Write-Output $line
}
try{
    Case 'branch-gate' {param($d)$env:GITHUB_REF='refs/heads/codex/test'} $false
    Case 'event-gate' {param($d)$env:GITHUB_EVENT_NAME='push'} $false
    Case 'repository-gate' {param($d)$env:GITHUB_REPOSITORY='controlled/other'} $false
    Case 'workflow-checkout-gate' {param($d)$env:GITHUB_SHA=('b'*40)} $false
    Case 'tag-target-gate' {param($d)Edit-Json $d 'tag.json' {$args[0].object.sha=('b'*40)}} $false
    Case 'release-source-gate' {param($d)Edit-Json $d 'release.json' {$args[0].target_commitish=('b'*40)}} $false
    Case 'tagged-run-not-pr' {param($d)Edit-Json $d 'runs.json' {$args[0].workflow_runs[0].event='pull_request'}} $false
    Case 'tagged-run-source-gate' {param($d)Edit-Json $d 'runs.json' {$args[0].workflow_runs[0].head_sha=('b'*40)}} $false
    Case 'draft-job-must-succeed' {param($d)Edit-Json $d 'jobs.json' {$args[0].jobs[1].conclusion='skipped'}} $false
    Case 'exact-two-assets' {param($d)Edit-Json $d 'release.json' {$args[0].assets[0].name='weights.zip'}} $false
    Case 'exact-case-asset-names' {param($d)Edit-Json $d 'release.json' {$args[0].assets[1].name='sha256sums.txt'}} $false
    Case 'uploaded-assets-only' {param($d)Edit-Json $d 'release.json' {$args[0].assets[0].state='starter'}} $false
    Case 'download-size-gate' {param($d)Edit-Json $d 'release.json' {$args[0].assets[0].size++}} $false
    Case 'download-digest-gate' {param($d)[IO.File]::WriteAllText((Join-Path $d $setup),'CORRUPTED EXECUTABLE: controlled failure bytes')} $false
    Case 'checksums-content-gate' {param($d)
        [IO.File]::WriteAllText((Join-Path $d 'SHA256SUMS.txt'),(('b'*64)+'  '+$setup+"`r`n"),[Text.Encoding]::ASCII)
        $digest='sha256:'+(Get-FileHash (Join-Path $d 'SHA256SUMS.txt')).Hash.ToLowerInvariant()
        Edit-Json $d 'release.json' {param($r)$r.assets[1].digest=$digest}
    } $false
    Case 'prerelease-rejected' {param($d)Edit-Json $d 'release.json' {$args[0].prerelease=$true}} $false
    Case 'latest-macos-preserved' {param($d)Edit-Json $d 'latest.json' {$args[0].tag_name=$tag}} $false
    Case 'existing-release-required' {param($d)Json-File (Join-Path $d 'releases-1.json') @(@{id=102;tag_name='unrelated'})} $false
    Case 'empty-page-publisher-not-found' {param($d)[IO.File]::WriteAllText((Join-Path $d 'releases-1.json'),'[]')} $false 0 $false 'existing Windows draft/release was not found'
    Case 'ambiguous-drafts-rejected' {param($d)Json-File (Join-Path $d 'releases-1.json') @(@{id=101;tag_name=$tag},@{id=102;tag_name=$tag})} $false
    Case 'paginated-draft-discovery' {param($d)
        $page=@(1..100|ForEach-Object{@{id=(1000+$_);tag_name=('unrelated-'+$_)}})
        Json-File (Join-Path $d 'releases-1.json') $page
        Json-File (Join-Path $d 'releases-2.json') @(@{id=101;tag_name=$tag})
    } $true 1
    Case 'ambiguity-across-pages-rejected' {param($d)
        $page=@(@{id=101;tag_name=$tag})+@(1..99|ForEach-Object{@{id=(1000+$_);tag_name=('unrelated-'+$_)}})
        Json-File (Join-Path $d 'releases-1.json') $page
        Json-File (Join-Path $d 'releases-2.json') @(@{id=102;tag_name=$tag})
    } $false
    Case 'full-page-target-empty-terminal-page' {param($d)
        $page=@(@{id=101;tag_name=$tag})+@(1..99|ForEach-Object{@{id=(1000+$_);tag_name=('unrelated-'+$_)}})
        Json-File (Join-Path $d 'releases-1.json') $page
        [IO.File]::WriteAllText((Join-Path $d 'releases-2.json'),'[]')
    } $true 1
    Case 'malformed-list-rejected' {param($d)Json-File (Join-Path $d 'releases-1.json') @(@{id=101})} $false
    Case 'lookup-id-readback-mismatch' {param($d)Edit-Json $d 'release.json' {$args[0].id=102}} $false
    Case 'verify-only-does-not-publish' $null $true 0 $true
    Case 'publish-existing-verified-draft' $null $true 1
    Case 'published-identical-is-idempotent' {param($d)Copy-Item (Join-Path $d 'published.json') (Join-Path $d 'release.json') -Force} $true 0
    Case 'published-readback-mismatch-detected' {param($d)Edit-Json $d 'published.json' {$args[0].assets[0].size++}} $false 1
    . (Join-Path $PSScriptRoot 'release-lookup.ps1')
    $empty=Find-WindowsRelease $tag {param($page)ConvertFrom-Json -InputObject '[]'}
    if($null -ne $empty){throw 'Empty creator lookup must return no match so creation can continue'}
    $report.Add('PASS empty-page-creator-lookup-can-continue');Write-Output 'PASS empty-page-creator-lookup-can-continue'
    $empty=Find-WindowsRelease $tag {param($page)return $null}
    if($null -ne $empty){throw 'Explicit null empty transport must end the release list'}
    $report.Add('PASS null-empty-transport-page-can-continue');Write-Output 'PASS null-empty-transport-page-can-continue'
    $report.Add('Offline fixtures replace ALL HTTP responses/downloads/PATCH; no network, token, real release or inference used.')
    [IO.File]::WriteAllLines((Join-Path $TestRoot 'publish-policy.txt'),$report,[Text.UTF8Encoding]::new($false))
    Write-Output (($report.Count-1).ToString()+' controlled publish policy cases PASS')
}finally{foreach($name in $saved.Keys){[Environment]::SetEnvironmentVariable($name,$saved[$name])}}
