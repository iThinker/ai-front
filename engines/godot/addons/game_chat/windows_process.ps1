$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Console]::InputEncoding = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)

function Quote-Argument([string] $Value) {
    if ($Value.Length -gt 0 -and $Value -notmatch '[\s"]') { return $Value }
    $result = '"'
    $slashes = 0
    foreach ($character in $Value.ToCharArray()) {
        if ($character -eq '\') { $slashes++; continue }
        if ($character -eq '"') {
            $result += ('\' * ($slashes * 2 + 1)) + '"'
        } else {
            $result += ('\' * $slashes) + $character
        }
        $slashes = 0
    }
    return $result + ('\' * ($slashes * 2)) + '"'
}

$process = $null
$workspace = $null
$exitCode = 1
try {
    $inputPath = [Console]::ReadLine()
    $job = [IO.File]::ReadAllText($inputPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
    $workspace = [IO.Path]::GetDirectoryName($inputPath)
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = [string]$job.executable
    $info.Arguments = (($job.arguments | ForEach-Object { Quote-Argument ([string]$_) }) -join ' ')
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = New-Object Text.UTF8Encoding($false)
    $info.StandardErrorEncoding = New-Object Text.UTF8Encoding($false)
    $info.WorkingDirectory = $workspace
    $info.EnvironmentVariables.Clear()
    foreach ($key in @('PATH', 'HOME', 'USER', 'LOGNAME', 'TMPDIR', 'TMP', 'TEMP', 'SYSTEMROOT', 'WINDIR', 'APPDATA', 'LOCALAPPDATA', 'USERPROFILE', 'LANG', 'LC_ALL')) {
        $value = [Environment]::GetEnvironmentVariable($key)
        if ($null -ne $value) { $info.EnvironmentVariables[$key] = $value }
    }
    $process = New-Object Diagnostics.Process
    $process.StartInfo = $info
    if (-not $process.Start()) { throw 'Client did not start' }
    $stdout = $process.StandardOutput.BaseStream.CopyToAsync([Console]::OpenStandardOutput())
    $stderr = $process.StandardError.BaseStream.CopyToAsync([Console]::OpenStandardError())
    $process.StandardInput.Write([string]$job.prompt)
    $process.StandardInput.Close()
    $process.WaitForExit()
    [void]$stdout.GetAwaiter().GetResult()
    [void]$stderr.GetAwaiter().GetResult()
    $exitCode = $process.ExitCode
} catch {
    [Console]::Error.WriteLine('Native provider process failed.')
} finally {
    if ($null -ne $process) {
        if (-not $process.HasExited) { $process.Kill() }
        $process.Dispose()
    }
    if ($null -ne $workspace) { Remove-Item -LiteralPath $workspace -Recurse -Force -ErrorAction SilentlyContinue }
}
exit $exitCode
