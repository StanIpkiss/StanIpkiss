# Bruitages par ElevenLabs : une description (en anglais) -> plusieurs essais en wav mono + une page pour les écouter.
# Rien n'entre dans le jeu tant que Benjamin n'a pas choisi : les essais restent dans Logs/Sons/<nom>/.
#   python -I Tools/Son/elevenlabs.py solde
#   python -I Tools/Son/elevenlabs.py creer <nom> "<description>" [--duree 1.5] [--essais 3] [--boucle] [--fidelite 0.5] [--modele v3|v2] [--format wav_48000]
#   python -I Tools/Son/elevenlabs.py garder <nom> <numéro> <dossier sous Assets/Ranch/Sons> [--sous-le-nom Corde_Tension_01]
# La clé vient de la variable d'environnement ELEVENLABS_API_KEY ; elle n'est jamais écrite ni affichée.
import argparse, array, datetime, html, json, os, re, shutil, subprocess, sys, urllib.error, urllib.request, wave

RACINE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ESSAIS = os.path.join(RACINE, 'Logs', 'Sons')
SONS = os.path.join(RACINE, 'Assets', 'Ranch', 'Sons')
API = 'https://api.elevenlabs.io/v1/'
MODELES = {'v3': 'eleven_text_to_sound_v3', 'v2': 'eleven_text_to_sound_v2'}
CREDITS_PAR_SECONDE = 40


def cle():
    # Le registre d'abord : une clé changée dans Windows est vue tout de suite, sans relancer VS Code
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, 'Environment') as k:
            valeur = winreg.QueryValueEx(k, 'ELEVENLABS_API_KEY')[0]
    except (ImportError, OSError):
        valeur = os.environ.get('ELEVENLABS_API_KEY', '')
    valeur = valeur.strip()
    if not valeur:
        sys.exit('Pas de clé : la variable ELEVENLABS_API_KEY est vide.')
    return valeur


def appeler(chemin, corps=None):
    donnees = json.dumps(corps).encode('utf-8') if corps is not None else None
    demande = urllib.request.Request(API + chemin, data=donnees,
                                     headers={'xi-api-key': cle(), 'Content-Type': 'application/json'})
    try:
        with urllib.request.urlopen(demande, timeout=120) as r:
            return r.read()
    except urllib.error.HTTPError as e:
        sys.exit(f"ElevenLabs refuse (HTTP {e.code}) : {e.read().decode('utf-8', 'replace')[:500]}")
    except urllib.error.URLError as e:
        sys.exit(f'ElevenLabs injoignable : {e.reason}')


def nom_simple(nom):
    if not re.fullmatch(r'[A-Za-z0-9_-]+', nom):
        sys.exit(f'Nom refusé : « {nom} » (lettres sans accent, chiffres, _ et - seulement).')
    return nom


def solde(_):
    d = json.loads(appeler('user/subscription'))
    print(f"Abonnement : {d.get('tier')} ; crédits utilisés : {d.get('character_count')} sur {d.get('character_limit')}")
    if d.get('tier') == 'free':
        print('ATTENTION : l\'offre gratuite ne donne pas la licence commerciale.')


def creer(a):
    if not 0.5 <= a.duree <= 30:
        sys.exit('La durée va de 0.5 à 30 secondes.')
    if not 1 <= a.essais <= 6:
        sys.exit('De 1 à 6 essais à la fois.')
    dossier = os.path.join(ESSAIS, nom_simple(a.nom))
    os.makedirs(dossier, exist_ok=True)
    fiche = os.path.join(dossier, 'essais.json')
    essais = []
    if os.path.exists(fiche):
        with open(fiche, encoding='utf-8') as f:
            essais = json.load(f)
    print(f'Coût estimé : {a.essais * a.duree * CREDITS_PAR_SECONDE:.0f} crédits')
    for _ in range(a.essais):
        numero = len(essais) + 1
        son = appeler('sound-generation?output_format=' + a.format, {
            'text': a.description, 'duration_seconds': a.duree, 'loop': a.boucle,
            'prompt_influence': a.fidelite, 'model_id': MODELES[a.modele]})
        mp3, wav = (os.path.join(dossier, f'{numero:02d}.{x}') for x in ('mp3', 'wav'))
        with open(mp3, 'wb') as f:
            f.write(son)
        # Mono (son placé dans le monde) ; le silence du début est coupé pour que le son parte avec le geste (jamais sur une boucle)
        filtre = [] if a.boucle else ['-af', 'silenceremove=start_periods=1:start_threshold=-50dB']
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', mp3, *filtre, '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', wav],
                       check=True)
        os.remove(mp3)
        meme_volume(wav)
        essais.append({'numero': numero, 'description': a.description, 'duree': a.duree, 'boucle': a.boucle,
                       'fidelite': a.fidelite, 'modele': a.modele, 'date': datetime.date.today().isoformat()})
        # Écrit à chaque essai : une panne au milieu ne perd pas ce qui est déjà payé
        with open(fiche, 'w', encoding='utf-8') as f:
            json.dump(essais, f, ensure_ascii=False, indent=1)
        page(a.nom, dossier, essais)
        print(f'Essai {numero} prêt')
    print('À écouter : ' + os.path.join(dossier, 'ecouter.html'))


