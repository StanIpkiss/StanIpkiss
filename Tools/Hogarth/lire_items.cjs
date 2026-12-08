const fs=require('fs');
const env=Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env','utf8').split(/\r?\n/).filter(l=>l.includes('=')).map(l=>{const i=l.indexOf('=');return [l.slice(0,i).trim(),l.slice(i+1).trim()]}));
const {createClient}=require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb=createClient(env.SUPABASE_URL,env.SUPABASE_SERVICE_ROLE_KEY);
(async()=>{
 const {data}=await sb.from('packs').select('*').in('id',process.argv.slice(2));
 for(const p of data){const c={...p};console.log(JSON.stringify(c,null,1).slice(0,5000));}
})();
