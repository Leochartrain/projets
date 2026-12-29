# Vérification unique avant un commit important : compilation, tests, sources et licences, essai des quatre saisons.
# -Rapide : sans l'essai en fenêtre (environ une minute de moins).
param([switch]$Rapide)
. "$PSScriptRoot\env.ps1"
$fail = 0
function Step($name, $ok) { if ($ok) { "OK    $name" } else { "ECHEC $name"; $script:fail = 1 } }
Set-Location $Root

& $Dotnet build "$Root\game\SousBois.csproj" -v q | Select-String ' error ' | Select-Object -First 5; Step 'compilation du jeu' ($LASTEXITCODE -eq 0)
& $Dotnet build "$Root\tools\ethology\Ethology.csproj" -c Release -v q | Select-String ' error ' | Select-Object -First 5; Step 'compilation des outils' ($LASTEXITCODE -eq 0)
$t = & $Dotnet test "$Root\tests\SousBois.Sim.Tests" -c Release -v q; Step 'tests de la simulation' ($LASTEXITCODE -eq 0)
$t | Select-String '\[FAIL\]|Passed!|Failed!|error' | ForEach-Object { $_.Line.Trim() } | Select-Object -First 12

$godot = Get-ChildItem "$Root\src" -Recurse -Include *.cs, *.csproj | Where-Object FullName -notmatch '\\(obj|bin)\\' | Select-String 'Godot\.|using Godot'
Step 'simulation sans Godot' (-not $godot)
$credits = (& py -I "$Root\tools\credits.py") -join ' '; Step "sources et licences ($credits)" ($credits -match ' 0 sans fiche')

if (-not $Rapide) {
    $log = "$Root\captures\essai.log"
    $p = Start-Process $GodotConsole -ArgumentList "--path `"$Root\game`" --windowed --resolution 1920x1080 -- --essai=$($Root.Replace('\','/'))/captures/" -PassThru -NoNewWindow -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $null = $p.Handle; if (-not $p.WaitForExit(180000)) { $p.Kill() }
    $l = Get-Content $log, "$log.err" -Encoding utf8; $seasons = @($l | Select-String '^ESSAI')
    $bad = $l | Select-String 'Exception|SHADER ERROR|SCRIPT ERROR|^ERROR: (?!.*(leaked|RID alloc|static string|Pages in use))'
    Step 'essai des quatre saisons' ($seasons.Count -ge 5 -and -not $bad)
    $seasons | ForEach-Object { '      ' + $_.Line }; $bad | Select-Object -First 5 | ForEach-Object { $_.Line }
}
exit $fail
