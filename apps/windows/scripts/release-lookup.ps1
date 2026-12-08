# Shared read-only lookup: the tag-name REST endpoint excludes drafts.
# Scan all bounded pages before selecting one release; ambiguous drafts fail closed.
function Find-WindowsRelease([string]$Tag,[scriptblock]$GetPage){
    $found=$null
    for($page=1;$page -le 20;$page++){
        # Windows PowerShell 5 ConvertFrom-Json emits a JSON array as one object.
        # Normalize after assignment so both 5.1 and pwsh enumerate its records.
        $response=& $GetPage $page
        $rows=@()
        if($null -ne $response){$rows=@($response)}
        if($rows.Count -gt 100){throw 'Unexpected release-list page size'}
        foreach($row in $rows){
            if(!$row -or [long]$row.id -le 0 -or [string]::IsNullOrEmpty($row.tag_name)){throw 'Malformed release-list response'}
            if($row.tag_name -ceq $Tag){if($found){throw 'Multiple releases match this Windows tag; inspect drafts manually'};$found=$row}
        }
        if($rows.Count -lt 100){return $found}
    }
    throw 'Release lookup exceeded its page limit; nothing changed'
}
