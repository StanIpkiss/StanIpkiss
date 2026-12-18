// Tableau « Prendre les clients des Hill » (PISTE, pas validée) sur Beckwood — 2026-12-16, texte fourni par Benjamin.
// Usage : node ajouter_prendre_clients.cjs [--ecrire] [--apercu=<fichier.html>] [--remplacer=<id du tableau>]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const option = n => (process.argv.find(a => a.startsWith(`--${n}=`)) || '').split('=')[1];
const ECRIRE = process.argv.includes('--ecrire');
const APERCU = option('apercu');
const REMPLACER = option('remplacer');
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const NOM = 'Prendre les clients des Hill';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = blocs => blocs.map(([tag, t]) => tag === 'ul' ? `<ul>${t.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${tag}>${esc(t)}</${tag}>`).join('');
const txt = blocs => blocs.map(([tag, t]) => tag === 'ul' ? t.map(l => '• ' + l).join('\n') : t).join('\n');
const note = (blocs, color, x, y, w) => ({ id: itemId(), type: 'note', x, y, w, color, text: txt(blocs), html: html(blocs) });

const items = [
  note([['h1', 'PRENDRE LES CLIENTS DES HILL'], ['p', 'Toujours les mêmes étapes, mais une contrainte différente à chaque client, pour ne pas se répéter.']], 'none', 0, -260, 1000),
  note([['h3', 'Une piste'], ['p', 'Orange : idée intéressante, pas encore validée.'], ['p', 'Jaune : déjà validé.']], 'orange', 1080, -260, 300),
];
// Une note : [titre, lignes, couleur (orange par défaut)]
const SECTIONS = [
  ['1 · UN CLIENT EN 4 ÉTAPES', [
    ['1. Le repérage', ['Inconnu, il refuse de te parler : il a peur des Hill.', 'Assez de renommée (petites livraisons au van) ou un coup de fil : il accepte de te voir.']],
    ['2. Le test', ['Il a une frustration à cause des Hill.', 'Tu la règles : tu as fait tes preuves.']],
    ['3. La négociation', ['Le système actuel, avec la fidélité.', 'Fidélité à 100 % : les Hill perdent ce client.']],
    ['4. Le maintien', ['Des livraisons régulières à honorer.', 'Trop de ratés, ou tu cèdes aux Hill : il retourne chez eux.']],
  ]],
  ['2 · LE TEST CHANGE SELON LE CLIENT', [
    ['Sam, le boucher', ['Les Hill lui vendent des bêtes maigres.', 'Lui amener une bête de 500 kg.'], 'yellow'],
    ['Saloon, restaurant', ['Les Hill ne sont pas réguliers.', 'Livrer des œufs et de la viande fraîche 3 jours de suite.']],
    ['Écurie, shérif, riche propriétaire', ['Les Hill vendent des chevaux médiocres.', 'Capturer et dresser un cheval aux stats précises.']],
    ['Gare, exportateur', ['Il faut un gros volume d\'un coup.', 'Remplir un convoi complet avant le départ du train.']],
  ]],
  ['3 · CE QUI EXISTE SERT À CETTE GUERRE', [
    ['La dette', ['Au début, tu paies les intérêts pour avoir la paix.', 'Plus tu prends de clients, plus la pression monte.', 'Avant la fin, tu la rachètes d\'un bloc.']],
    ['Les permis', ['Des paliers de progression.', 'Sans permis étendu ou de transport lourd, pas de contrat avec les plus gros clients.']],
    ['Les armes et le vol de nuit', ['Un gros client pris : les Hill volent tes bêtes la nuit ou bloquent ton van.', 'Le pistolet protège ton capital, ce n\'est pas un GTA.']],
  ]],
  ['4 · LA FIN DU JEU : LE CONTRAT DE LA GARE', [
    ['Le but ultime', ['Décrocher le contrat du chemin de fer : vendre hors de la vallée.', 'La moitié du marché, le cœur de la fortune des Hill.']],
    ['La condition', ['Avoir rallié les autres commerçants, ou les Reed et les Fox.', 'Fournir un troupeau colossal en une seule fois.']],
    ['L\'offensive finale', ['Les Hill sabotent ton convoi ou ton ranch.', 'Il faut y survivre pour livrer.']],
  ]],
];
SECTIONS.forEach(([titre, notes], s) => {
  const y = s * 360;
  items.push(note([['h2', titre]], 'none', 0, y, 1380));
  notes.forEach(([t, lignes, couleur], i) => items.push(note([['h3', t], ['ul', lignes]], couleur || 'orange', i * 360, y + 90, 300)));
});

const sauver = (nom, quoi) => {
  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  fs.writeFileSync(`${SAUVEGARDE}/${nom}_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(quoi, null, 1));
};

(async () => {
  if (APERCU) {
    const css = fs.readFileSync('D:/HogarthDreams/hub/web/app/globals.css', 'utf8').split('\n').filter(l => l.startsWith('.board-rich')).join('\n');
    const fonds = { orange: 'background:#2b1f14;border-color:#f0a35e', yellow: 'background:#2b2814;border-color:#e6d05e' };
    fs.writeFileSync(APERCU, `<meta charset=utf8><style>*{box-sizing:border-box;margin:0}body{background:#111;color:#ddd;font:14px/1.5 Segoe UI}${css}.n{position:absolute;padding:12px;border-radius:8px;border:1px solid transparent}</style>`
      + items.map(i => `<div class="n board-rich" style="left:${i.x + 20}px;top:${i.y + 280}px;width:${i.w}px;${fonds[i.color] || ''}">${i.html}</div>`).join(''));
    console.log('Aperçu :', APERCU); return;
  }
  if (REMPLACER) {
    const { data: p, error: e } = await sb.from('packs').select('*').eq('id', REMPLACER).single();
    if (e) throw e;
    if (p.name !== NOM) throw new Error(`${REMPLACER} n'est pas « ${NOM} »`);
    sauver('clients_avant', p);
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
  console.log('Place du 1er tableau :', JSON.stringify(beck.extra.board.items.filter(i => i.type === 'board' && i.y > 250)));
  if (!ECRIRE) return;
  sauver('avant_clients', beck);
  const id = 'prendre-les-clients-des-hill-' + Math.random().toString(36).slice(2, 6);
  const { error: e1 } = await sb.from('packs').insert({ id, name: NOM, style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_PrendreLesClientsDesHill', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items, parent: BECKWOOD } } });
  if (e1) throw e1;
  const bi = [...beck.extra.board.items, { id: itemId(), type: 'board', x: 880, y: 400, w: 200, board: id, icon: '🤝' }];
  const { error: e2 } = await sb.from('packs').update({ extra: { ...beck.extra, board: { ...beck.extra.board, items: bi } } }).eq('id', BECKWOOD);
  if (e2) throw e2;
  console.log('Écrit :', id);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
