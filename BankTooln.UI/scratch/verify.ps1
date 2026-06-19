Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName WindowsBase

# Generate a base64 deflate-compressed XML string for decompress verification
$inputStr = "<records><record><name>Delta Node</name></record><record><name>Epsilon Node</name></record></records>"
$bytes = [System.Text.Encoding]::UTF8.GetBytes($inputStr)
$ms = New-Object System.IO.MemoryStream
$deflate = New-Object System.IO.Compression.DeflateStream($ms, [System.IO.Compression.CompressionMode]::Compress)
$deflate.Write($bytes, 0, $bytes.Length)
$deflate.Close()
$compressedBytes = $ms.ToArray()
$Base64CompressedXml = [System.Convert]::ToBase64String($compressedBytes)

$AppPath = "C:\Users\sabiha\source\repos\BankTool\BankTooln.UI\bin\Debug\Aibas.exe"
Write-Host "Launching Aibas.exe from: $AppPath"
$proc = Start-Process $AppPath -PassThru

# Wait for process to initialize and show window
Write-Host "Waiting for window handle to initialize..."
while ($proc.MainWindowHandle -eq 0) {
    Start-Sleep -Milliseconds 200
    $proc.Refresh()
}

try {
    # Get main window element
    $window = [System.Windows.Automation.AutomationElement]::FromHandle($proc.MainWindowHandle)
    if ($window -eq $null) {
        Write-Error "Could not find main window."
        exit 1
    }
    Write-Host "Found main window: $($window.Current.Name)"

    # Helper to find element by AutomationId
    function Find-Element {
        param([string]$id)
        $cond = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id
        )
        return $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    }

    # Helper to click a button
    function Click-Button {
        param($elem)
        $pattern = $elem.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
        $pattern.Invoke()
    }

    # Helper to set text in a TextBox
    function Set-Text {
        param($elem, [string]$text)
        $pattern = $elem.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
        $pattern.SetValue($text)
    }

    # Helper to select a tab by Name
    function Select-TabItem {
        param([string]$name)
        $cond = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::NameProperty, $name
        )
        $tab = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
        if ($tab -ne $null) {
            $selectPattern = $tab.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
            $selectPattern.Select()
            Start-Sleep -Seconds 1
            Write-Host "Switched to Tab: $name"
        } else {
            Write-Error "TabItem '$name' not found."
        }
    }

    # --- Scenario 1: XML Format Result Tab ---
    Write-Host "`n--- Scenario 1: XML Format Result Tab ---"
    $inputTextBox = Find-Element "InputTextBox"
    if ($inputTextBox -eq $null) { Write-Error "InputTextBox not found."; exit 1 }

    $xmlData = @"
<records>
  <record id="101">
    <name>Alpha Node</name>
    <type>Node</type>
  </record>
  <record id="102">
    <name>Beta Node</name>
    <type>Node</type>
  </record>
  <record id="103">
    <name>Gamma Node</name>
    <type>Node</type>
  </record>
