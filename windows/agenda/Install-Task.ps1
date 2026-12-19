# Programa Get-Agenda.ps1 cada 30 minutos con el Programador de tareas de Windows.
# Ejecutar en PowerShell (no necesita permisos de administrador):
#   powershell -ExecutionPolicy Bypass -File .\Install-Task.ps1

$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Get-Agenda.ps1'
$taskName = 'CalendarScreenSaverAgenda'

$action = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$script`""
$triggerStart = New-ScheduledTaskTrigger -AtLogOn
$triggerRepeat = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 30)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 5)

Register-ScheduledTask -TaskName $taskName -Action $action `
    -Trigger @($triggerStart, $triggerRepeat) -Settings $settings -Force | Out-Null

# Primera ejecución inmediata
Start-ScheduledTask -TaskName $taskName
Write-Output "Tarea '$taskName' programada cada 30 minutos."
