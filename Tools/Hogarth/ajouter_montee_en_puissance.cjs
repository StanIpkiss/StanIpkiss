// Tableau « Devenir le plus puissant » (PISTE, pas validée) sur Beckwood — 2026-12-16, texte fourni par Benjamin.
// Usage : node ajouter_montee_en_puissance.cjs [--ecrire] [--remplacer=<id du tableau>]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const REMPLACER = (process.argv.find(a => a.startsWith('--remplacer=')) || '').split('=')[1];
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const NOM = 'Devenir le plus puissant';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = blocs => blocs.map(([tag, t]) => tag === 'ul' ? `<ul>${t.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${tag}>${esc(t)}</${tag}>`).join('');
const txt = blocs => blocs.map(([tag, t]) => tag === 'ul' ? t.map(l => '• ' + l).join('\n') : t).join('\n');
const note = (blocs, color, x, y, w) => ({ id: itemId(), type: 'note', x, y, w, color, text: txt(blocs), html: html(blocs) });

const items = [
  note([['h1', 'DEVENIR LE PLUS PUISSANT'], ['p', 'La ville et ton ranch changent à mesure que tu prends la place des Hill.']], 'none', 0, -260, 660),
  note([['h3', 'Une piste'], ['p', 'Orange : idée intéressante, pas encore validée.']], 'orange', 720, -260, 300),
];
const SECTIONS = [
  ['1 · CE QU\'ON VOIT EN VILLE', [
    ['Caisses et enseignes', ['Début : des caisses « Hill Ranch » chez Sam et au saloon.', 'Ensuite : des caisses au nom de ton ranch.']],
    ['Sur la route', ['Début : les gros pick-up des Hill partout.', 'Fin : tes employés et les camionnettes de tes clients.']],
    ['Le ranch des Hill se vide', ['Moins d\'hommes de main, moins de bêtes.', 'Des bâtiments moins entretenus.']],
  ]],
  ['2 · COMMENT ON TE TRAITE', [
    ['Les habitants', ['Début : « C\'est toi le nouveau qui reprend le trou à rats de Stanley ? »', 'Fin : ils te saluent par ton nom, te cèdent le passage, parlent de ton troupeau.']],
    ['Les Hill', ['Début : ils te menacent, te bloquent le passage.', 'Milieu : ils veulent te corrompre ou une trêve.', 'Fin : ils te supplient de racheter leurs bêtes.']],
    ['Les Reed et les Fox', ['Début : ils te donnent des petits boulots.', 'Ensuite : ils t\'appellent pour de l\'aide ou une alliance.']],
  ]],
  ['3 · CE QU\'ON SENT AU RANCH', [
    ['Le troupeau', ['De 3 vaches à 150, des pâturages pleins à craquer.', 'Il faut une colline ou un cheval pour tout voir.']],
    ['Le bruit et la foule', ['Début : un ranch silencieux et vide.', 'Fin : ça meugle partout, tes employés courent dans tous les sens.']],
    ['Les livraisons', ['Début : un vieux pick-up, une vache à la fois.', 'Fin : des semi-remorques ou des convois qui bloquent presque la route, pour livrer la gare.']],
  ]],
  ['4 · LE REPÈRE', [
    ['La gazette de Beckwood', ['Un journal au saloon ou chez toi (ou un tableau au bureau).', 'Un gros client pris = un gros titre : « Le ranch de Stanley rafle le marché de la boucherie ».']],
    ['Les parts de la vallée', ['Un camembert simple dans le journal.', 'Début : Hill 85 %, toi 15 %.', 'Fin : Hill 10 %, toi 90 %.']],
    ['Tu es le patron quand…', ['La ville porte ta marque.', 'Ton ranch fait un boucan d\'enfer.', 'Les Hill négocient au lieu de t\'intimider.']],
  ]],
];
SECTIONS.forEach(([titre, notes], s) => {
  const y = s * 360;
  items.push(note([['h2', titre]], 'none', 0, y, 1020));
  notes.forEach(([t, lignes], i) => items.push(note([['h3', t], ['ul', lignes]], 'orange', i * 360, y + 90, 300)));
});

const sauver = (nom, quoi) => {
  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/${nom}_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(quoi, null, 1));
};

(async () => {
  if (REMPLACER) {
    const { data: p, error: e } = await sb.from('packs').select('*').eq('id', REMPLACER).single();
    if (e) throw e;
    if (p.name !== NOM) throw new Error(`${REMPLACER} n'est pas « ${NOM} »`);
    sauver('puissance_avant', p);
    const { error } = await sb.from('packs').update({ extra: { ...p.extra, board: { ...p.extra.board, items } } }).eq('id', REMPLACER);
    if (error) throw error;
    console.log('Remplacé :', REMPLACER); return;
  }
  const { data: memes, error: e0 } = await sb.from('packs').select('id,extra').eq('name', NOM);
  if (e0) throw e0;
  if (memes.some(m => !m.extra?.trash)) throw new Error('Ce tableau existe déjà : ' + memes.map(m => m.id).join(', '));
  const { data: beck, error: eb } = await sb.from('packs').select('*').eq('id', BECKWOOD).single();
  if (eb) throw eb;
  console.log(`${items.length} notes ; Beckwood a ${beck.extra.board.items.length} éléments`);
  if (!ECRIRE) return;
  sauver('avant_puissance', beck);
  const id = 'devenir-le-plus-puissant-' + Math.random().toString(36).slice(2, 6);
  const { error: e1 } = await sb.from('packs').insert({ id, name: NOM, style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_DevenirLePlusPuissant', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items, parent: BECKWOOD } } });
  if (e1) throw e1;
  const bi = [...beck.extra.board.items, { id: itemId(), type: 'board', x: 620, y: 400, w: 200, board: id, icon: '🤠' }];
  const { error: e2 } = await sb.from('packs').update({ extra: { ...beck.extra, board: { ...beck.extra.board, items: bi } } }).eq('id', BECKWOOD);
  if (e2) throw e2;
  console.log('Écrit :', id);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
