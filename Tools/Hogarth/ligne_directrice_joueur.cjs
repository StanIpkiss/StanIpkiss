// « La ligne directrice » : partie 4, « Ce que fait le joueur » (validé par Benjamin, 2026-12-29). N'efface aucun élément.
// Usage : node ligne_directrice_joueur.cjs [--ecrire]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ID = 'la-ligne-directrice-kwnm', SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';
const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = b => b.map(([t, v]) => `<${t}>${esc(v)}</${t}>`).join('');
const note = (color, b, h) => ({ type: 'note', color, text: b.map(x => x[1]).join('\n'), html: html(b), ...(h ? { h } : {}) });
const ETAPES = [
  ['livraison.jpg', '1. L\'argent', 'Il attrape ses bêtes, les livre, les vend.', '→ Le pré est plein : il faut de la place.'],
  ['place.jpg', '2. La place', 'Des bûcherons coupent un morceau de forêt.', '→ Trop grand pour un seul : il faut des hommes.'],
  ['hommes.jpg', '3. Les hommes', 'Chacun sait faire une chose. Il les loge.', '→ Plus gros, plus attaqué : il faut se protéger.'],
  ['proteger.jpg', '4. La protection', 'Il arme ses hommes et choisit qui l\'accompagne.', '→ Il livre plus gros. Retour au 1, en plus grand.'],
];
(async () => {
  const { data: p, error } = await sb.from('packs').select('*').eq('id', ID).single(); if (error) throw error;
  const avant = p.extra.board.items;
  if (avant.some(i => (i.text || '').startsWith('4 · '))) throw new Error('la partie 4 existe déjà');
  const items = avant.map(i => {
    if (i.type === 'note' && i.text.startsWith('LE BUT\n')) return { ...i, ...note('yellow', [['h1', 'LE BUT'], ['p', 'Bâtir son empire. Le jeu continue après.']], 88) };
    if (i.type !== 'todo') return i;
    const l = i.todos.map(t => t.t === 'Le but' ? { ...t, done: true } : t);
    const ou = l.findIndex(t => t.t === 'Le but') + 1;
    l.splice(ou, 0, { id: itemId(), t: 'Ce que fait le joueur', done: true },
      ...['Comment il a les bûcherons', 'Comment il a les hommes', 'Comment il a les armes'].map(t => ({ id: itemId(), t, done: false })));
    return { ...i, todos: l };
  });
  let y = Math.max(...avant.map(i => i.y + (i.h || 60))) + 70;
  const pose = (n, x, yy, w) => items.push({ id: itemId(), ...n, x, y: yy, w });
  pose(note('yellow', [['h1', '4 · CE QUE FAIT LE JOUEUR'], ['p', 'Un besoin l\'envoie en ville, et chaque besoin amène le suivant.']]), 0, y, 1480);
  y += 125;
  ETAPES.forEach(([img, t, fait, suite], i) => {
    pose({ type: 'image', path: `board/${ID}/${img}` }, i * 380, y, 340);
    pose(note('yellow', [['h1', t], ['p', fait]], 122), i * 380, y + 233, 340);
    pose(note('none', [['h3', suite]], 76), i * 380, y + 370, 340);
  });
  y += 490;
  [['Comment il a les bûcherons ?', 'Pas seulement payer : …'], ['Comment il a les hommes ?', 'Pas seulement payer : …'], ['Comment il a les armes ?', 'Pas seulement payer : …']]
    .forEach(([q, r], i) => pose(note('blue', [['h2', q], ['p', r]], 96), i * 507, y, 466));
  console.log(`${avant.length} → ${items.length} éléments, bas à ${y + 96}`);
  if (!process.argv.includes('--ecrire')) return;
  fs.writeFileSync(`${SAUVEGARDE}/ligne_directrice_avant_joueur_${new Date().toISOString().replace(/[:.]/g, '-')}.json`, JSON.stringify(p, null, 1));
  const { error: ei } = await sb.storage.from('fab').upload(`board/${ID}/place.jpg`, fs.readFileSync(__dirname + '/ligne_directrice/place.jpg'), { upsert: true, contentType: 'image/jpeg' });
  if (ei) throw ei;
  const { error: e1 } = await sb.from('packs').update({ extra: { ...p.extra, board: { ...p.extra.board, items } } }).eq('id', ID); if (e1) throw e1;
  const { data: r } = await sb.from('packs').select('extra').eq('id', ID).single();
  console.log('En ligne :', r.extra.board.items.length, '; disparus :', avant.filter(a => !r.extra.board.items.some(b => b.id === a.id)).length);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
