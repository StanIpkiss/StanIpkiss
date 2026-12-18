// Liste l'arbre des tableaux de Beckwood (nom, id, nombre d'éléments, titres des notes) — lecture seule.
// Usage : node lister_tableaux.cjs [--notes]
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const NOTES = process.argv.includes('--notes');
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';

(async () => {
  const { data: tous, error } = await sb.from('packs').select('id,name,extra');
  if (error) throw error;
  const parId = Object.fromEntries(tous.map(p => [p.id, p]));
  const vus = new Set();
  const montrer = (id, niveau) => {
    const p = parId[id];
    if (!p || vus.has(id)) return;
    vus.add(id);
    const items = p.extra?.board?.items || [];
    const corbeille = p.extra?.trash ? ' [CORBEILLE]' : '';
    console.log(`${'  '.repeat(niveau)}- ${p.name} (${id}) : ${items.length} éléments${corbeille}`);
    if (NOTES) for (const it of items.filter(i => i.type === 'note')) {
      const titre = (it.text || '').split('\n')[0].slice(0, 70);
      if (titre) console.log(`${'  '.repeat(niveau + 1)}· ${titre}`);
    }
    for (const it of items.filter(i => i.type === 'board')) montrer(it.board, niveau + 1);
  };
  montrer(BECKWOOD, 0);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
