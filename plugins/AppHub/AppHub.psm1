# AppHub Windows for Playnite 10 / Windows PowerShell 5.1.
# No network requests, downloads, administrator permissions or application execution during scan.
$script:Rules = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'rules.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$script:Prefix = 'apphub-windows:'
$script:Busy = $false
$script:Log = $null
try { $script:Log = [Playnite.SDK.LogManager]::GetLogger() } catch {}
function Write-AppHubLog($Message) {
    if ($script:Log) { $script:Log.Warn([string]$Message) }
}
function Normalize-AppName([string]$Name) {
    return ($Name.Trim() -replace '\s+',' ').ToLowerInvariant()
}
function Find-AppRule([string]$Name,[string]$Path) {
    $n = Normalize-AppName $Name
    $exe = [IO.Path]::GetFileNameWithoutExtension($Path)
    foreach ($r in $script:Rules) {
        if (($r[3] -split '\|') -contains $n) { return ,$r }
    }
    foreach ($r in $script:Rules) {
        if ($exe -and (($r[2] -split '\|') -contains $exe)) { return ,$r }
    }
    return $null
}
function Test-LocalExe([string]$Path) {
    if (!$Path -or $Path -notmatch '^[a-zA-Z]:\\' -or $Path -notmatch '\.exe$') { return $false }
    if ([IO.Path]::GetFileNameWithoutExtension($Path) -match '^(cmd|powershell|pwsh|wscript|cscript|mshta|rundll32|regsvr32|msiexec|explorer|setup|install|uninstall.*|unins\d*|updater|crashpad_handler)$') { return $false }
    return (Test-Path -LiteralPath $Path -PathType Leaf)
}
function New-Candidate([string]$Name,[string]$Path,[string]$Arguments,[string]$Working,[bool]$Broad,[string]$Kind='File') {
    if (!$Path -or !$Name -or $Name -match '(?i)\b(uninstall|desinstalar|uninstaller|setup|installer|update|updater|repair|readme|documentation|help|manual|support)\b') { return }
    $Path = [Environment]::ExpandEnvironmentVariables($Path.Trim().Trim('"'))
    if ($Kind -eq 'File' -and !(Test-LocalExe $Path)) { return }
    $rule = Find-AppRule $Name $Path
    if (!$rule -and !$Broad) { return }
    if ($Kind -eq 'File' -and [IO.Path]::GetFileName($Path) -ieq 'Update.exe') {
        if (!$rule -or $rule[0] -notmatch '^Discord' -or $Arguments -notmatch '^--processStart\s+"?Discord(?:PTB|Canary)?\.exe"?$') { return }
    }
    if ($Kind -eq 'File' -and [IO.Path]::GetFileName($Path) -match '^Playnite\.(DesktopApp|FullscreenApp)\.exe$') { return }
    if ($Name -match '^(Playnite|AnyFSE)(\b|$)') { return }
    if ($rule) { $Name = $rule[0]; $cat = $rule[1]; $key = 'name:' + (Normalize-AppName $Name) }
    else { $cat = 'Otras aplicaciones'; $key = 'path:' + $Path.ToLowerInvariant() + '|' + $Arguments.Trim() }
    if ($Kind -eq 'File') {
        $Working = [Environment]::ExpandEnvironmentVariables($Working)
        if (!$Working -or !(Test-Path -LiteralPath $Working -PathType Container)) { $Working = [IO.Path]::GetDirectoryName($Path) }
    }
    [pscustomobject]@{ Name=$Name; Category=$cat; Key=$key; Path=$Path; Arguments=$Arguments; Working=$Working; Kind=$Kind }
}
function Get-AppCandidates([bool]$Broad) {
    $seen = @{}
    # Start menu links: user-specific first; launch target and arguments are preserved.
    $shell = New-Object -ComObject WScript.Shell
    try {
        foreach ($root in @([Environment]::GetFolderPath('Programs'),[Environment]::GetFolderPath('CommonPrograms'),[Environment]::GetFolderPath('DesktopDirectory'),[Environment]::GetFolderPath('CommonDesktopDirectory'))) {
            if (!$root -or !(Test-Path -LiteralPath $root)) { continue }
            foreach ($link in @(Get-ChildItem -LiteralPath $root -Filter '*.lnk' -File -Recurse:($root -in @([Environment]::GetFolderPath('Programs'),[Environment]::GetFolderPath('CommonPrograms'))) -ErrorAction SilentlyContinue | Sort-Object FullName)) {
                $sc = $null
                try {
                    $sc = $shell.CreateShortcut($link.FullName)
                    $c = New-Candidate $link.BaseName $sc.TargetPath $sc.Arguments $sc.WorkingDirectory $Broad
                    if ($c -and !$seen.ContainsKey($c.Key)) { $seen[$c.Key] = $c }
                } catch { Write-AppHubLog "AppHub shortcut: $($_.Exception.Message)" }
                finally { if ($sc -and [Runtime.InteropServices.Marshal]::IsComObject($sc)) { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($sc) } }
            }
        }
    } finally { if ($shell) { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($shell) } }
    # Windows registered executable paths. Only known applications, not arbitrary commands.
    foreach ($root in @('HKCU:\Software\Microsoft\Windows\CurrentVersion\App Paths','HKLM:\Software\Microsoft\Windows\CurrentVersion\App Paths','HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths')) {
        foreach ($entry in @(Get-ChildItem -LiteralPath $root -ErrorAction SilentlyContinue)) {
            try {
                $p = [string]$entry.GetValue('')
                $c = New-Candidate ([IO.Path]::GetFileNameWithoutExtension($entry.PSChildName)) $p '' '' $false
                if ($c -and !$seen.ContainsKey($c.Key)) { $seen[$c.Key] = $c }
            } catch {}
        }
    }
    # Uninstall registry: read display-icon paths of known apps only; never run uninstall strings.
    foreach ($root in @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall','HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall','HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall')) {
        foreach ($entry in @(Get-ChildItem -LiteralPath $root -ErrorAction SilentlyContinue)) {
            try {
                $v = Get-ItemProperty -LiteralPath $entry.PSPath -ErrorAction Stop
                if (!$v.DisplayName) { continue }
                $r = Find-AppRule $v.DisplayName ''
                if (!$r) { continue }
                $p = ([string]$v.DisplayIcon -replace ',\s*-?\d+$','').Trim().Trim('"')
                $base = [IO.Path]::GetFileNameWithoutExtension($p)
                if (!(($r[2] -split '\|') -contains $base)) { continue }
                $c = New-Candidate $r[0] $p '' '' $false
                if ($c -and !$seen.ContainsKey($c.Key)) { $seen[$c.Key] = $c }
            } catch {}
        }
    }
    # Common per-user / machine installation paths. No full disk scans.
    $pf = $env:ProgramFiles
    $pf86 = ${env:ProgramFiles(x86)}
    $local = $env:LOCALAPPDATA
    $standard = @(
        @('Discord', "$local\Discord\Update.exe", '--processStart Discord.exe'),
        @('Discord PTB', "$local\DiscordPTB\Update.exe", '--processStart DiscordPTB.exe'),
        @('Discord Canary', "$local\DiscordCanary\Update.exe", '--processStart DiscordCanary.exe'),
        @('Parsec', "$pf\Parsec\parsecd.exe", ''),
        @('Parsec', "$local\Parsec\parsecd.exe", ''),
        @('RHI', "$local\Programs\RHI\RHI.exe", ''),
        @('RHI', "$pf\RHI\RHI.exe", ''),
        @('Google Chrome', "$pf\Google\Chrome\Application\chrome.exe", ''),
        @('Google Chrome', "$local\Google\Chrome\Application\chrome.exe", ''),
        @('Microsoft Edge', "$pf86\Microsoft\Edge\Application\msedge.exe", ''),
        @('Mozilla Firefox', "$pf\Mozilla Firefox\firefox.exe", ''),
        @('Brave', "$pf\BraveSoftware\Brave-Browser\Application\brave.exe", ''),
        @('Brave', "$local\BraveSoftware\Brave-Browser\Application\brave.exe", ''),
        @('VLC', "$pf\VideoLAN\VLC\vlc.exe", ''),
        @('Spotify', "$env:APPDATA\Spotify\Spotify.exe", ''),
        @('Telegram', "$env:APPDATA\Telegram Desktop\Telegram.exe", ''),
        @('Visual Studio Code', "$local\Programs\Microsoft VS Code\Code.exe", '')
    )
    foreach ($item in $standard) {
        $c = New-Candidate $item[0] $item[1] $item[2] '' $false
        if ($c -and !$seen.ContainsKey($c.Key)) { $seen[$c.Key] = $c }
    }
    # Microsoft Store apps / registered packaged apps (known names only).
    try {
        foreach ($a in @(Get-StartApps -ErrorAction Stop)) {
            if ($a.AppID -notmatch '^[\w.\-]+![\w.\-]+$') { continue }
            $c = New-Candidate $a.Name ("shell:AppsFolder\" + $a.AppID) '' '' $false 'Packaged'
            if ($c -and !$seen.ContainsKey($c.Key)) { $seen[$c.Key] = $c }
        }
    } catch { Write-AppHubLog "AppHub packaged apps: $($_.Exception.Message)" }
    return $seen.Values
}
function Get-LaunchKey([string]$Path,[string]$Arguments) {
    return ([Environment]::ExpandEnvironmentVariables($Path).Trim().Trim('"').ToLowerInvariant() + '|' + $Arguments.Trim())
}
function New-AppAction($Candidate) {
    $a = New-Object Playnite.SDK.Models.GameAction
    $a.Name = 'Abrir'
    $a.IsPlayAction = $true
    $a.Type = [Playnite.SDK.Models.GameActionType]::File
    if ($Candidate.Kind -eq 'Packaged') {
        $a.Path = Join-Path $env:WINDIR 'explorer.exe'
        $a.Arguments = $Candidate.Path
        $a.TrackingMode = [Playnite.SDK.Models.TrackingMode]::OriginalProcess
    } else {
        $a.Path = $Candidate.Path
        $a.Arguments = $Candidate.Arguments
        $a.WorkingDir = $Candidate.Working
    }
    return $a
}
function Save-AppIcon($Database,$Game,$Candidate) {
    if ($Game.Icon) { return }
    $temp = Join-Path ([IO.Path]::GetTempPath()) ('apphub-' + [guid]::NewGuid().ToString() + '.png')
    $icon = $null; $bitmap = $null
    try {
        Add-Type -AssemblyName System.Drawing -ErrorAction Stop
        if ($Candidate.Kind -eq 'Packaged') {
            $aumid = $Candidate.Path.Substring('shell:AppsFolder\'.Length)
            $parts = $aumid.Split('!')
            $pkg = Get-AppxPackage -ErrorAction Stop | Where-Object { $_.PackageFamilyName -eq $parts[0] } | Select-Object -First 1
            if (!$pkg) { return }
            [xml]$manifest = Get-Content -LiteralPath (Join-Path $pkg.InstallLocation 'AppxManifest.xml') -Raw -ErrorAction Stop
            $appNode = $manifest.SelectNodes("//*[local-name()='Application']") | Where-Object { $_.Id -eq $parts[1] } | Select-Object -First 1
            if (!$appNode) { return }
            $visual = $appNode.SelectSingleNode("*[local-name()='VisualElements']")
            if (!$visual) { return }
            $logo = $visual.GetAttribute('Square44x44Logo')
            if (!$logo) { $logo = $visual.GetAttribute('Square150x150Logo') }
            if (!$logo) { return }
            $path = Join-Path $pkg.InstallLocation $logo
            if (!(Test-Path -LiteralPath $path)) {
                $stem = [IO.Path]::GetFileNameWithoutExtension($path)
                $variants = @(Get-ChildItem -LiteralPath ([IO.Path]::GetDirectoryName($path)) -Filter ($stem + '*.png') -File -ErrorAction SilentlyContinue | Sort-Object Length -Descending)
                if (!$variants.Count) { return }
                $path = $variants[0].FullName
            }
            $bitmap = New-Object System.Drawing.Bitmap -ArgumentList $path
            $bitmap.Save($temp,[Drawing.Imaging.ImageFormat]::Png)
            $Game.Icon = $Database.AddFile($temp,$Game.Id)
            return
        }
        $iconPath = $Candidate.Path
        if ($Candidate.Name -match '^Discord' -and [IO.Path]::GetFileName($iconPath) -ieq 'Update.exe') {
            $root = [IO.Path]::GetDirectoryName($iconPath)
            $app = @(Get-ChildItem -LiteralPath $root -Directory -Filter 'app-*' -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | ForEach-Object {
                Get-ChildItem -LiteralPath $_.FullName -File -Filter 'Discord*.exe' -ErrorAction SilentlyContinue | Where-Object { $_.BaseName -match '^Discord(PTB|Canary)?$' }
            } | Select-Object -First 1)
            if ($app.Count -gt 0) { $iconPath = $app[0].FullName }
        }
        $icon = [Drawing.Icon]::ExtractAssociatedIcon($iconPath)
        if (!$icon) { return }
        $bitmap = $icon.ToBitmap()
        $bitmap.Save($temp,[Drawing.Imaging.ImageFormat]::Png)
        $Game.Icon = $Database.AddFile($temp,$Game.Id)
    } catch { Write-AppHubLog "AppHub icon $($Candidate.Name): $($_.Exception.Message)" }
    finally {
        if ($bitmap) { $bitmap.Dispose() }
        if ($icon) { $icon.Dispose() }
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force -ErrorAction SilentlyContinue }
    }
}
function Get-AppCategory($Database,[string]$Name) {
    $group = switch ($Name) { 'Apps - Comunicacion' {'Comunicaciones'} 'Apps - Navegadores' {'Navegadores'} 'Apps - Emuladores' {'Emuladores'} default {'Apps'} }
    return $Database.Categories.Add($group)
}
function Ensure-AppPreset($Database,$Category) { }
function Sync-AppHub([bool]$Interactive,[bool]$Broad) {
    if ($script:Busy) { return }
    $script:Busy = $true
    $added = 0; $updated = 0; $skipped = 0; $errors = 0
    $db = $PlayniteAPI.Database
    try {
        if (!$db.IsOpen) { return }
        $candidates = @(Get-AppCandidates $Broad | Sort-Object Name)
        if ($candidates.Count -eq 0) {
            if ($Interactive) { $PlayniteAPI.Dialogs.ShowMessage('No se encontraron aplicaciones compatibles.') }
            return
        }
        $allCat = Get-AppCategory $db 'Apps - Todas'
        $existing = @{}; $names = @{}; $launches = @{}
        foreach ($g in @($db.Games)) {
            if ($g.GameId -and $g.GameId.StartsWith($script:Prefix)) { $existing[$g.GameId] = $g }
            if ($g.Name) { $names[(Normalize-AppName $g.Name)] = $true }
            foreach ($a in @($g.GameActions)) {
                if ($a -and $a.Path -and $a.IsPlayAction -and $a.Type -eq [Playnite.SDK.Models.GameActionType]::File) {
                    $launches[(Get-LaunchKey $a.Path $a.Arguments)] = $g
                }
            }
        }
        $db.BeginBufferUpdate()
        try {
            try { Ensure-AppPreset $db $allCat } catch { Write-AppHubLog "AppHub preset: $($_.Exception.Message)" }
            foreach ($c in $candidates) {
                try {
                    $id = $script:Prefix + $c.Key
                    $action = New-AppAction $c
                    $launchKey = Get-LaunchKey $action.Path $action.Arguments
                    if ($existing.ContainsKey($id)) {
                        $g = $existing[$id]
                        if ($g.IsRunning -or $g.IsLaunching) { $skipped++; continue }
                        $old = @($g.GameActions | Where-Object { $_.IsPlayAction } | Select-Object -First 1)
                        # Preserve user edits, except repair the auto-generated action if its target disappeared.
                        $changed = $false
                        if ($old.Count -eq 1 -and $old[0].Name -eq 'Abrir' -and $old[0].Type -eq [Playnite.SDK.Models.GameActionType]::File -and !(Test-Path -LiteralPath $old[0].Path -PathType Leaf)) {
                            $old[0].Path = $action.Path; $old[0].Arguments = $action.Arguments; $old[0].WorkingDir = $action.WorkingDir
                            $old[0].TrackingMode = $action.TrackingMode; $changed = $true
                        }
                        if (!$g.IsInstalled) { $g.IsInstalled = $true; $changed = $true }
                        if (!$g.Icon) { Save-AppIcon $db $g $c; if ($g.Icon) { $changed = $true } }
                        if ($changed) { $db.Games.Update($g); $updated++ } else { $skipped++ }
                        continue
                    }
                    if ($launches.ContainsKey($launchKey)) {
                        $manual = $launches[$launchKey]
                        if ($manual.IsCustomGame -and (Normalize-AppName $manual.Name) -eq (Normalize-AppName $c.Name)) {
                            $cat = Get-AppCategory $db ('Apps - ' + $c.Category)
                            try { Ensure-AppPreset $db $cat } catch { Write-AppHubLog "AppHub preset: $($_.Exception.Message)" }
                            if (!$manual.CategoryIds) { $manual.CategoryIds = New-Object 'System.Collections.Generic.List[System.Guid]' }
                            $changed = $false
                            foreach ($cid in @($allCat.Id,$cat.Id)) {
                                if (!$manual.CategoryIds.Contains($cid)) { $manual.CategoryIds.Add($cid); $changed = $true }
                            }
                            if ($changed) { $db.Games.Update($manual); $updated++ } else { $skipped++ }
                        } else { $skipped++ }
                        continue
                    }
                    if ($names.ContainsKey((Normalize-AppName $c.Name))) { $skipped++; continue }
                    $cat = Get-AppCategory $db ('Apps - ' + $c.Category)
                    try { Ensure-AppPreset $db $cat } catch { Write-AppHubLog "AppHub preset: $($_.Exception.Message)" }
                    $g = New-Object Playnite.SDK.Models.Game
                    $g.Id = [guid]::NewGuid(); $g.Name = $c.Name; $g.GameId = $id; $g.IsInstalled = $true; $g.IncludeLibraryPluginAction = $false
                    $g.CategoryIds = New-Object 'System.Collections.Generic.List[System.Guid]'
                    if ($cat.Id -ne $allCat.Id) { $g.CategoryIds.Add($cat.Id) } else { $g.CategoryIds.Add($allCat.Id) }
                    $g.GameActions = New-Object 'System.Collections.ObjectModel.ObservableCollection[Playnite.SDK.Models.GameAction]'
                    $g.GameActions.Add($action)
                    if ($c.Kind -eq 'File') { $g.InstallDirectory = $c.Working }
                    $db.Games.Add($g)
                    Save-AppIcon $db $g $c
                    if ($g.Icon) { $g.CoverImage=$g.Icon; $db.Games.Update($g) }
                    $names[(Normalize-AppName $c.Name)] = $true; $launches[$launchKey] = $g; $existing[$id] = $g
                    $added++
                } catch { $errors++; Write-AppHubLog "AppHub $($c.Name): $($_.Exception.Message)" }
            }
        } finally { $db.EndBufferUpdate() }
        if ($Interactive) { $PlayniteAPI.Dialogs.ShowMessage("AppHub Windows: nuevas $added; actualizadas $updated; existentes/omitidas $skipped; errores $errors.") }
    } catch {
        Write-AppHubLog "AppHub sync: $($_.Exception.Message)"
        if ($Interactive) { $PlayniteAPI.Dialogs.ShowMessage("Error AppHub: $($_.Exception.Message)") }
    } finally { $script:Busy = $false }
}
function GetMainMenuItems($argsFromPlaynite) {
    $m = New-Object Playnite.SDK.Plugins.ScriptMainMenuItem
    $m.Description = 'Actualizar aplicaciones'
    $m.MenuSection = '@AppHub Windows'
    $m.FunctionName = 'InvokeAppHubSync'
    $m
    $m2 = New-Object Playnite.SDK.Plugins.ScriptMainMenuItem
    $m2.Description = 'Importar tambien otros accesos EXE del menu Inicio'
    $m2.MenuSection = '@AppHub Windows'
    $m2.FunctionName = 'InvokeAppHubBroad'
    $m2
}
function InvokeAppHubSync($argsFromPlaynite) { Sync-AppHub $true $false }
function InvokeAppHubBroad($argsFromPlaynite) { Sync-AppHub $true $true }
function OnApplicationStarted($argsFromPlaynite) { Sync-AppHub $false $false }
function OnLibraryUpdated($argsFromPlaynite) { Sync-AppHub $false $false }
Export-ModuleMember -Function *

