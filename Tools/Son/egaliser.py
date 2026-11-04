# Égalise des wav mono 16 bits (lecture seule des sources) : plateau grave (+gain sous f) et plateau aigu (-gain au-dessus de f), filtres biquad
# (RBJ Audio EQ Cookbook), puis crête ramenée à -1 dBFS. Écrit les copies dans le dossier de sortie, sous le nom <base>_grave.wav.
#   python -I egaliser.py <sortie> <graves_dB> <f_graves> <aigus_dB> <f_aigus> fichiers...
import sys, wave, struct, math, os

def biquad(x, b0, b1, b2, a0, a1, a2):
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y, x1, x2, y1, y2 = [], 0.0, 0.0, 0.0, 0.0
    for v in x:
        o = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, v, y1, o
        y.append(o)
    return y

def plateau(x, sr, f0, db, grave):
    A = 10 ** (db / 40.0)
    w0 = 2 * math.pi * f0 / sr
    c, alpha = math.cos(w0), math.sin(w0) / 2 * math.sqrt(2)   # pente S = 1
    r = 2 * math.sqrt(A) * alpha
    if grave:
        return biquad(x, A * ((A + 1) - (A - 1) * c + r), 2 * A * ((A - 1) - (A + 1) * c), A * ((A + 1) - (A - 1) * c - r),
                      (A + 1) + (A - 1) * c + r, -2 * ((A - 1) + (A + 1) * c), (A + 1) + (A - 1) * c - r)
    return biquad(x, A * ((A + 1) + (A - 1) * c + r), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - r),
                  (A + 1) - (A - 1) * c + r, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - r)

sortie, g_db, g_f, a_db, a_f = sys.argv[1], float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
os.makedirs(sortie, exist_ok=True)
for chemin in sys.argv[6:]:
    with wave.open(chemin, 'rb') as w:
        n, larg, sr, ch = w.getnframes(), w.getsampwidth(), w.getframerate(), w.getnchannels()
        brut = w.readframes(n)
    assert larg == 2, chemin
    x = [e / 32768.0 for e in struct.unpack('<%dh' % (len(brut) // 2), brut)[::ch]]
    y = plateau(plateau(x, sr, g_f, g_db, True), sr, a_f, a_db, False)
    crete = max(abs(v) for v in y) or 1.0
    k = 10 ** (-1 / 20.0) / crete
    data = struct.pack('<%dh' % len(y), *[max(-32768, min(32767, int(round(v * k * 32767)))) for v in y])
    nom = os.path.splitext(os.path.basename(chemin))[0].replace('_Master', '') + '_grave.wav'
    with wave.open(os.path.join(sortie, nom), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(data)
    print('écrit', nom)
