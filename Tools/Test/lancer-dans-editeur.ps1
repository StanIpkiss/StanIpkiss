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
        # Fichier vide (en cours d'écriture par l'éditeur) : Get-Content -Raw rend $null, on attend le tour suivant.
        $brut = Get-Content $etat -Raw -ErrorAction SilentlyContinue
        if ($null -eq $brut) { continue }
        $texte = $brut.Trim()
        if ($texte -ne $dernier) { Write-Host "Éditeur : $texte"; $dernier = $texte }
        if ($texte.StartsWith("fini") -or $texte.StartsWith("refus")) { break }
    } elseif (Test-Path $demande) {
        if ($dernier -ne "attente") { Write-Host "En attente de l'éditeur (pas en mode Play, compilation finie)..."; $dernier = "attente" }
    }
}
if (Test-Path $demande) { Remove-Item -Force $demande; Write-Host "Délai dépassé : demande retirée (l'éditeur ne l'a pas prise)."; exit 2 }
if ($dernier.StartsWith("refus")) {
    # Refusé par l'éditeur (scripts qui ne compilent pas, essais pas permis) : l'état contient la raison et les erreurs.
    Get-Content $etat -Encoding UTF8
    exit 2
}
if (-not $dernier.StartsWith("fini")) { Write-Host "Délai dépassé ($DelaiMax s) : l'essai n'est pas fini (monter -DelaiMax au-dessus de la somme des DureeMax des scénarios)."; exit 2 }
# Code de sortie : 0 tout réussi, 1 un échec (ou pas de rapport), 2 délai dépassé.
$rapport = Join-Path $dossier "derniere\rapport.txt"
if (-not (Test-Path $rapport)) { Write-Host "Pas de rapport."; exit 1 }
# Un rapport plus vieux que la demande est celui d'un essai d'avant : ne pas le lire comme le résultat de celui-ci.
if ((Get-Item $rapport).LastWriteTime -lt $debut.AddSeconds(-5)) { Write-Host "Le rapport date d'avant cette demande ($((Get-Item $rapport).LastWriteTime.ToString('HH:mm:ss'))) : l'essai n'a pas tourné."; exit 1 }
$contenu = Get-Content $rapport -Encoding UTF8
$contenu
if ($contenu | Select-String -Pattern "CHEC|ERREUR DU BANC" -Quiet) { exit 1 }
exit 0
