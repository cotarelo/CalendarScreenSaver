# Lee los eventos de hoy desde Outlook de escritorio (COM) y escribe agenda.json.
# Trabajo = calendario predeterminado de la cuenta principal (normalmente Exchange/Outlook).
# Personal = el resto de calendarios de todas las cuentas (p. ej. Gmail añadido a Outlook).
# El salvapantallas lee %LOCALAPPDATA%\CalendarScreenSaver\agenda.json.

$ErrorActionPreference = 'Stop'

$outDir = Join-Path $env:LOCALAPPDATA 'CalendarScreenSaver'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outFile = Join-Path $outDir 'agenda.json'

function Write-Agenda($obj) {
    $obj | ConvertTo-Json -Depth 6 | Set-Content -Path $outFile -Encoding UTF8
}

try {
    $outlook = New-Object -ComObject Outlook.Application
    $ns = $outlook.GetNamespace('MAPI')
    $olFolderCalendar = 9

    $start = (Get-Date).Date
    $end = $start.AddDays(1)
    $filter = "[Start] >= '" + $start.ToString('MM/dd/yyyy HH:mm') + "' AND [End] <= '" + $end.ToString('MM/dd/yyyy HH:mm') + "'"

    function Get-Items($folder) {
        $items = $folder.Items
        $items.IncludeRecurrences = $true
        $items.Sort('[Start]')
        $restricted = $items.Restrict($filter)
        $list = @()
        foreach ($appt in $restricted) {
            $list += [pscustomobject]@{
                time   = if ($appt.AllDayEvent) { 'Todo el día' } else { $appt.Start.ToString('HH:mm') }
                title  = [string]$appt.Subject
                allDay = [bool]$appt.AllDayEvent
                start  = $appt.Start.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
                end    = $appt.End.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
            }
        }
        return ,$list
    }

    # Trabajo: calendario predeterminado de la cuenta principal.
    $defaultCal = $ns.GetDefaultFolder($olFolderCalendar)
    $work = Get-Items $defaultCal
    $defaultPath = $defaultCal.FolderPath

    # Personal: todos los demás calendarios de todas las cuentas.
    $personal = @()
    foreach ($store in $ns.Stores) {
        try {
            $root = $store.GetRootFolder()
            $cals = @()
            foreach ($f in $root.Folders) {
                if ($f.DefaultItemType -eq 1) { $cals += $f }   # olAppointmentItem
                foreach ($sub in $f.Folders) {
                    if ($sub.DefaultItemType -eq 1) { $cals += $sub }
                }
            }
            foreach ($cal in $cals) {
                if ($cal.FolderPath -ne $defaultPath) {
                    $personal += Get-Items $cal
                }
            }
        } catch {
            # Algunas cuentas (p. ej. archivos PST sin calendario) no tienen raíz legible.
        }
    }
    $personal = $personal | Sort-Object start

    Write-Agenda @{
        updated  = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        work     = @($work)
        personal = @($personal)
    }
}
catch {
    Write-Agenda @{
        updated = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        error   = 'outlook_unavailable'
        detail  = $_.Exception.Message
    }
    exit 1
}
