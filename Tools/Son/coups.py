# Repère les coups (attaques) dans des wav mono 16/24 bits : enveloppe par 5 ms, montée au-dessus de 30 % du max, 60 ms mini entre deux coups.
import sys, wave, struct, os, glob

def lire(chemin):
    with wave.open(chemin, 'rb') as w:
        n, larg, sr, ch = w.getnframes(), w.getsampwidth(), w.getframerate(), w.getnchannels()
        brut = w.readframes(n)
    if larg == 2:
        ech = struct.unpack('<%dh' % (len(brut) // 2), brut)
        m = 32768.0
    elif larg == 3:
        ech = [int.from_bytes(brut[i:i + 3], 'little', signed=True) for i in range(0, len(brut), 3)]
        m = 8388608.0
    else:
        ech = struct.unpack('<%di' % (len(brut) // 4), brut)
        m = 2147483648.0
    ech = ech[::ch]
    return [abs(e) / m for e in ech], sr, larg * 8

def coups(chemin):
    e, sr, bits = lire(chemin)
    pas = int(sr * 0.005)
    env = [max(e[i:i + pas]) for i in range(0, len(e), pas)]
    top = max(env) or 1e-9
    seuil, res, dernier = 0.3 * top, [], -1e9
    for i in range(1, len(env)):
        t = i * 0.005
        if env[i] >= seuil and env[i - 1] < seuil and t - dernier > 0.06:
            res.append(round(t, 3)); dernier = t
    if env[0] >= seuil: res.insert(0, 0.0)
    return len(e) / sr, res, 20 * __import__('math').log10(top), bits

for motif in sys.argv[1:]:
    for f in sorted(glob.glob(motif)):
        d, c, crete, bits = coups(f)
        print(f"{os.path.basename(f):42s} {d:5.2f}s {bits}b crête {crete:5.1f} dB  coups {len(c)} : {c}")
