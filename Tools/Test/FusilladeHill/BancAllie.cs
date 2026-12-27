using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using Ranch;
// « allie 300 » : John bloqué par deux pick-up, à pied avec son homme de main (19e essai : « on le tirait dessus, il était bloqué ou il bougeait pas »).
// PLANTÉ : un Hill à moins de 20 m le voit, et il ne tire pas, ne vise pas, ne bouge pas.
static class BancAllie {
 static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static VehiculeAMoteur V(Vector3 p,float cap){var g=new GameObject();var v=g.AddComponent<VehiculeAMoteur>();v.Corps=g.AddComponent<CharacterController>();g.transform.position=p;g.transform.lacet=cap;PareChocs.De(v);return v;}
 public static void Lancer(int N,int montre){
  var LU=(Action<HommesEtVoitures>)Delegate.CreateDelegate(typeof(Action<HommesEtVoitures>),typeof(HommesEtVoitures).GetMethod("LateUpdate",F));var OE=typeof(TireurHill).GetMethod("OnEnable",F);var OU=typeof(TireurHill).GetMethod("Oublier",BindingFlags.Static|BindingFlags.NonPublic);
  foreach(bool aide in new[]{true,false}){ var r=new System.Random(5);UnityEngine.Random.r=new System.Random(9);double vivant=0,vu=0,plante=0,tirs=0,touches=0,recus=0,recusPlante=0,pire=0;int mort=0,blesse=0,vic=0,ko=0;var tm=new List<float>();
   for(int k=0;k<N;k++){Time.time=0;OU.Invoke(null,null);float R(float a,float b)=>a+(b-a)*(float)r.NextDouble();
    var m=new LivraisonProtegee{gameObject=new GameObject()};m.AuVolant=false;var J=V(new Vector3(0,0,0),0);var tr=new GameObject().AddComponent<Remorque>();var bc=tr.gameObject.AddComponent<BoxCollider>();bc.size=new Vector3(3.1f,3,8.9f);bc.center=new Vector3(0,1.5f,-.15f);tr.transform.position=new Vector3(0,0,-8.65f);
    var hv=new HommesEtVoitures{gameObject=new GameObject()};m.Hommes=hv;var jg=new GameObject();m.Joueur=jg.AddComponent<Joueur>();jg.transform.position=new Vector3(-1.9f,0,.4f);hv.Preparer(m,PareChocs.De(J),tr);
    float cote=r.Next(2)*2-1;var hs=new List<HommeDeMain>();
    foreach(var (p,cap) in new[]{(new Vector3(R(-2,2),0,R(4.2f,6)),R(60,120)*cote),(new Vector3(cote*R(3.4f,5.5f),0,R(-12,3)),R(-25,25))}){var g=new GuetHill{gameObject=new GameObject()};g.PickUp=V(p,cap);m.Groupes.Add(g);}
    typeof(HommesEtVoitures).GetMethod("Relever",F).Invoke(hv,null);
    foreach(var g in m.Groupes)foreach(float co in new[]{-1f,1f}){var hg=new GameObject();var h=hg.AddComponent<HommeDeMain>();h.Corps=hg.AddComponent<CorpsPnj>();var p=g.PickUp.transform.TransformPoint(new Vector3(co*1.6f,0,.3f));if(!hv.Libre(p))p=hv.Dehors(p);hg.transform.position=p;g.Hommes.Add(h);hs.Add(h);}
    var ag=new GameObject();var ami=ag.AddComponent<HommeDeMain>();ami.Corps=ag.AddComponent<CorpsPnj>();var pa=new Vector3(1.9f,0,.4f);ag.transform.position=hv.Libre(pa)?pa:hv.Dehors(pa);m.Allie=ami;HommeDeMain.ami=ami;
    var ts=hs.Select(h=>{var t=TireurHill.De(h,m);OE.Invoke(t,null);return t;}).ToList();var ta=TireurHill.De(ami,m,true);OE.Invoke(ta,null);
    float vie=100,dernier=-99,feuJ=0,recharge=0,bascule=0,suite=0;int chargeur=7;bool fin=false,dehors=false,estPlante=false,grave=false;
    ArmePnj.voie=a=>hv.Voit(a.transform.position,a.Cible);ArmePnj.touche=(d,a)=>{if(a.AvecJohn){touches++;Vie.De(a.Cible.GetComponent<HommeDeMain>()).Encaisser(r.NextDouble()<.1?100:40,a.transform);return;}if(a.Cible==ami.transform){recus++;if(estPlante)recusPlante++;Vie.De(ami).Encaisser(25,a.transform);if(ami.AuSol){mort++;tm.Add(Time.time);}if(!grave&&Vie.De(ami).v<=30){grave=true;blesse++;}return;}vie-=25;dernier=Time.time;if(vie<=0)fin=true;};
    var avant=ag.transform.position;
    while(Time.time<40&&!fin){Time.time+=Time.deltaTime;float dt=Time.deltaTime;if(Time.time-dernier>8)vie=Mathf.Min(100,vie+5*dt);
     var jp=jg.transform.position;if(Time.time>bascule){dehors=!dehors&&vie>45&&Time.time>recharge;bascule=Time.time+(dehors?1.8f:1.2f+(float)r.NextDouble()*1.2f);}
     jg.transform.position=Vector3.MoveTowards(jp,dehors?new Vector3(-3.3f,0,.4f):new Vector3(-2.2f,0,-8),4.5f*dt);
     if(aide&&dehors&&Time.time>feuJ&&Time.time>recharge){var c=hs.Where(h=>!h.AuSol&&hv.Voit(h.transform.position,jg.transform)).OrderBy(h=>(h.transform.position-jp).magnitude).FirstOrDefault();if(c){feuJ=Time.time+.55f;if(--chargeur==0){chargeur=7;recharge=Time.time+1.6f;}if(r.NextDouble()<Mathf.Lerp(.75f,.35f,((c.transform.position-jp).magnitude-4)/20))Vie.De(c).Encaisser(r.NextDouble()<.12?100:40,jg.transform);}}
     for(int i=0;i<4;i++){var h=hs[i];if(h.AuSol)continue;ts[i].Combattre();h.Corps.Pas();h.gameObject.GetComponent<ArmePnj>().Tour();}
     if(!ami.AuSol){ta.Combattre();ami.Corps.Pas();var a=ag.GetComponent<ArmePnj>();int av=a.Tirs;a.Tour();tirs+=a.Tirs-av;vivant+=dt;
      bool enVue=hs.Any(h=>!h.AuSol&&(h.transform.position-ag.transform.position).magnitude<20&&hv.Voit(h.transform.position,ami.transform));bool bouge=(ag.transform.position-avant).magnitude>.3f*dt;avant=ag.transform.position;
      estPlante=enVue&&!bouge&&!a.Tire&&!a.Cible;if(enVue)vu+=dt;if(estPlante){plante+=dt;suite+=dt;pire=Math.Max(pire,suite);}else suite=0;
      if(k==montre&&(int)(Time.time*2)!=(int)((Time.time-dt)*2))Console.WriteLine($"{Time.time,5:0.0} {typeof(TireurHill).GetField("geste",F).GetValue(ta),-7} {ag.transform.position.x,5:0.0};{ag.transform.position.z,5:0.0} vie {Vie.De(ami).v} vu {enVue} bouge {bouge} tirs {a.Tirs} | {string.Join(" ",hs.Select(h=>h.AuSol?"mort":$"{h.transform.position.x:0.0};{h.transform.position.z:0.0}"))}");}
     LU(hv);if(hs.All(h=>h.AuSol)){vic++;break;}}
    if(fin)ko++;}
   tm.Sort();Console.WriteLine($"{(aide?"John tire aussi ":"John se cache   ")}: en vue {100*vu/vivant:0} % du temps ; PLANTÉ {100*plante/vu:0} % de ce temps-là (au pire {pire:0.0} s de suite) ; balles reçues {recus/N:0.0} dont planté {100*recusPlante/Math.Max(1,recus):0} % ; il tire {60*tirs/vivant:0} balles/min, {touches/N:0.0} touches ; grave {100*blesse/N} %, mort {100*mort/N} % ({(tm.Count>0?tm[tm.Count/2]:0):0} s) ; les quatre à terre {100*vic/N} %, John K.O. {100*ko/N} %");}}
}
