// Ajoute une note à un tableau-sujet de Beckwood (v2), à la place suivante de sa grille (3 par ligne).
// node ajouter_note.cjs "<nom du tableau>" "<titre>" "<ligne 1>" ["<ligne 2>"] [--couleur=green]
const fs=require('fs');
const env=Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env','utf8').split(/\r?\n/).filter(l=>l.includes('=')&&!l.trim().startsWith('#')).map(l=>{const i=l.indexOf('=');return [l.slice(0,i).trim(),l.slice(i+1).trim()]}));
const {createClient}=require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb=createClient(env.SUPABASE_URL,env.SUPABASE_SERVICE_ROLE_KEY);
const args=process.argv.slice(2).filter(a=>!a.startsWith('--'));
const couleur=(process.argv.find(a=>a.startsWith('--couleur='))||'--couleur=green').split('=')[1];
const [nom,titre,...lignes]=args;
const esc=s=>String(s).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;');
(async()=>{
 const ids=require('./beckwood_v2_ecrit.json').crees;
 const {data}=await sb.from('packs').select('id,name,extra').in('id',ids).eq('name',nom);
 if(!data||data.length!==1) throw new Error(`tableau « ${nom} » : ${data?data.length:0} trouvé(s)`);
 const p=data[0];
 const notes=p.extra.board.items.filter(it=>it.type==='note'&&it.y>=0&&!it.col);
 const i=notes.length;
 p.extra.board.items.push({id:Math.random().toString(36).slice(2,10),type:'note',x:(i%3)*360,y:Math.floor(i/3)*200,w:300,color:couleur,
   text:titre+'\n'+lignes.map(l=>'• '+l).join('\n'),html:`<h3>${esc(titre)}</h3><ul>${lignes.map(l=>`<li>${esc(l)}</li>`).join('')}</ul>`});
 const {error}=await sb.from('packs').update({extra:p.extra}).eq('id',p.id); if(error) throw error;
 console.log(`ajouté dans ${p.id} : ${titre}`);
})().catch(e=>{console.error('ERREUR',e.message);process.exit(1)});
