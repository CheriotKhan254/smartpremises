param(
	[string]$SolutionRoot = "C:\Users\ckipk\Desktop\SmartPremisesMonitoring",
	[string]$ApiProject = "SmartPremises.API",
	[string]$WebProject = "SmartPremises.Web"
)

# Adjust these if your project paths differ
$apiPath = Join-Path -Path $SolutionRoot -ChildPath $ApiProject
$webPath = Join-Path -Path $SolutionRoot -ChildPath $WebProject

Write-Host "Starting API in a new PowerShell window: $apiPath"
Start-Process powershell -ArgumentList '-NoExit','-Command',"cd '$apiPath'; dotnet run" -WindowStyle Normal

Start-Sleep -Milliseconds 500

Write-Host "Starting Web in a new PowerShell window: $webPath"
Start-Process powershell -ArgumentList '-NoExit','-Command',"cd '$webPath'; dotnet run" -WindowStyle Normal

Write-Host "Launched both projects. Close the windows to stop them."