def meme_volume(wav, crete=-3.0):
    # ElevenLabs rend des volumes très inégaux : même crête pour tous, sinon on choisit le plus fort et pas le meilleur
    with wave.open(wav, 'rb') as w:
        reglages, x = w.getparams(), array.array('h', w.readframes(w.getnframes()))
    plus_fort = max((abs(v) for v in x), default=0)
    if plus_fort == 0:
        print('  attention : cet essai est silencieux')
        return
    g = 10 ** (crete / 20) * 32767 / plus_fort
    with wave.open(wav, 'wb') as w:
        w.setparams(reglages)
        w.writeframes(array.array('h', (int(round(v * g)) for v in x)).tobytes())


def page(nom, dossier, essais):
    lignes = ''.join(
        f'<section><h2>Essai {e["numero"]}</h2><audio controls preload="auto" {"loop" if e["boucle"] else ""} '
        f'src="{e["numero"]:02d}.wav"></audio><p>{html.escape(e["description"])}</p></section>' for e in reversed(essais))
    with open(os.path.join(dossier, 'ecouter.html'), 'w', encoding='utf-8') as f:
        f.write(f'<!DOCTYPE html><html lang="fr"><meta charset="utf-8"><title>{nom}</title>'
                '<style>body{font:17px sans-serif;max-width:640px;margin:40px auto;background:#f4efe6;color:#33291f}'
                'section{border-top:1px solid #c9bda9;padding:8px 0}h2{font-size:18px}audio{width:100%}p{color:#75685a}</style>'
                f'<h1>{nom}</h1>{lignes}</html>')


def garder(a):
    source = os.path.join(ESSAIS, nom_simple(a.nom), f'{a.numero:02d}.wav')
    if not os.path.exists(source):
        sys.exit(f'Essai introuvable : {source}')
    dossier = os.path.abspath(os.path.join(SONS, a.dossier))
    if os.path.commonpath([dossier, SONS]) != SONS:
        sys.exit('Le dossier doit être sous Assets/Ranch/Sons.')
    cible = os.path.join(dossier, nom_simple(a.sous_le_nom or a.nom) + '.wav')
    if os.path.exists(cible):
        sys.exit(f'Existe déjà, rien écrasé : {cible}')
    os.makedirs(dossier, exist_ok=True)
    shutil.copyfile(source, cible)
    print('Gardé : ' + cible)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    sys.stderr.reconfigure(encoding='utf-8')
    p = argparse.ArgumentParser()
    s = p.add_subparsers(required=True)
    c = s.add_parser('solde'); c.set_defaults(f=solde)
    c = s.add_parser('creer'); c.set_defaults(f=creer)
    c.add_argument('nom'); c.add_argument('description')
    c.add_argument('--duree', type=float, default=1.5); c.add_argument('--essais', type=int, default=3)
    c.add_argument('--modele', choices=list(MODELES), default='v3')
    c.add_argument('--format', default='mp3_44100_128')  # wav_48000 si l'abonnement le permet
    c.add_argument('--boucle', action='store_true'); c.add_argument('--fidelite', type=float, default=0.5)
    c = s.add_parser('garder'); c.set_defaults(f=garder)
    c.add_argument('nom'); c.add_argument('numero', type=int); c.add_argument('dossier')
    c.add_argument('--sous-le-nom')
    a = p.parse_args()
    a.f(a)
