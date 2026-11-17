# Remonte (ou baisse) le volume de wav mono 16 bits, fichier par fichier, sans toucher au timbre : vise un RMS (dBFS) sur les 150 premières ms (le coup),
# sans dépasser -1 dBFS de crête. Écrit les copies dans le dossier de sortie, sous le nom <base>_fort.wav (le fichier source n'est pas touché).
#   python -I normaliser.py <sortie> <rms visé, ex. -17> fichiers...
import sys, wave, struct, math, os

sortie, vise = sys.argv[1], float(sys.argv[2])
os.makedirs(sortie, exist_ok=True)
for chemin in sys.argv[3:]:
    with wave.open(chemin, 'rb') as w:
        n, larg, sr, ch = w.getnframes(), w.getsampwidth(), w.getframerate(), w.getnchannels()
        brut = w.readframes(n)
    assert larg == 2, chemin
    x = [e / 32768.0 for e in struct.unpack('<%dh' % (len(brut) // 2), brut)[::ch]]
    k = x[:int(sr * 0.15)]
    # vide ou silencieux : rien à remonter (et pas de division par zéro), le fichier est sauté
    if not k or max(abs(v) for v in x) == 0:
        print(f"{os.path.basename(chemin):40s} sauté : fichier vide ou silencieux")
        continue
    rms = 20 * math.log10(math.sqrt(sum(v * v for v in k) / len(k)) or 1e-9)
    crete = 20 * math.log10(max(abs(v) for v in x) or 1e-9)
    gain = min(vise - rms, -1.0 - crete)
    g = 10 ** (gain / 20.0)
    data = struct.pack('<%dh' % len(x), *[max(-32768, min(32767, int(round(v * g * 32767)))) for v in x])
    nom = os.path.splitext(os.path.basename(chemin))[0].replace('_Master', '') + '_fort.wav'
    with wave.open(os.path.join(sortie, nom), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(data)
    print(f"{nom:40s} gain {gain:+5.1f} dB (RMS {rms:.1f} -> {rms + gain:.1f}, crête {crete:.1f} -> {crete + gain:.1f})")
