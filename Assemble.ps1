
$media="$dst\Multimedia"
$app="$media\resources\app"
$pl="$dst\Extensions\LogrosPC_8358f709-1f33-4d31-aba7-3627dc2d0717"
$ah="$dst\Extensions\AppHubWindows_38df66b1-552a-4f32-99e6-ba171ca389a1"
$theme='Sala_0ec670be-33ee-47b6-991c-ba639289b114'
New-Item -ItemType Directory -Force $media,$app,$pl,$ah|Out-Null
Copy-Item runtime\* $media -Recurse -Force
Copy-Item media\* $app -Recurse -Exclude *.cs -Force
Copy-Item vendor\node_modules $app -Recurse -Force
Copy-Item build\SalaPad.exe $app -Force
Copy-Item build\LogrosPC.dll,plugins\LogrosPC\extension.yaml $pl -Force
Copy-Item plugins\AppHub\* $ah -Force
Copy-Item vendor\*Builtin "$dst\Extensions" -Recurse -Force
Copy-Item licenses $dst -Recurse -Force
Copy-Item theme "$dst\Themes\Fullscreen\$theme" -Recurse -Force
$utf8=New-Object System.Text.UTF8Encoding($false)
function Save-Json($file,$data){[IO.File]::WriteAllText((Join-Path $pwd $file),($data|ConvertTo-Json -Depth 9),$utf8)}
Save-Json "$dst\config.json" @{Version=7;ScanLibInstallSizeOnLibUpdate=$false;FirstTimeWizardComplete=$true;Language='es_ES';StartInFullscreen=$true;DatabasePath='library';AutoBackupDir='Backup';CheckForLibraryUpdates=1;GuideControllerButtonSwitchesFullscreen=$false;AddonsPerfNoticeShown=$true}
Save-Json "$dst\fullscreenConfig.json" @{Theme=$theme;Rows=2;Columns=4;ShowClock=$true;EnableGameControllerSupport=$true;UsePrimaryDisplay=$true;ShowGameTitles=$false;MinimizeAfterGameStartup=$true;DarkenUninstalledGamesGrid=$false}


