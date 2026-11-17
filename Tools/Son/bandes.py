# Part d'énergie par bande (filtres du 1er ordre, en cascade) : graves < 250 Hz (le « poids »), médiums 250 Hz - 2 kHz, aigus > 2 kHz.
import sys, wave, struct, glob, math

def lire(chemin):
    with wave.open(chemin, 'rb') as w:
        n, larg, sr, ch = w.getnframes(), w.getsampwidth(), w.getframerate(), w.getnchannels()
        brut = w.readframes(n)
    if larg == 2:
        ech = [e / 32768.0 for e in struct.unpack('<%dh' % (len(brut) // 2), brut)]
    elif larg == 3:
        ech = [int.from_bytes(brut[i:i + 3], 'little', signed=True) / 8388608.0 for i in range(0, len(brut), 3)]
    elif larg == 4:   # 32 bits entiers (le module wave ne lit que le PCM entier)
        ech = [e / 2147483648.0 for e in struct.unpack('<%di' % (len(brut) // 4), brut)]
    else:
        raise ValueError(f"{chemin} : {larg * 8} bits non pris en charge (16, 24 ou 32 bits)")
    return ech[::ch], sr

def passe_bas(x, fc, sr, ordre=2):
    a = 1 - math.exp(-2 * math.pi * fc / sr)
    for _ in range(ordre):
        y, s = [], 0.0
        for v in x:
            s += a * (v - s); y.append(s)
        x = y
    return x

def bandes(chemin):
    x, sr = lire(chemin)
    tot = sum(v * v for v in x) or 1e-12
    bas = passe_bas(x, 250, sr)
    moyen = passe_bas(x, 2000, sr)
    eg = sum(v * v for v in bas) / tot
    em = sum((m - b) ** 2 for m, b in zip(moyen, bas)) / tot
    ea = sum((v - m) ** 2 for v, m in zip(x, moyen)) / tot
    return eg, em, ea

for motif in sys.argv[1:]:
    res = [bandes(f) for f in sorted(glob.glob(motif))]
    if not res: continue
    m = [sum(r[i] for r in res) / len(res) for i in range(3)]
    print(f"{motif:60s} {len(res):2d}  graves {m[0] * 100:5.1f} %  médiums {m[1] * 100:5.1f} %  aigus {m[2] * 100:5.1f} %")
