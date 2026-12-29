// Tableau « La ligne directrice » sur Beckwood — 2026-12-29, demandé par Benjamin : visuel, des questions, puis les briques.
// N'efface rien : ajoute un sous-tableau, un titre et une carte tout en haut de Beckwood.
// Usage : node ligne_directrice.cjs <dossier des images> [--mesurer | --ecrire]
//   --mesurer : écrit apercu.html (hauteurs mesurées dans hauteurs.json par le navigateur) ; --ecrire : met en ligne.
const fs = require('fs'), path = require('path');
const DOSSIER = process.argv[2];
const MODE = process.argv[3] || '--mesurer';
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const NOM = 'La ligne directrice';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = b => b.map(([t, v]) => t === 'ul' ? `<ul>${v.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${t}>${esc(v)}</${t}>`).join('');
const txt = b => b.map(([t, v]) => t === 'ul' ? v.map(l => '• ' + l).join('\n') : v).join('\n');
const note = (color, blocs, h) => ({ type: 'note', color, text: txt(blocs), html: html(blocs), ...(h ? { h } : {}) });
const image = (f, text) => ({ type: 'image', fichier: f, ...(text ? { text } : {}) });
const liste = (titre, l) => ({ type: 'todo', color: 'none', text: titre, todos: l.map(t => ({ id: itemId(), t, done: false })) });

const question = (img, q, couleur, dit, reponse) => [image(img), note('none', [['h1', q]]),
  note(couleur, dit, 118), note('blue', [['h3', 'Ta réponse'], ['p', reponse]], 104)];
const brique = (img, nom, prend, donne) => [image(img), note('orange', [['h2', nom], ['ul', ['Prend : ' + prend, 'Donne : ' + donne]]])];
const col = (n, largeur, gap) => i => ({ x: i * (largeur + gap), w: largeur });
const q4 = col(4, 340, 40), t3 = col(3, 466, 41);
const L = 1480;