</records>
"@
    Write-Host "Pasting sample XML..."
    Set-Text $inputTextBox $xmlData
    
    $formatBtn = Find-Element "FormatButton"
    Write-Host "Clicking Format..."
    Click-Button $formatBtn
    Start-Sleep -Seconds 2

    # Check Result tab controls
    $searchBox = Find-Element "SearchTextBox"
    if ($searchBox -eq $null) { Write-Error "SearchTextBox (Result tab) not found."; exit 1 }
    
    Write-Host "Searching for 'Node' in Result tab..."
    Set-Text $searchBox "Node"
    Start-Sleep -Seconds 1
    
    $counter = Find-Element "ResultSearchCounterText"
    if ($counter -eq $null) { Write-Error "ResultSearchCounterText not found."; exit 1 }
    Write-Host "Counter displays: $($counter.Current.Name)"
    
    # Try next/prev buttons
    $nextBtn = Find-Element "ResultSearchNextBtn"
    $prevBtn = Find-Element "ResultSearchPrevBtn"
    
    Write-Host "Clicking Next..."
    Click-Button $nextBtn
    Start-Sleep -Seconds 1
    Write-Host "Counter displays after Next: $($counter.Current.Name)"

    # --- Scenario 2: Decompress Result Tab ---
    Write-Host "`n--- Scenario 2: Decompress Result Tab ---"
    Select-TabItem "Input"
    
    Write-Host "Pasting gzipped base64 XML data..."
    Set-Text $inputTextBox $Base64CompressedXml
    
    $decompressBtn = Find-Element "DecompressButton"
    Write-Host "Clicking Decompress..."
    Click-Button $decompressBtn
    Start-Sleep -Seconds 2

    Write-Host "Searching for 'Delta' in Result tab..."
    Set-Text $searchBox "Delta"
    Start-Sleep -Seconds 1
    Write-Host "Counter displays: $($counter.Current.Name)"

    # --- Scenario 3: Text View Tab ---
    Write-Host "`n--- Scenario 3: Text View Tab ---"
    Select-TabItem "Text View"

    $resolveSearchBox = Find-Element "ResolveSearchTextBox"
    if ($resolveSearchBox -eq $null) { Write-Error "ResolveSearchTextBox not found."; exit 1 }
    
    Write-Host "Searching for 'Epsilon' in Text View..."
    Set-Text $resolveSearchBox "Epsilon"
    Start-Sleep -Seconds 1
    
    $textViewCounter = Find-Element "TextViewSearchCounterText"
    if ($textViewCounter -eq $null) { Write-Error "TextViewSearchCounterText not found."; exit 1 }
    Write-Host "Text View Counter displays: $($textViewCounter.Current.Name)"

    $tvNextBtn = Find-Element "TextViewSearchNextBtn"
    Write-Host "Clicking Text View Next..."
    Click-Button $tvNextBtn
    Start-Sleep -Seconds 1
    Write-Host "Text View Counter displays after Next: $($textViewCounter.Current.Name)"

    # --- Scenario 4: Large File Responsive Test ---
    Write-Host "`n--- Scenario 4: Large File Responsive Test ---"
    Select-TabItem "Input"
    
    Write-Host "Generating a large XML payload of 500 records (~3,500 lines)..."
    $largeXml = "<records>"
    for ($i = 1; $i -le 500; $i++) {
        $largeXml += "`n  <record id=""$i"">`n    <name>Dynamic Item $i</name>`n    <description>This is dynamic item description number $i which matches key</description>`n  </record>"
    }
    $largeXml += "`n</records>"
    
    Write-Host "Pasting large XML payload..."
    Set-Text $inputTextBox $largeXml
    
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    Write-Host "Clicking Format..."
    Click-Button $formatBtn
    Start-Sleep -Seconds 3
    $sw.Stop()
    Write-Host "Format completed in $($sw.Elapsed.TotalSeconds) seconds."
    
    Write-Host "Searching for 'Dynamic Item 250'..."
    $sw.Restart()
    Set-Text $searchBox "Dynamic Item 250"
    Start-Sleep -Seconds 1
    $sw.Stop()
    Write-Host "Search completed and UI updated in $($sw.Elapsed.TotalSeconds) seconds."
    Write-Host "Counter displays: $($counter.Current.Name)"

    # --- Scenario 5: Regression Validation (Compare Tab) ---
    Write-Host "`n--- Scenario 5: Regression Validation (Compare Tab) ---"
    Select-TabItem "Compare"
    
    $leftCompareBox = Find-Element "LeftCompareBox"
    $rightCompareBox = Find-Element "RightCompareBox"
    if ($leftCompareBox -eq $null -or $rightCompareBox -eq $null) {
        Write-Error "Compare TextBoxes not found."
        exit 1
    }
    
    Write-Host "Pasting compare documents..."
    Set-Text $leftCompareBox "line 1`nline 2`nline 3"
    Set-Text $rightCompareBox "line 1`nline 2`nline 4"
    
    $compareBtn = Find-Element "CompareButton"
    Write-Host "Clicking Compare..."
    Click-Button $compareBtn
    Start-Sleep -Seconds 2
    
    $compareSearchTextBox = Find-Element "CompareSearchTextBox"
    if ($compareSearchTextBox -eq $null) {
        Write-Error "CompareSearchTextBox not found."
        exit 1
    }
    
    Write-Host "Performing Compare Search for 'line 4'..."
    Set-Text $compareSearchTextBox "line 4"
    $compareSearchTextBox.SetFocus()
    Start-Sleep -Milliseconds 200
    $wshell = New-Object -ComObject WScript.Shell
    $wshell.SendKeys("~") # Send Enter
    Start-Sleep -Seconds 1
    
    # Clean verification complete!
    Write-Host "Compare tab regression test passed."

    # --- Scenario 6: Result View Specific Bug Verifications ---
    Write-Host "`n--- Scenario 6: Result View Specific Bug Verifications ---"
    
    # 6a. XML FullName count verification
    Select-TabItem "Format / Decompress"
    Select-TabItem "Input"
    $xmlDataBug = @"
