// Visuel « Les paliers de renommée » dans Grandir (+ un raccourci sur Beckwood) — 2026-12-07, chiffres lus dans ReglagesRanch.asset.
// Usage : node ajouter_paliers.cjs [--ecrire] [--remplacer=<id du tableau>]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const REMPLACER = (process.argv.find(a => a.startsWith('--remplacer=')) || '').split('=')[1];
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = (blocs) => blocs.map(([tag, t]) => tag === 'ul' ? `<ul>${t.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${tag}>${esc(t)}</${tag}>`).join('');
const txt = (blocs) => blocs.map(([tag, t]) => tag === 'ul' ? t.map(l => '• ' + l).join('\n') : t).join('\n');
const note = (blocs, color, x, y, w, col) => ({ id: itemId(), type: 'note', x, y, w, color, text: txt(blocs), html: html(blocs), ...(col ? { col } : {}) });

const items = [];
// ───── Le grand titre ─────
items.push(note([['h1', 'LA RENOMMÉE'], ['h2', 'De personne au boss de Beckwood'], ['p', 'Les chiffres sont ceux du jeu aujourd\'hui (2026-12-07).']], 'none', 0, -620, 1860));

// ───── Les règles, au-dessus de la frise ─────
items.push(note([['h2', 'Comment on la gagne'], ['ul', ['Commande d\'œufs livrée à l\'heure : +3', 'Commande de bêtes livrée à l\'heure : +4', 'Commande ratée : −2', 'Bagarre gagnée : +1', 'Délit dénoncé par un témoin : +1']]], 'green', 0, -400, 520));
items.push(note([['h2', 'Le plafond : ce que tu possèdes'], ['p', 'Ta renommée ne dépasse jamais ce que tu possèdes.'], ['ul', ['Au départ : 20', 'Pâturage : +5 / +8 / +10 / +12 selon sa taille', 'Poulailler : +1 / +2 / +3', 'Grange +2 · Carrière +4 · Écurie +6', 'Propriété achetée aux Fox : +10', 'Commerce possédé : +10', 'Employé : +2 chacun (10 au plus)', 'Bêtes : +1 par 10 bêtes (10 au plus)']]], 'green', 560, -400, 520));
items.push(note([['h2', 'Où on la voit'], ['ul', ['La barre de renommée : elle s\'affiche quand elle bouge', 'L\'appli Réputation du téléphone', 'Au plafond : le rail grisé et un cadenas qui tremble']]], 'green', 1120, -400, 520));

// ───── La frise : une colonne par palier ─────
const PALIERS = [
  { nom: 'INCONNU', de: '0 à 19', couleur: 'none',
    arriver: ['Le début du jeu'],
    ouvre: [
      ['h3', 'Dès 0'], ['ul', ['Œufs : Mme Parker, les habitants, l\'épicerie, la boulangerie', 'Bêtes, dès le premier pâturage acheté (les acheteurs écrivent) : l\'abattoir, le parc d\'engraissement, le ranch des Reed']],
      ['h3', 'À 5'], ['ul', ['Œufs : le café']],
      ['h3', 'À 10'], ['ul', ['Œufs : le Stockman Diner, la supérette, la pizzeria, le saloon']],
      ['h3', 'À 15'], ['ul', ['Œufs : le Mint Bar']],
    ],
    missions: ['1★, 2★ et 3★'] },
  { nom: 'UN NOM', de: '20 à 39', couleur: 'blue',
    arriver: ['Faire des commandes', 'Posséder plus : sans rien acheter, le plafond bloque à 20'],
    ouvre: [
      ['h3', 'À 20'], ['ul', ['Le permis de vente alimentaire (bureau du comté, 800 $)', 'Bêtes : le ranch du fleuve']],
      ['h3', 'À 25, avec le permis alimentaire'], ['ul', ['Œufs : le motel, le fast-food, le Grand Hotel']],
    ],
    missions: ['1★, 2★ et 3★'] },
  { nom: 'QUELQU\'UN', de: '40 à 59', couleur: 'green',
    arriver: ['Commandes 2★ et 3★', 'Posséder plus (terrains, bâtiments, commerces, bêtes)'],
    ouvre: [
      ['h3', 'À 40'], ['ul', ['La licence de grossiste (bureau du comté, 3 000 $)', 'Œufs : la coopérative (avec la licence)', 'Bêtes : la boucherie Miller']],
    ],
    ferme: ['Plus de missions 1★'],
    missions: ['2★ et 3★ seulement'] },
  { nom: 'UNE FIGURE', de: '60 à 79', couleur: 'violet',
    arriver: ['Commandes 2★ et 3★', 'Posséder beaucoup'],
    ouvre: [['p', 'Rien de nouveau pour l\'instant.']],
    vide: true,
    missions: ['2★ et 3★ seulement'] },
  { nom: 'LE BOSS', de: '80 à 100', couleur: 'orange',
    arriver: ['Posséder un empire'],
    ouvre: [['p', 'Rien de nouveau pour l\'instant.']],
    vide: true,
    missions: ['2★ et 3★ seulement'] },
];
PALIERS.forEach((p, i) => {
  const x = i * 380;
  const col = { id: itemId(), type: 'column', x, y: 0, w: 310, text: `${i + 1} · ${p.nom}`, html: `${i + 1} · ${p.nom}`, items: [] };
  items.push(col);
  const enfants = [
    note([['h1', p.nom], ['h2', `Renommée ${p.de}`]], p.couleur, 0, 0, 290, col.id),
    note([['h3', 'Pour y arriver'], ['ul', p.arriver]], 'none', 0, 0, 290, col.id),
    note([['h3', 'Ce qui s\'ouvre'], ...p.ouvre], p.vide ? 'yellow' : 'green', 0, 0, 290, col.id),
    ...(p.ferme ? [note([['h3', 'Ce qui se ferme'], ['ul', p.ferme]], 'pink', 0, 0, 290, col.id)] : []),
    note([['h3', 'Missions proposées'], ['ul', p.missions]], 'none', 0, 0, 290, col.id),
  ];
  for (const e of enfants) { col.items.push(e.id); items.push(e); }
});
// les flèches entre les paliers
for (let i = 0; i < 4; i++) items.push(note([['h1', '→']], 'none', i * 380 + 318, 20, 54));