// Une rangée = des piles côte à côte ; la rangée suivante commence sous la plus haute.
const RANGEES = [
  [{ x: 0, w: 1100, pile: [note('none', [['h1', 'LA LIGNE DIRECTRICE'], ['p', 'Une question à la fois, on y répond ensemble.']])] },
   { x: 1140, w: 340, pile: [note('none', [['ul', ['Jaune : tu l\'as déjà dit', 'Orange : une piste, pas validée', 'Bleu : à répondre']]])] }],
  [{ x: 0, w: L, pile: [note('none', [['h1', '1 · LA VISION ET LES PILIERS']])] },
   { x: 1540, w: 340, pile: [liste('Les questions, dans l\'ordre', ['Le thème', 'La durée d\'une session', 'Ce que le joueur ressent', 'Les piliers', 'Les ressources qu\'on garde', 'À quoi sert chaque ressource', 'Où le joueur les voit', 'Les autres briques'])], libre: true }],
  [{ ...q4(0), pile: question('theme.jpg', 'Quel est le thème ?', 'yellow', [['ul', ['« Créer un empire et le protéger »', '« On est un cow-boy, on veut livrer nos bêtes »']]], 'En une seule phrase : …') },
   { ...q4(1), pile: question('duree.jpg', 'Une session dure combien ?', 'orange', [['ul', ['Aujourd\'hui, une journée du jeu = 15 min', '30 min, 1 h ou 2 h ?']]], 'Quand il s\'arrête, il a fini quoi ? …') },
   { ...q4(2), pile: question('ressenti.jpg', 'Que doit ressentir le joueur ?', 'orange', [['ul', ['Ta piste : « sentir qu\'on est les plus forts »', 'Ta crainte : « un Sims »']]], 'En un mot : …') },
   { ...q4(3), pile: question('piliers.jpg', 'Quels sont les piliers ?', 'yellow', [['ul', ['Construire', 'Vendre', 'Protéger']]], 'On garde ces trois-là ? …') }],
  [{ x: 0, w: L, pile: [note('none', [['h1', '2 · LES BRIQUES'], ['p', 'Chaque brique marche toute seule. Elles passent toutes par les ressources.']])], avant: 70 }],
  [{ x: 0, w: 340, pile: [note('yellow', [['h1', 'LES RESSOURCES'], ['p', 'Le gestionnaire central. Il compte :'], ['ul', ['ce qui entre', 'ce qui sort', 'ce qui reste']]], 200)] },
   ...[['bois.jpg', 'Bois'], ['foin.jpg', 'Foin'], ['viande.jpg', 'Viande et lait'], ['oeufs.jpg', 'Œufs'], ['eau.jpg', 'Eau']]
     .map(([f, t], i) => ({ x: 380 + i * 222, w: 212, pile: [image(f, t)] }))],
  [['Lesquelles on garde ?', 'Bois, foin, viande, lait, œufs, eau : …'], ['À quoi sert chacune ?', 'Une ressource qui ne sert à rien s\'en va : …'], ['Où le joueur les voit ?', 'Au PC du ranch, dans la grange : …']]
    .map(([q, r], i) => ({ ...t3(i), pile: [note('blue', [['h2', q], ['p', r]], 96)] })),
  [{ x: 0, w: L, pile: [note('orange', [['h2', 'Les autres briques : oui ou non ?'], ['p', 'Proposées par Claude à partir de ton jeu, rien n\'est validé.']])], avant: 40 }],
  [{ ...t3(0), pile: brique('betes.jpg', 'Les bêtes', 'du foin, de l\'eau', 'de la viande, du lait, des œufs') },
   { ...t3(1), pile: brique('ranch.jpg', 'Le ranch', 'du bois, de l\'argent', 'de la place') },
   { ...t3(2), pile: brique('hommes.jpg', 'Les hommes', 'une paie, à manger', 'du travail') }],
  [{ ...t3(0), pile: brique('livraison.jpg', 'La livraison', 'des bêtes, un chauffeur', 'des bêtes arrivées chez le client') },
   { ...t3(1), pile: brique('commerces.jpg', 'Les commerces', 'ce que tu livres', 'de l\'argent') },
   { ...t3(2), pile: brique('proteger.jpg', 'Protéger', 'des hommes, des armes', 'moins de pertes face aux Hill') }],
];

const fHauteurs = path.join(DOSSIER, 'hauteurs.json');
const hauteurs = fs.existsSync(fHauteurs) ? JSON.parse(fs.readFileSync(fHauteurs, 'utf8')) : null;
const items = [];
let y = 0;
for (const rangee of RANGEES) {
  y += Math.max(0, ...rangee.map(c => c.avant || 0));
  let bas = y;
  for (const c of rangee) {
    let yy = y;
    for (const it of c.pile) {
      const h = hauteurs ? hauteurs[items.length] : 200;
      items.push({ id: itemId(), ...it, x: c.x, y: yy, w: c.w });
      yy += h + 14;
    }
    if (!c.libre) bas = Math.max(bas, yy);
  }
  y = bas + 26;
}

