// Écrit le texte COMPLET de toutes les notes de l'arbre Beckwood (id du tableau, id de la note, couleur, position) — lecture seule.
// Usage : node lire_notes.cjs <fichier de sortie>
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const sortie = process.argv[2] || 'notes.txt';

(async () => {
  const { data: tous, error } = await sb.from('packs').select('id,name,extra');
  if (error) throw error;
  const parId = Object.fromEntries(tous.map(p => [p.id, p]));
  const vus = new Set();
  const lignes = [];
  const montrer = (id, chemin) => {
    const p = parId[id];
    if (!p || vus.has(id)) return;
    vus.add(id);
    const items = p.extra?.board?.items || [];
    lignes.push(`\n######## ${chemin} ${p.name} (${id})${p.extra?.trash ? ' [CORBEILLE]' : ''}`);
    for (const it of items) {
      if (it.type === 'note') lignes.push(`--- note ${it.id} [${it.color}] (${it.x}, ${it.y}, w${it.w})${it.col ? ' col ' + it.col : ''}\n${it.text}`);
      else if (it.type === 'column') lignes.push(`--- colonne ${it.id} (${it.x}, ${it.y}) « ${it.text} »`);
      else if (it.type === 'board') lignes.push(`--- tableau → ${it.board} (${it.x}, ${it.y})`);
      else lignes.push(`--- ${it.type} ${it.id}`);
    }
    for (const it of items.filter(i => i.type === 'board')) montrer(it.board, chemin + ' > ' + p.name);
  };
  montrer(BECKWOOD, '');
  fs.writeFileSync(sortie, lignes.join('\n'));
  console.log(lignes.length, 'lignes écrites dans', sortie);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
