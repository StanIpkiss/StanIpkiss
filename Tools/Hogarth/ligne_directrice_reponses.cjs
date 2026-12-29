// « La ligne directrice » : les réponses de Benjamin (2026-12-29) et la partie 3, « Les bonnes questions ». N'efface aucun élément.
// Usage : node ligne_directrice_reponses.cjs [--ecrire]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ID = 'la-ligne-directrice-kwnm', BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const IMAGES = __dirname + '/ligne_directrice/', SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';
const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = b => b.map(([t, v]) => t === 'ul' ? `<ul>${v.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${t}>${esc(v)}</${t}>`).join('');
const txt = b => b.map(([t, v]) => t === 'ul' ? v.map(l => '• ' + l).join('\n') : v).join('\n');
const note = (color, b, h) => ({ type: 'note', color, text: txt(b), html: html(b), ...(h ? { h } : {}) });

// id de la case → [début du texte attendu, nouveau contenu]
const REPONSES = {
  jk5z0pt2: ['Ta réponse', note('yellow', [['h3', 'Ta réponse'], ['p', 'Un cow-boy agrandit et protège son ranch, jusqu\'au plus grand de Beckwood.']], 118)],
  pyko9sap: ['Ta réponse', note('yellow', [['h3', 'Ta réponse'], ['p', '15 minutes. Pas définitif.']], 118)],
  '9ynjq15p': ['Ta réponse', note('yellow', [['h3', 'Ta réponse'], ['p', 'De plus en plus puissant. Au début, on n\'est personne.']], 118)],
  '3ftmn2du': ['Ta réponse', note('yellow', [['h3', 'Ta réponse'], ['p', 'Farmer. Livrer ce qu\'on a farmé. Protéger nos richesses.']], 118)],
  '8r11nptm': ['• Construire', note('none', [['p', 'Avant :'], ['ul', ['Construire', 'Vendre', 'Protéger']]], 118)],
  aozi9clu: ['Lesquelles', note('yellow', [['h2', 'Lesquelles on garde ?'], ['p', 'Toutes, si le ranch en a vraiment besoin.']], 96)],
};
const COLONNES = [
  ['but.jpg', 'LE BUT', '« Il n\'y a aucun but »', [
    ['Le plus grand ranch, ça se mesure ?', 'Les bêtes, la place, les hommes : …'],
    ['Qui a le plus grand au début ?', 'Celui qu\'il faudra dépasser : …'],
    ['Quelles étapes entre les deux ?', 'De « personne » au plus grand : …']]],
  ['economie.jpg', 'L\'ÉCONOMIE', '« Il n\'y a pas d\'économie »', [
    ['L\'argent vient d\'où ?', 'Qui achète, et pourquoi à toi : …'],
    ['L\'argent part où ?', 'Ce que ton ranch te coûte : …'],
    ['Qu\'est-ce qui te freine ?', 'Pour ne pas tout avoir en une heure : …']]],
  ['hill.jpg', 'LES HILL', '« Ils ont rien »', [
    ['Qu\'est-ce qu\'ils ont ?', 'Un ranch, des bêtes, des hommes : …'],
    ['Qu\'est-ce qu\'ils te prennent ?', 'Quand, et pourquoi : …'],
    ['Comment on les dépasse ?', 'Ce que tu fais, toi : …']]],
];

(async () => {
  const { data: p, error } = await sb.from('packs').select('*').eq('id', ID).single(); if (error) throw error;
  const { data: k, error: ek } = await sb.from('packs').select('*').eq('id', BECKWOOD).single(); if (ek) throw ek;
  const avant = p.extra.board.items;
  if (avant.some(i => (i.text || '').startsWith('3 · '))) throw new Error('la partie 3 existe déjà');
  for (const [id, [debut]] of Object.entries(REPONSES)) if (!avant.find(i => i.id === id)?.text.startsWith(debut)) throw new Error('case changée : ' + id);
  const items = avant.map(i => {
    if (REPONSES[i.id]) return { ...i, ...REPONSES[i.id][1] };
    if (i.type !== 'todo') return i;
    const faits = ['Le thème', 'La durée d\'une session', 'Ce que le joueur ressent', 'Les piliers', 'Les ressources qu\'on garde'];
    const l = i.todos.map(t => faits.includes(t.t) ? { ...t, done: true } : t);
    const ou = l.findIndex(t => t.t === 'Les ressources qu\'on garde') + 1;
    l.splice(ou, 0, ...['Le but', 'L\'économie', 'Les Hill'].map(t => ({ id: itemId(), t, done: false })));
    return { ...i, todos: l };
  });
  let y = 2490;
  items.push({ id: itemId(), ...note('none', [['h1', '3 · LES BONNES QUESTIONS'], ['p', 'Pour arriver au thème : le plus grand ranch de Beckwood.']]), x: 0, y, w: 1480 });
  y += 125;
  COLONNES.forEach(([img, titre, dit, qs], c) => {
    const x = c * 507;
    items.push({ id: itemId(), type: 'image', x, y, w: 466, path: `board/${ID}/${img}` });
    items.push({ id: itemId(), ...note('yellow', [['h1', titre], ['p', dit]], 88), x, y: y + 304, w: 466 });
    qs.forEach(([q, r], i) => items.push({ id: itemId(), ...note('blue', [['h2', q], ['p', r]], 96), x, y: y + 408 + i * 110, w: 466 }));
  });
  const beck = k.extra.board.items.map(i => i.id === 'g49a9aca'
    ? { ...i, ...note('yellow', [['h1', 'LA LIGNE DIRECTRICE'], ['p', 'Un cow-boy agrandit et protège son ranch, jusqu\'au plus grand de Beckwood.']]) } : i);
  console.log(`${avant.length} → ${items.length} éléments`);
  if (!process.argv.includes('--ecrire')) return;
  const d = new Date().toISOString().replace(/[:.]/g, '-');
  fs.writeFileSync(`${SAUVEGARDE}/ligne_directrice_avant_reponses_${d}.json`, JSON.stringify(p, null, 1));
  fs.writeFileSync(`${SAUVEGARDE}/beckwood_avant_reponses_${d}.json`, JSON.stringify(k, null, 1));
  for (const [img] of COLONNES) {
    const { error: e } = await sb.storage.from('fab').upload(`board/${ID}/${img}`, fs.readFileSync(IMAGES + img), { upsert: true, contentType: 'image/jpeg' });
    if (e) throw e;
  }
  const { error: e1 } = await sb.from('packs').update({ extra: { ...p.extra, board: { ...p.extra.board, items } } }).eq('id', ID); if (e1) throw e1;
  const { error: e2 } = await sb.from('packs').update({ extra: { ...k.extra, board: { ...k.extra.board, items: beck } } }).eq('id', BECKWOOD); if (e2) throw e2;
  const { data: r } = await sb.from('packs').select('id,extra').in('id', [ID, BECKWOOD]);
  for (const [id, a] of [[ID, avant], [BECKWOOD, k.extra.board.items]]) {
    const l = r.find(x => x.id === id).extra.board.items;
    console.log(id, l.length, 'éléments ; disparus :', a.filter(x => !l.some(z => z.id === x.id)).length);
  }
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
