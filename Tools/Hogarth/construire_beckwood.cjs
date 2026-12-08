// Construit le contenu du tableau Beckwood sur le hub Hogarth Dreams (Supabase, table packs).
// Usage : node construire_beckwood.cjs [--ecrire]   (sans --ecrire : montre seulement ce qui serait écrit)
const fs = require('fs');
const path = require('path');
const DIR = __dirname;
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const DEFAULT_STYLE = 'low poly, flat colors, une couleur unie par face, aucune texture';
const slug = s => String(s).toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 40) || 'x';
const pascal = s => String(s).normalize('NFD').replace(/[^A-Za-z0-9 ]+/g, '').split(/\s+/).filter(Boolean).map(w => w[0].toUpperCase() + w.slice(1).toLowerCase()).join('');
const newId = name => slug(name) + '-' + Math.random().toString(36).slice(2, 6);
const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const COULEUR = { jeu: 'green', valide: 'yellow', refuse: 'pink', gdd: 'violet', neutre: 'none' };

function note(titre, lignes, statut, x = 0, y = 0, w = 240) {
  const html = `<h3>${esc(titre)}</h3>` + (lignes.length ? `<ul>${lignes.map(l => `<li>${esc(String(l).replace(/^[•\-–]\s*/, ''))}</li>`).join('')}</ul>` : '');
  const text = titre + '\n' + lignes.map(l => '• ' + String(l).replace(/^[•\-–]\s*/, '')).join('\n');
  return { id: itemId(), type: 'note', x, y, w, color: COULEUR[statut] || 'none', text, html };
}
function colonne(titre, x, y, w = 300) {
  return { id: itemId(), type: 'column', x, y, w, text: titre, html: titre, items: [] };
}
const LEGENDE = () => note('Légende', ['Vert : déjà dans le jeu', 'Jaune : validé par Benjamin, pas encore codé', 'Rose : refusé par Benjamin', 'Violet : écrit dans ton Milanote (GDD)'], 'neutre');

// Un sous-tableau : légende + intro en haut, puis une colonne par sujet, côte à côte.
function contenuSousTableau(cat) {
  const items = [];
  const leg = LEGENDE(); leg.x = 0; leg.y = -260; items.push(leg);
  if (cat.intro) { const n = note(cat.titre, cat.intro, 'gdd', 270, -260, 420); items.push(n); }
  let x = 0;
  for (const c of cat.colonnes) {
    const col = colonne(c.titre, x, 0);
    items.push(col);
    for (const n of c.notes) {
      const it = note(n.titre, n.lignes || [], n.statut, x, 0, 280);
      it.col = col.id; col.items.push(it.id); items.push(it);
    }
    x += 330;
  }
  return items;
}

function lire(f) { const p = path.join(DIR, f); return fs.existsSync(p) ? JSON.parse(fs.readFileSync(p, 'utf8')).categories : []; }

(async () => {
  const cats = [...lire('tableau_A.json'), ...lire('tableau_B.json'), ...lire('tableau_C.json'), ...lire('tableau_gdd.json')];
  const parTitre = t => cats.find(c => c.titre.toLowerCase() === t.toLowerCase());
  const plan = JSON.parse(fs.readFileSync(path.join(DIR, 'plan_beckwood.json'), 'utf8'));

  const { data: rows, error } = await sb.from('packs').select('*').eq('id', BECKWOOD);
  if (error || !rows.length) throw new Error('Beckwood introuvable');
  const beck = rows[0];
  const items = [...beck.extra.board.items];

  const nouveaux = [];
  for (const t of plan.tableaux) {
    const cat = parTitre(t.categorie);
    if (!cat) { console.log('CATÉGORIE MANQUANTE :', t.categorie); continue; }
    if (t.intro) cat.intro = t.intro;
    if (t.colonnesEnPlus) cat.colonnes.push(...t.colonnesEnPlus);
    const id = newId(t.nom);
    const sous = contenuSousTableau(cat);
    nouveaux.push({ id, name: t.nom, style: DEFAULT_STYLE, palette: '', poly_budget: '1500', prefix: 'SM_' + pascal(t.nom), platforms: 'Fab',
      analysis: {}, listing: {}, sort_order: Date.now() + nouveaux.length, extra: { space: 'board', board: { items: sous, parent: BECKWOOD } } });
    items.push({ id: itemId(), type: 'board', x: t.x, y: t.y, w: 200, board: id, icon: t.icon });
    const nb = cat.colonnes.reduce((a, c) => a + c.notes.length, 0);
    console.log(`${t.nom} : ${cat.colonnes.length} colonnes, ${nb} notes`);
  }
  for (const n of plan.notes) items.push(note(n.titre, n.lignes, n.statut, n.x, n.y, n.w || 300));

  if (!ECRIRE) { console.log(`(essai) ${nouveaux.length} sous-tableaux, Beckwood passerait de ${beck.extra.board.items.length} à ${items.length} éléments`); return; }

  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/beckwood_avant_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(beck, null, 1));
  for (const p of nouveaux) { const { error: e } = await sb.from('packs').insert(p); if (e) throw e; }
  const extra = { ...beck.extra, board: { ...beck.extra.board, items } };
  const { error: e2 } = await sb.from('packs').update({ extra }).eq('id', BECKWOOD);
  if (e2) throw e2;
  fs.writeFileSync(path.join(DIR, 'beckwood_ecrit.json'), JSON.stringify({ nouveaux: nouveaux.map(p => p.id) }, null, 1));
  console.log('Écrit :', nouveaux.map(p => p.id).join(', '));
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
