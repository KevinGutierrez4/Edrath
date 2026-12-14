param([int]$TimeoutSeconds=600)
$taskProject=(Get-Location).Path.Replace('/','\').TrimEnd('\')
$taskStarted=Get-Date
do {
    $taskOwners=@(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction Stop | Where-Object {
        $taskMatch=[regex]::Match($_.CommandLine,'-projectPath\s+(?:"([^"]+)"|(\S+))')
        ($taskMatch.Groups[1].Value+$taskMatch.Groups[2].Value).Replace('/','\').TrimEnd('\') -eq $taskProject
    })
    if($taskOwners.Count -eq 0){Write-Output 'Project Unity available';exit 0}
    if(((Get-Date)-$taskStarted).TotalSeconds -gt $TimeoutSeconds){throw 'Project still occupied; no process stopped'}
    Write-Output ('Waiting for project Unity: '+(($taskOwners | ForEach-Object {$_.ProcessId}) -join ','))
    Start-Sleep -Seconds 10
}while($true)
