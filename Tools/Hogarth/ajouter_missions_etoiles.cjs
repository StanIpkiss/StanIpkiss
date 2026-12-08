// Ajoute le tableau « Les missions par étoiles » dans « 4 · Vendre » (2026-12-07, chiffres lus dans ReglagesRanch.asset).
// Usage : node ajouter_missions_etoiles.cjs [--ecrire]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const REMPLACER = (process.argv.find(a => a.startsWith('--remplacer=')) || '').split('=')[1];
const VENDRE = '4-vendre-e92d';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const note = (titre, lignes, color, x, y, w = 300) => ({ id: itemId(), type: 'note', x, y, w, color,
  text: titre + '\n' + lignes.join('\n'), html: `<h3>${esc(titre)}</h3>${lignes.map(l => `<p>${esc(l)}</p>`).join('')}` });
const texte = (t, x, y, w) => ({ id: itemId(), type: 'note', x, y, w, color: 'none', text: t, html: `<h2>${esc(t)}</h2>` });

const items = [];
let y = 0;
items.push(texte('LES RÈGLES (pareilles pour tous les clients)', 0, y, 1300)); y += 90;
[
  ['Temps pour livrer : œufs', ['1★ : 2 h + trajet ×4', '2★ : 1 h 30 + trajet ×2,5', '3★ : 1 h + trajet ×1,6', 'Client à 500 m : ≈ 5 min 30 / 3 min 35 / 2 min 20']],
  ['Temps pour livrer : bêtes', ['1★ : 10 h + trajet ×6', '2★ : 8 h + trajet ×4', '3★ : 6 h + trajet ×3', 'Client à 500 m : ≈ 12 min 30 / 9 min / 6 min 50']],
  ['Le temps', ['1 h du jeu = 37,5 s', 'Trajet : la route à 40 km/h']],
  ['Prix de l\'œuf', ['1★ : ×0,75 · 2★ : ×1 · 3★ : ×1,35', 'Distance : +30 % par km (bêtes +15 %)']],
  ['Gardée par les Hill (œufs)', ['1★ : jamais · 2★ : 1 fois sur 4', '3★ : 6 fois sur 10 · paie +25 %']],
  ['Renommée', ['Réussie : +3 (œufs), +4 (bêtes)', 'Ratée : −2', 'À 40 : plus de missions 1★']],
].forEach(([t, l], i) => items.push(note(t, l, 'green', (i % 4) * 340, y + Math.floor(i / 4) * 200, 310)));
y += 420;

items.push(texte('LES ŒUFS (nombre d\'œufs · paie, sans le bonus de distance)', 0, y, 1300)); y += 90;
[
  ['Mme Parker (voisine)', 'renommée 0', ['6 · 31 $', '12 · 84 $', '18 · 171 $']],
  ['Les habitants', 'renommée 0', ['6 · 31 $', '12 · 84 $', '18 · 171 $']],
  ['L\'épicerie', 'renommée 0', ['6 · 34 $', '12 · 90 $', '18 · 182 $']],
  ['La boulangerie', 'renommée 0', ['6 · 34 $', '12 · 90 $', '18 · 182 $']],
  ['Le café', 'renommée 5', ['6 · 36 $', '12 · 96 $', '24 · 259 $']],
  ['Le Stockman Diner', 'renommée 10', ['12 · 77 $', '18 · 153 $', '24 · 276 $']],
  ['La supérette', 'renommée 10', ['12 · 67 $', '18 · 135 $', '24 · 242 $']],
  ['La pizzeria', 'renommée 10', ['12 · 72 $', '18 · 144 $', '24 · 259 $']],
  ['Le saloon', 'renommée 10', ['6 · 38 $', '12 · 102 $', '18 · 207 $']],
  ['Le Mint Bar', 'renommée 15', ['6 · 38 $', '12 · 102 $', '18 · 207 $']],
  ['Le motel', 'renommée 25 + permis alimentaire', ['18 · 122 $', '24 · 216 $', '36 · 439 $']],
  ['Le fast-food', 'renommée 25 + permis alimentaire', ['18 · 122 $', '30 · 270 $', '42 · 512 $']],
  ['Le Grand Hotel', 'renommée 25 + permis alimentaire', ['18 · 128 $', '30 · 285 $', '42 · 538 $']],
  ['La coopérative', 'renommée 40 + licence de grossiste', ['36 · 256 $', '48 · 456 $', '60 · 768 $']],
].forEach(([t, r, l], i) => items.push(note(t, [r, ...l.map((s, k) => `${'★'.repeat(k + 1)} : ${s}`)], 'green', (i % 4) * 340, y + Math.floor(i / 4) * 230, 310)));
y += 4 * 230 + 40;
items.push(note('Les permis', ['Permis alimentaire : 800 $ (renommée 20)', 'Licence de grossiste : 3 000 $ (renommée 40)'], 'green', 0, y, 400)); y += 200;

