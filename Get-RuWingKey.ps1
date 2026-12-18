param(
    [Parameter(Mandatory,Position=0)][string]$English
)
$key = [Regex]::Replace($English.Replace('\n',"\n").Trim(),'\s+',' ')
if ($key -match '<bind=[^>]+>|\{\d+(?:[,:][^}]*)?\}') {
    '@@' + $key
} elseif ($key.Length -gt 100) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { '#' + [Convert]::ToBase64String($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($key))) }
    finally { $sha.Dispose() }
} else {
    $key
}
