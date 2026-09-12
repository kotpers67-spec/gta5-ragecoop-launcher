Get-WinEvent -LogName Application -MaxEvents 50 | Where-Object { $_.ProviderName -eq "Application Error" } | Select-Object -First 5 | Format-List TimeCreated, Id, Message