items.push(texte('LES BÊTES (ce qui est demandé · paie par bête)', 0, y, 1300)); y += 90;
[
  ['L\'abattoir', 'renommée 0', ['1 à 2 bêtes adultes · 650 $', '2 à 3 bêtes de + de 450 kg · 750 $', '4 bêtes de + de 500 kg · 800 $']],
  ['Le parc d\'engraissement', 'renommée 0', ['2 veaux sevrés (6-10 mois) · 600 $', '3 à 4 veaux, santé 60 · 650 $', '5 à 6 veaux, santé 80 · 750 $']],
  ['Le ranch des Reed', 'renommée 0', ['1 vache (12 mois et +) · 1 100 $', '1 taureau (18 mois et +) · 2 200 $', '2 génisses (12-24 mois), qualité 60 · 1 900 $']],
  ['Le ranch du fleuve', 'renommée 20', ['1 vache (24 mois et +) · 1 300 $', '2 génisses (12-24 mois), qualité 50 · 1 700 $', '1 taureau reproducteur, santé 80, qualité 70 · 4 000 $']],
  ['La boucherie Miller', 'renommée 40', ['pas de 1★', '1 bête 18-24 mois, 500 kg, santé 80, qualité 70 · 1 500 $', '2 bêtes 20-22 mois, 560 kg, santé 90, qualité 90 · 2 100 $']],
].forEach(([t, r, l], i) => items.push(note(t, [r, ...l.map((s, k) => `${'★'.repeat(k + 1)} : ${s}`)], 'green', (i % 3) * 440, y + Math.floor(i / 3) * 260, 410)));
y += 2 * 260 + 40;

items.push(texte("CORRIGÉ LE 2026-12-07 (plus d'étoiles = plus dur et mieux payé)", 0, y, 1300)); y += 90;
[
  ['Ranch du fleuve', ['3★ : 3 200 → 4 000 $ (la 2★ payait 3 400 $)']],
  ['Mme Parker', ['6 / 6 / 12 → 6 / 12 / 18 œufs']],
].forEach(([t, l], i) => items.push(note(t, l, 'none', i * 340, y, 310)));

(async () => {
  if (REMPLACER) {
    const { data: p, error: e0 } = await sb.from('packs').select('*').eq('id', REMPLACER).single();
    if (e0 || !p) throw new Error('tableau introuvable');
    fs.mkdirSync(SAUVEGARDE, { recursive: true });
    fs.writeFileSync(`${SAUVEGARDE}/missions_avant_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(p, null, 1));
    const { error: e } = await sb.from('packs').update({ extra: { ...p.extra, board: { ...p.extra.board, items } } }).eq('id', REMPLACER);
    if (e) throw e;
    console.log('Remplacé :', REMPLACER, items.length, 'notes');
    return;
  }
  const { data: vendre, error } = await sb.from('packs').select('*').eq('id', VENDRE).single();
  if (error || !vendre) throw new Error('Vendre introuvable');
  const cartes = vendre.extra.board.items.filter(it => it.type === 'board');
  const i = cartes.length;   // la place suivante dans la grille de 4 (comme les autres sujets)
  const x = (i % 4) * 300, yc = Math.floor(i / 4) * 340;
  console.log(`${items.length} notes ; carte posée en (${x}, ${yc}) dans Vendre (${cartes.length} cartes avant)`);
  if (!ECRIRE) return;
  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/vendre_avant_missions_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(vendre, null, 1));
  const id = 'les-missions-par-e-toiles-' + Math.random().toString(36).slice(2, 6);
  const { error: e1 } = await sb.from('packs').insert({ id, name: 'Les missions par étoiles', style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_LesMissionsParEtoiles', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items, parent: VENDRE } } });
  if (e1) throw e1;
  const nv = [...vendre.extra.board.items,
    { id: itemId(), type: 'board', x, y: yc, w: 200, board: id, icon: '⭐' },
    { id: itemId(), type: 'note', x: x - 20, y: yc + 170, w: 240, color: 'none', text: 'Chaque client, chaque niveau : quantité, temps, paie.', html: '<p>Chaque client, chaque niveau : quantité, temps, paie.</p>' }];
  const { error: e2 } = await sb.from('packs').update({ extra: { ...vendre.extra, board: { ...vendre.extra.board, items: nv } } }).eq('id', VENDRE);
  if (e2) throw e2;
  console.log('Écrit :', id);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
