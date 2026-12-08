// Remplace un texte dans les notes des tableaux Beckwood (v2) : node corriger_note.cjs "ancien" "nouveau"
const fs=require('fs');
const env=Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env','utf8').split(/\r?\n/).filter(l=>l.includes('=')&&!l.trim().startsWith('#')).map(l=>{const i=l.indexOf('=');return [l.slice(0,i).trim(),l.slice(i+1).trim()]}));
const {createClient}=require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb=createClient(env.SUPABASE_URL,env.SUPABASE_SERVICE_ROLE_KEY);
const [ancien,nouveau]=process.argv.slice(2);
(async()=>{
 const ids=require('./beckwood_v2_ecrit.json').crees;
 const {data}=await sb.from('packs').select('id,extra').in('id',ids);
 let n=0;
 for(const p of data){let touche=false;for(const it of p.extra.board.items)for(const k of ['text','html'])if(it[k]&&it[k].includes(ancien)){it[k]=it[k].split(ancien).join(nouveau);touche=true;}
  if(touche){n++;const {error}=await sb.from('packs').update({extra:p.extra}).eq('id',p.id);if(error)throw error;console.log('corrigé :',p.id);}}
 console.log(n,'tableau(x) corrigé(s)');
})();