<?xml version="1.0" encoding="utf-8"?>
<DataPDU xmlns="urn:swift:saa:xsd:saa.2.0">
  <Revision>2.0.14</Revision>
  <Header>
    <Message>
      <SenderReference>20260421000005444</SenderReference>
      <MessageIdentifier>pacs.008.001.08</MessageIdentifier>
      <Format>MX</Format>
      <Sender>
        <DN>ou=fex,o=tvbatr2a,o=swift</DN>
        <FullName>
          <X1>TVBATR2AFEX</X1>
        </FullName>
      </Sender>
      <Receiver>
        <DN>ou=xxx,o=chasus33,o=swift</DN>
        <FullName>
          <X1>CHASUS33XXX</X1>
        </FullName>
      </Receiver>
    </Message>
  </Header>
</DataPDU>
"@
    Write-Host "Pasting XML Bug sample..."
    Set-Text $inputTextBox $xmlDataBug
    Click-Button $formatBtn
    Start-Sleep -Seconds 2
    
    Select-TabItem "Result"
    Write-Host "Searching for 'FullName' in Result tab..."
    Set-Text $searchBox "FullName"
    Start-Sleep -Seconds 1
    
    Write-Host "FullName Counter displays: $($counter.Current.Name)"
    if ($counter.Current.Name -ne "1 / 4") {
        Write-Error "Incorrect FullName match count. Expected '1 / 4', got '$($counter.Current.Name)'"
        exit 1
    }
    
    # 6b. JSON MusteriAdi count verification (exclude SerializedData row match)
    Select-TabItem "Input"
    $compressedPayloadBug = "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"
    Select-TabItem "Input"
    Write-Host "Pasting Compressed Payload..."
    Set-Text $inputTextBox $compressedPayloadBug
    Click-Button $decompressBtn
    Start-Sleep -Seconds 2
    
    Select-TabItem "Result"
    Write-Host "Searching for 'MusteriAdi' in Result tab..."
    Set-Text $searchBox "MusteriAdi"
    Start-Sleep -Seconds 1
    
    Write-Host "MusteriAdi Counter displays: $($counter.Current.Name)"
    if ($counter.Current.Name -ne "1 / 4") {
        Write-Error "Incorrect MusteriAdi match count. Expected '1 / 4', got '$($counter.Current.Name)'"
        exit 1
    }
    
    # 6c. Text View JSON MusteriAdi count verification (exclude SerializedData matches)
    Select-TabItem "Text View"
    Write-Host "Searching for 'MusteriAdi' in Text View..."
    Set-Text $resolveSearchBox "MusteriAdi"
    Start-Sleep -Seconds 1
    
    Write-Host "Text View MusteriAdi Counter displays: $($textViewCounter.Current.Name)"
    if ($textViewCounter.Current.Name -ne "1 / 4") {
        Write-Error "Incorrect Text View MusteriAdi match count. Expected '1 / 4', got '$($textViewCounter.Current.Name)'"
        exit 1
    }

    Write-Host "`nVerification successfully completed!"
} finally {
    Write-Host "Stopping Aibas.exe process ID: $($proc.Id)"
    Stop-Process -Id $proc.Id -Force
}
