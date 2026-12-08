// Tableau Beckwood du hub Hogarth Dreams, version aérée (2026-12-07, Benjamin : « trop compact, trop de texte »).
// Beckwood → 9 tableaux (la boucle + autour) → un tableau par sujet, avec des notes courtes en grille.
// Usage : node construire_beckwood_v2.cjs [--ecrire]   (sans --ecrire : montre seulement ce qui serait écrit)
// Les tableaux faits par la version précédente (liste ANCIENS) passent à la corbeille du site, rien n'est supprimé.
const fs = require('fs');
const path = require('path');
const DIR = __dirname;
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const GARDER = ['yy886xeu'];   // la carte « Musiques » de Benjamin
const ANCIENS = ['1-entretenir-le-ranch-lx0u', '2-acheter-43ia', '3-e-lever-pemy', '4-vendre-cvsp', '5-automatiser-svai', 'l-univers-dxst', 'le-social-u8ft', 'grandir-u1iu', 'le-style-du-jeu-9vbe'];
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const DEFAULT_STYLE = 'low poly, flat colors, une couleur unie par face, aucune texture';
const slug = s => String(s).toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 40) || 'x';
const pascal = s => String(s).normalize('NFD').replace(/[^A-Za-z0-9 ]+/g, '').split(/\s+/).filter(Boolean).map(w => w[0].toUpperCase() + w.slice(1).toLowerCase()).join('');
const newId = name => slug(name) + '-' + Math.random().toString(36).slice(2, 6);
const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const COULEUR = { jeu: 'green', valide: 'yellow', refuse: 'pink', gdd: 'violet', neutre: 'none' };
const ORDRE = { jeu: 0, valide: 1, gdd: 2, refuse: 3 };

function note(titre, lignes, statut, x, y, w = 300) {
  lignes = (lignes || []).map(l => String(l).replace(/^[•\-–]\s*/, ''));
  const html = `<h3>${esc(titre)}</h3>` + (lignes.length ? `<ul>${lignes.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : '');
  const text = titre + (lignes.length ? '\n' + lignes.map(l => '• ' + l).join('\n') : '');
  return { id: itemId(), type: 'note', x, y, w, color: COULEUR[statut] || 'none', text, html };
}
const texte = (t, x, y, w) => ({ id: itemId(), type: 'note', x, y, w, color: 'none', text: t, html: `<p>${esc(t)}</p>` });
const LEGENDE = (x, y) => note('Couleurs', ['Vert : dans le jeu', 'Jaune : validé, pas codé', 'Rose : refusé', 'Violet : ton Milanote'], 'neutre', x, y, 220);

const packs = [];
function nouveauTableau(nom, items, parent) {
  const id = newId(nom);
  packs.push({ id, name: nom, style: DEFAULT_STYLE, palette: '', poly_budget: '1500', prefix: 'SM_' + pascal(nom), platforms: 'Fab',
    analysis: {}, listing: {}, sort_order: Date.now() + packs.length, extra: { space: 'board', board: { items, parent } } });
  return id;
}
// (les parents se fixent après coup : on crée les enfants avant le parent)
const carte = (board, icon, x, y) => ({ id: itemId(), type: 'board', x, y, w: 200, board, icon });

// Un sujet : ses notes en grille, 3 par ligne, bien espacées ; « vert » d'abord.
function tableauSujet(s) {
  const notes = [...s.notes].sort((a, b) => (ORDRE[a.statut] ?? 9) - (ORDRE[b.statut] ?? 9));
  const items = [texte(s.phrase || '', 0, -120, 660)];
  notes.forEach((n, i) => items.push(note(n.titre, n.lignes, n.statut, (i % 3) * 360, Math.floor(i / 3) * 200)));
  return items;
}
// Une catégorie : une grosse carte par sujet, sa phrase dessous.
function tableauCategorie(cat) {
  const items = [LEGENDE(0, -260)];
  if (cat.intro) items.push(note(cat.titre, cat.intro, 'gdd', 260, -260, 420));
  cat.sujets.forEach((s, i) => {
    const x = (i % 4) * 300, y = Math.floor(i / 4) * 340;
    const id = nouveauTableau(s.titre, tableauSujet(s), null);
    items.push(carte(id, s.icone, x, y));
    items.push(texte(s.phrase || '', x - 20, y + 170, 240));
  });
  return items;
}

function lire(f) { const p = path.join(DIR, f); return JSON.parse(fs.readFileSync(p, 'utf8')).categories; }

(async () => {
  const cats = [...lire('court_A.json'), ...lire('court_B.json'), ...lire('court_C.json')];
  const plan = JSON.parse(fs.readFileSync(path.join(DIR, 'plan_beckwood_v2.json'), 'utf8'));
  const { data: beck, error } = await sb.from('packs').select('*').eq('id', BECKWOOD).single();
  if (error || !beck) throw new Error('Beckwood introuvable');

  const items = beck.extra.board.items.filter(it => GARDER.includes(it.id));
  for (const t of plan.tableaux) {
    const cat = cats.find(c => c.titre.toLowerCase() === t.categorie.toLowerCase());
    if (!cat) { console.log('CATÉGORIE MANQUANTE :', t.categorie); continue; }
    if (t.intro) cat.intro = t.intro;
    if (t.sujetsEnPlus) cat.sujets.push(...t.sujetsEnPlus);
    const debut = packs.length;
    const catItems = tableauCategorie(cat);
    const id = nouveauTableau(t.nom, catItems, BECKWOOD);
    for (const p of packs.slice(debut, -1)) p.extra.board.parent = id;
    items.push(carte(id, t.icon, t.x, t.y));
    console.log(`${t.nom} : ${cat.sujets.length} sujets, ${cat.sujets.reduce((a, s) => a + s.notes.length, 0)} notes`);
  }
  for (const n of plan.notes) items.push(n.texte ? texte(n.texte, n.x, n.y, n.w || 300) : note(n.titre, n.lignes, n.statut, n.x, n.y, n.w || 300));
  items.push(LEGENDE(plan.legende.x, plan.legende.y));

  if (!ECRIRE) { console.log(`(essai) ${packs.length} tableaux à créer ; Beckwood : ${items.length} éléments ; ${ANCIENS.length} anciens à la corbeille`); return; }

  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  const { data: anciens } = await sb.from('packs').select('*').in('id', ANCIENS);
  fs.writeFileSync(`${SAUVEGARDE}/avant_v2_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify({ beckwood: beck, anciens }, null, 1));
  for (const p of packs) { const { error: e } = await sb.from('packs').insert(p); if (e) throw e; }
  const { error: e2 } = await sb.from('packs').update({ extra: { ...beck.extra, board: { ...beck.extra.board, items } } }).eq('id', BECKWOOD);
  if (e2) throw e2;
  for (const a of anciens || []) {
    const { error: e3 } = await sb.from('packs').update({ extra: { ...a.extra, trash: { at: new Date().toISOString() } } }).eq('id', a.id);
    if (e3) throw e3;
  }
  fs.writeFileSync(path.join(DIR, 'beckwood_v2_ecrit.json'), JSON.stringify({ crees: packs.map(p => p.id), corbeille: ANCIENS }, null, 1));
  console.log(`Écrit : ${packs.length} tableaux ; ${(anciens || []).length} anciens à la corbeille`);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
