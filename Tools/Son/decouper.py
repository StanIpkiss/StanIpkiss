# Découpe des morceaux d'un long enregistrement : wav mono 44,1 kHz, début et fin en douceur (pas de clic), même niveau moyen pour tous (aucun ne ressort). Aucun EQ.
#   python -I Tools/Son/decouper.py <enregistrement> <dossier de sortie> Nom_01:debut:duree Nom_02:debut:duree … (secondes)
# Remplace les morceaux du même nom (exprès : refaire la découpe depuis l'original garde les mêmes fichiers dans Unity).
import os, re, subprocess, sys

source, sortie, morceaux = sys.argv[1], sys.argv[2], sys.argv[3:]
os.makedirs(sortie, exist_ok=True)
CRETE, MOYEN, ENTREE, FIN = -1.0, -26.0, 0.006, 0.15


def ffmpeg(*a):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-y', *a], capture_output=True, text=True, encoding='utf-8', errors='replace')
    if r.returncode:
        sys.exit(r.stderr[-600:])
    return r.stderr


for m in morceaux:
    nom, debut, duree = m.split(':')
    duree = float(duree)
    coupe = f'atrim={debut}:{float(debut) + duree},asetpts=PTS-STARTPTS,aformat=sample_rates=44100:channel_layouts=mono'
    mesure = ffmpeg('-i', source, '-af', coupe + ',volumedetect', '-f', 'null', '-')
    crete, moyen = (float(re.search(k + r'_volume: ([-\d.]+)', mesure).group(1)) for k in ('max', 'mean'))
    gain = min(CRETE - crete, MOYEN - moyen)
    ffmpeg('-i', source, '-af', f'{coupe},volume={gain:.2f}dB,afade=t=in:d={ENTREE},afade=t=out:st={duree - FIN}:d={FIN}',
           '-c:a', 'pcm_s16le', os.path.join(sortie, nom + '.wav'))
    print(f'{nom:20s} {debut:>6s} s  {duree:.2f} s  gain {gain:+.1f} dB')
