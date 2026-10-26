# Les fiches de Docs/ en retard sur leur code : pour chaque fiche de l'index, compare sa date « Relu le » à la date du dernier changement
# des scripts de son dossier (dernier commit, ou fichier modifié non commité). Une fiche fausse est pire que pas de fiche (Docs/INDEX.md).
#   .\Tools\Docs\fiches-a-relire.ps1
param([string]$Projet = (Resolve-Path "$PSScriptRoot\..\..").Path)

$index = Get-Content (Join-Path $Projet "Docs\INDEX.md") -Encoding UTF8
$enRetard = 0
foreach ($ligne in $index) {
    # | [Joueur](Joueur.md) | ... | `Joueur` |   (dossiers de scripts entre accents graves dans la dernière colonne)
    if ($ligne -notmatch '^\| \[[^\]]+\]\(([^)]+\.md)\) \|.*\| ([^|]*) \|\s*$') { continue }
    $nomFiche = $Matches[1]
    $fiche = Join-Path $Projet "Docs\$nomFiche"
    $dossiers = [regex]::Matches($Matches[2], '`([^`]+)`') | ForEach-Object { $_.Groups[1].Value }
    if (-not (Test-Path $fiche) -or -not $dossiers) { continue }

    $texte = Get-Content $fiche -Raw -Encoding UTF8
    $relu = if ($texte -match 'Relu le (\d{4}-\d{2}-\d{2})') { [datetime]$Matches[1] } else { [datetime]'2026-10-16' }

    $dernier = [datetime]::MinValue; $quoi = ""
    foreach ($d in $dossiers) {
        $chemin = if ($d -like "Editor*") { "Assets\Ranch\$d" } else { "Assets\Ranch\Scripts\$d" }
        $plein = Join-Path $Projet $chemin
        if (-not (Test-Path $plein)) { continue }
        Get-ChildItem $plein -Recurse -Filter *.cs | ForEach-Object {
            if ($_.LastWriteTime -gt $dernier) { $dernier = $_.LastWriteTime; $quoi = $_.Name }
        }
    }
    if ($dernier.Date -gt $relu.Date) {
        $enRetard++
        Write-Host ("{0,-16} relue le {1:yyyy-MM-dd}, code changé le {2:yyyy-MM-dd} ({3})" -f $nomFiche, $relu, $dernier, $quoi)
    }
}
if ($enRetard -eq 0) { Write-Host "Toutes les fiches sont à jour." } else { Write-Host "$enRetard fiche(s) à relire." }