const FONDS = { none: ['#1b1b1b', '#3a3a3a'], yellow: ['#2a2614', '#e2c25c'], orange: ['#2b1f14', '#f0a35e'], blue: ['#151f2b', '#79aef2'] };
const apercu = () => {
  const corps = items.map((it, i) => {
    const [bg, bord] = FONDS[it.color || 'none'];
    const st = `left:${it.x}px;top:${it.y}px;width:${it.w}px;background:${bg};border-color:${bord};${it.type === 'note' ? `min-height:${it.h || 60}px` : ''}`;
    if (it.type === 'image') return `<div class="b im" data-i="${i}" style="${st}"><img src="${it.fichier}"><div class="leg">${it.text || 'Légende…'}</div></div>`;
    if (it.type === 'todo') return `<div class="b td" data-i="${i}" style="${st}"><b>${it.text}</b>${it.todos.map(t => `<div>☐ ${t.t}</div>`).join('')}<small>+ Ajouter une tâche</small></div>`;
    return `<div class="b board-rich" data-i="${i}" style="${st}">${it.html}</div>`;
  }).join('\n');
  return `<!doctype html><meta charset="utf-8"><style>*{box-sizing:border-box}body{margin:0;background:#0d0d0d;font-family:Geist,Arial,sans-serif;color:#eee}
  #s{position:absolute;left:30px;top:30px}.b{position:absolute;border:1px solid;border-radius:8px}.board-rich{padding:12px;font-size:14px;line-height:1.625}
  .im{padding:6px}.im img{display:block;width:100%;border-radius:6px}.leg{margin-top:4px;padding:0 4px;font-size:12px;line-height:18px;color:#8b8b8b}.td{padding:12px;font-size:14px}.td div{margin:5px 0;line-height:20px}
  h1{font-size:1.6em;font-weight:750;line-height:1.2;margin:.1em 0 .3em;color:#fff}h2{font-size:1.25em;font-weight:650;line-height:1.25;margin:.1em 0 .25em;color:#fff}h3{font-size:1.05em;font-weight:650;margin:.1em 0 .2em}p{margin:0}ul{list-style:disc;padding-left:1.3em;margin:0}</style>
  <div id="s">${corps}</div><pre id="h" style="display:none"></pre><script>onload=()=>{const l=[...document.querySelectorAll('.b')].map(e=>Math.ceil(e.offsetHeight));document.getElementById('h').textContent='HAUTEURS'+JSON.stringify(l)+'FIN'}</script>`;
};

(async () => {
  if (MODE === '--mesurer') {
    fs.writeFileSync(path.join(DOSSIER, 'apercu.html'), apercu());
    console.log(`${items.length} éléments, hauteur ${y}`); return;
  }
  if (MODE !== '--ecrire') throw new Error('mode inconnu');
  if (!hauteurs || hauteurs.length !== items.length) throw new Error('hauteurs à remesurer');
  const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
    .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
  const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
  const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
  const { data: memes, error: e0 } = await sb.from('packs').select('id,extra').eq('name', NOM);
  if (e0) throw e0;
  if (memes.some(m => !m.extra?.trash)) throw new Error('Ce tableau existe déjà : ' + memes.map(m => m.id).join(', '));
  const id = 'la-ligne-directrice-' + Math.random().toString(36).slice(2, 6);
  for (const it of items.filter(i => i.type === 'image')) {
    const p = `board/${id}/${it.fichier}`;
    const { error } = await sb.storage.from('fab').upload(p, fs.readFileSync(path.join(DOSSIER, it.fichier)), { upsert: true, contentType: 'image/jpeg' });
    if (error) throw error;
    it.path = p; delete it.fichier;
  }
  const { error: e1 } = await sb.from('packs').insert({ id, name: NOM, style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_LaLigneDirectrice', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items, parent: BECKWOOD } } });
  if (e1) throw e1;
  const { data: beck, error: eb } = await sb.from('packs').select('*').eq('id', BECKWOOD).single();
  if (eb) throw eb;
  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/avant_ligne_directrice_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(beck, null, 1));
  const avant = beck.extra.board.items;
  const titre = { id: itemId(), ...note('yellow', [['h1', 'LA LIGNE DIRECTRICE'], ['p', 'On la retravaille ici, une question à la fois.']]), x: 100, y: -1160, w: 780 };
  const carte = { id: itemId(), type: 'board', x: 960, y: -1190, w: 260, board: id, icon: '🧭', tint: '#e8c86a' };
  const { error: e2 } = await sb.from('packs').update({ extra: { ...beck.extra, board: { ...beck.extra.board, items: [...avant, titre, carte] } } }).eq('id', BECKWOOD);
  if (e2) throw e2;
  const { data: apres } = await sb.from('packs').select('extra').eq('id', BECKWOOD).single();
  const l = apres.extra.board.items;
  const perdus = avant.filter(a => JSON.stringify(l.find(b => b.id === a.id)) !== JSON.stringify(a));
  console.log(`Écrit : ${id} ; Beckwood ${avant.length} → ${l.length} éléments ; changés ou perdus : ${perdus.length}`);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
