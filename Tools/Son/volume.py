# Volume perçu (grossier) de sons de sabots : niveau RMS (dBFS) sur les 150 premières ms (le coup, là où l'oreille juge le volume), et crête.
#   python -I volume.py "motif1/*.wav" "motif2/*.wav" ...
import sys, wave, struct, glob, math

def lire(chemin):
    with wave.open(chemin, 'rb') as w:
        n, larg, sr, ch = w.getnframes(), w.getsampwidth(), w.getframerate(), w.getnchannels()
        brut = w.readframes(n)
    return [e / 32768.0 for e in struct.unpack('<%dh' % (len(brut) // 2), brut)[::ch]], sr

for motif in sys.argv[1:]:
    rms, cretes = [], []
    for f in sorted(glob.glob(motif)):
        x, sr = lire(f)
        k = x[:int(sr * 0.15)]
        if not k:   # fichier vide : pas de division par zéro, il ne compte pas dans la moyenne
            print(f"{f} : vide, ignoré")
            continue
        rms.append(20 * math.log10(math.sqrt(sum(v * v for v in k) / len(k)) or 1e-9))
        cretes.append(20 * math.log10(max(abs(v) for v in x) or 1e-9))
    if rms:
        print(f"{motif:70s} {len(rms):2d}  RMS 150 ms {sum(rms) / len(rms):6.1f} dB (de {min(rms):.1f} à {max(rms):.1f})  crête {sum(cretes) / len(cretes):5.1f} dB")
