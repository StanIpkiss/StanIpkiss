# Lance des scénarios du banc DANS l'éditeur ouvert de Benjamin (sa scène, son état), pas dans le miroir. Il faut qu'il ait coché
# « Ranch > Tests > Laisser Claude lancer les essais ici ». L'essai attend qu'il ne soit plus en mode Play.
#   .\Tools\Test\lancer-dans-editeur.ps1 -Scenarios JoueurCorps
param(
    [string[]]$Scenarios = @(),
    [string]$Projet = "C:\Users\benja\DontTouchMyRanch",
    [int]$DelaiMax = 300
)
$dossier = Join-Path $Projet "Logs\Tests"
$demande = Join-Path $dossier "demande_editeur.txt"
$etat = Join-Path $dossier "etat_editeur.txt"
New-Item -ItemType Directory -Force $dossier | Out-Null
if (Test-Path $etat) { Remove-Item -Force $etat }
Set-Content -Path $demande -Value ($Scenarios -join ",") -Encoding ascii
Write-Host "Demande posée pour l'éditeur : $($Scenarios -join ', ')"
# Unity ne travaille presque plus quand sa fenêtre n'est pas au premier plan (Benjamin devait cliquer dessus) : on la met devant.
$unity = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*$Projet*" } | Select-Object -First 1
if ($unity) {
    $shell = New-Object -ComObject WScript.Shell
    if ($shell.AppActivate([int]$unity.ProcessId)) { Write-Host "Fenêtre Unity mise au premier plan." }
}
$debut = Get-Date
$dernier = ""
while (((Get-Date) - $debut).TotalSeconds -lt $DelaiMax) {
    Start-Sleep -Seconds 2
    if (Test-Path $etat) {
        $texte = (Get-Content $etat -Raw).Trim()
        if ($texte -ne $dernier) { Write-Host "Éditeur : $texte"; $dernier = $texte }
        if ($texte.StartsWith("fini") -or $texte.StartsWith("refus")) { break }
    } elseif (Test-Path $demande) {
        if ($dernier -ne "attente") { Write-Host "En attente de l'éditeur (pas en mode Play, compilation finie)..."; $dernier = "attente" }
    }
}
if (Test-Path $demande) { Remove-Item -Force $demande; Write-Host "Délai dépassé : demande retirée (l'éditeur ne l'a pas prise)."; exit 2 }
$rapport = Join-Path $dossier "derniere\rapport.txt"
if (Test-Path $rapport) { Get-Content $rapport } else { Write-Host "Pas de rapport." }