// ───── En bas : la légende ─────
items.push(note([['h3', 'Couleurs'], ['ul', ['Vert : dans le jeu', 'Jaune : encore à décider (ce que débloquent 60 et 80)', 'Rose : ce qui se ferme']]], 'none', 1700, -400, 300));

(async () => {
  if (REMPLACER) {
    const { data: p } = await sb.from('packs').select('*').eq('id', REMPLACER).single();
    fs.mkdirSync(SAUVEGARDE, { recursive: true });
    fs.writeFileSync(`${SAUVEGARDE}/paliers_avant_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(p, null, 1));
    const { error } = await sb.from('packs').update({ extra: { ...p.extra, board: { ...p.extra.board, items } } }).eq('id', REMPLACER);
    if (error) throw error;
    console.log('Remplacé :', REMPLACER); return;
  }
  const { data: grandirs } = await sb.from('packs').select('*').eq('name', 'Grandir');
  const grandir = (grandirs || []).find(g => g.extra?.board?.parent === BECKWOOD && !g.extra?.trash);
  const { data: beck } = await sb.from('packs').select('*').eq('id', BECKWOOD).single();
  if (!grandir || !beck) throw new Error('Grandir ou Beckwood introuvable');
  const cartes = grandir.extra.board.items.filter(it => it.type === 'board');
  const x = (cartes.length % 4) * 300, yc = Math.floor(cartes.length / 4) * 340;
  console.log(`${items.length} éléments ; carte dans Grandir (${grandir.id}) en (${x}, ${yc}) ; raccourci sur Beckwood`);
  if (!ECRIRE) return;
  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/avant_paliers_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify({ grandir, beckwood: beck }, null, 1));
  const id = 'les-paliers-de-renommee-' + Math.random().toString(36).slice(2, 6);
  const { error: e1 } = await sb.from('packs').insert({ id, name: 'Les paliers de renommée', style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_LesPaliersDeRenommee', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items, parent: grandir.id } } });
  if (e1) throw e1;
  const phrase = 'De Inconnu au Boss : ce que chaque palier ouvre.';
  const gi = [...grandir.extra.board.items, { id: itemId(), type: 'board', x, y: yc, w: 200, board: id, icon: '🏆' },
    { id: itemId(), type: 'note', x: x - 20, y: yc + 170, w: 240, color: 'none', text: phrase, html: `<p>${phrase}</p>` }];
  const { error: e2 } = await sb.from('packs').update({ extra: { ...grandir.extra, board: { ...grandir.extra.board, items: gi } } }).eq('id', grandir.id);
  if (e2) throw e2;
  // raccourci sur Beckwood, à droite de la boucle
  const bi = [...beck.extra.board.items, { id: itemId(), type: 'board', x: 1140, y: 90, w: 200, board: id, icon: '🏆' }];
  const { error: e3 } = await sb.from('packs').update({ extra: { ...beck.extra, board: { ...beck.extra.board, items: bi } } }).eq('id', BECKWOOD);
  if (e3) throw e3;
  console.log('Écrit :', id);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
