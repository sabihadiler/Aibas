$source = "c:\Users\sabiha\source\repos\BankTool\BankTooln.UI\bin\Release"
$destination = "c:\Users\sabiha\source\repos\BankTool\Aibas.zip"
if (Test-Path $destination) { Remove-Item $destination }
Get-ChildItem $source -Exclude *.pdb | Compress-Archive -DestinationPath $destination -Force
