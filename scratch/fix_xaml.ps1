$path = "c:\Users\sabiha\source\repos\BankTool\BankTooln.UI\Views\WorkspaceView.xaml"
$content = [System.IO.File]::ReadAllLines($path)
$newContent = [System.Collections.Generic.List[string]]::new()
for ($i = 0; $i -lt $content.Length; $i++) {
    if ($i -ge 479 -and $i -le 674) {
        continue
    }
    [void]$newContent.Add($content[$i])
}
[System.IO.File]::WriteAllLines($path, $newContent)
Write-Output "Successfully removed corrupted lines."
