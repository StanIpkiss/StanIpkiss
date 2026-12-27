using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using Ranch;
// LE BARRAGE. « barrage routes 3000 » : des livraisons par des chemins au hasard (vrai calcul, vraie carte) : tombe-t-il dessus, où, l'a-t-il vu se poser ?
// « barrage chocs » : John fonce, pousse ou s'arrête contre les deux pick-up en travers (vraies collisions) ; combien de temps dure le face-à-face.
static class BancBarrage {
 static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static float Ecart=3f; static bool Seul;
 static Vector3 P(Vector3 v){v.y=0;return v;}
 public static void Lancer(string[] A){if(A[1]=="routes")Routes(int.Parse(A[2]));else Chocs();}
 static void Routes(int n){BancTournee.Carte();var N=BancTournee.Points;var V=BancTournee.Voisins;var c=BancTournee.LaCarte;var reste=new PlacementHill.Reseau(N,Enumerable.Range(0,18).SelectMany(i=>V[i].Where(j=>j>i).Select(j=>new Vector2Int(i,j))).ToList()).Jusqua(17);
  foreach(var (nom,erre) in new[]{("au plus court",0f),("un détour de temps en temps",.15f),("il erre",.4f)}){int ok=0,vuPoser=0,poses=0;var avant=new List<float>();var apres=new List<float>();var routes=new Dictionary<string,int>();
   for(int g=0;g<n;g++){UnityEngine.Random.r=new System.Random(g+1);var h=new System.Random(g*7+3);var b=c.NouveauBarrage();var places=new Dictionary<(int,int),Vector3>();void Poser(List<PlacementBarrage.Lieu> l,Vector3 oeil,bool dep){if(l==null)return;var q=new Dictionary<(int,int),Vector3>();foreach(var x in l){var p=c.PlaceDuBarrage(x,out _);if(!dep&&P(p-oeil).magnitude<180&&BancTournee.Voir(oeil,p)){vuPoser++;return;}q[(x.de,x.vers)]=p;}places=q;poses++;b.Pose(l);}
    Poser(b.AuDepart(()=>UnityEngine.Random.value),default,true);int a=16,i=0;float fait=0;bool touche=false;
    for(int k=0;k<40&&i!=17;k++){}
    a=16;i=0;for(int k=0;k<60;k++){var u=P(N[i]-N[a]).normalized;Poser(b.Engage(a,i),N[a]+u*18,false);
     if(places.TryGetValue((a,i),out var pl)){float m=P(pl-N[a]).magnitude;avant.Add(fait+m);apres.Add(P(N[i]-pl).magnitude+reste[i]);string r=$"{a}-{i}";routes[r]=routes.GetValueOrDefault(r)+1;touche=true;break;}
     fait+=P(N[i]-N[a]).magnitude;if(i==17)break;var o=V[i].Where(j=>j!=a&&j!=16).ToList();var av=o.Where(j=>reste[j]<reste[i]).ToList();var ch=av.Count==0||h.NextDouble()<erre?o:av;if(ch.Count==0)ch=new List<int>{a};int s=ch[h.Next(ch.Count)];a=i;i=s;}
    if(touche)ok++;}
   avant.Sort();apres.Sort();Console.WriteLine($"{nom,-28} : tombe sur le barrage {100f*ok/n:0.0} % ; avant : {avant[0]:0} à {avant[^1]:0} m (milieu {avant[avant.Count/2]:0}) ; après, jusqu'à l'abattoir : {apres[0]:0} à {apres[^1]:0} m (milieu {apres[apres.Count/2]:0}) ; remis à plus tard car visible : {vuPoser/(float)n:0.00} fois ; {routes.Count} routes différentes ({string.Join(" ",routes.OrderByDescending(r=>r.Value).Take(14).Select(r=>r.Key+":"+100*r.Value/Math.Max(1,ok)+"%"))})");}}
 // qui passe, en combien de temps, et a-t-on le temps de lui ouvrir la portière ?
 static string Un(ReglagesLivraison reg,float vite,float vise,bool arme,bool freine,out float duree,out bool sorti,bool log=false){
  Time.time=0;Time.deltaTime=1/60f;VehiculeAMoteur V(Vector3 p,float cap){var g=new GameObject();var v=g.AddComponent<VehiculeAMoteur>();v.Corps=g.AddComponent<CharacterController>();g.transform.position=p;g.transform.lacet=cap;PareChocs.De(v);return v;}
  var hs=new List<VehiculeAMoteur>();var gs=new List<GuetHill>();foreach(int c in new[]{1,-1}){var v=V(new Vector3(c*Ecart,0,0),Quaternion.LookRotation(new Vector3(-c*.97f,0,-.22f)).lacet);var p=PiloteTraqueHill.De(v);p.Reglages=reg;p.FreinAMain=true;hs.Add(v);gs.Add(new GuetHill{gameObject=v.gameObject,PickUp=v,Pilote=p,name="H",SeDefend=arme});}
  var J=V(new Vector3(0,0,-45),0);J.charge=4.1f;J.vitesse=vite/3.6f;var pj=PareChocs.De(J);var tr=new GameObject().AddComponent<Remorque>();var bc=tr.gameObject.AddComponent<BoxCollider>();bc.size=new Vector3(3.1f,3,8.9f);bc.center=new Vector3(0,1.5f,-.15f);tr.transform.position=J.transform.position-new Vector3(0,0,8.65f);
  var car=new Carambolages{gameObject=new GameObject()};car.Preparer(pj,tr,gs,reg);car.Actif=true;var uC=typeof(Carambolages).GetMethod("Update",F);var uP=typeof(PareChocs).GetMethod("Update",F);var uT=typeof(PiloteTraqueHill).GetMethod("Update",F);
  Physics.mur=(o,d,m)=>{for(float l=0;l<m;l+=.4f)if(Mathf.Abs((o+d*l).x)>7.6f)return l;return m;};Physics.haie=new GameObject().AddComponent<BoxCollider>();Physics.haie.bounds=new Bounds{size=new Vector3(1,3,7)};
  float touche=-1,tient=0,porte=-1,vApres=0;duree=99;sorti=false;bool arrete=false;
  while(Time.time<40){Time.time+=Time.deltaTime;VehiculeAMoteur.image++;float dt=Time.deltaTime;var jp=J.transform.position;
   float an=Vector3.SignedAngle(J.transform.forward,new Vector3(vise,0,Mathf.Max(jp.z+7,1))-jp,Vector3.up);bool stop=freine&&!arrete&&jp.z>-19;if(stop&&J.vitesse<.2f)arrete=true;
   J.Conduire(stop?0:J.vitesse<vite/3.6f||touche>=0||arrete?1:0,stop?1:0,Mathf.Clamp(an/12,-1,1));
   var at=J.transform.position-J.transform.forward*2.45f;tr.transform.lacet=Quaternion.LookRotation(P(at-tr.transform.position)).lacet+tr.d*57.3f*dt;tr.d=Mathf.MoveTowards(tr.d,0,3*dt);tr.transform.position=at-tr.transform.forward*6.2f;
   uP.Invoke(pj,null);foreach(var v in hs){uT.Invoke(v.GetComponent<PiloteTraqueHill>(),null);uP.Invoke(v.GetComponent<PareChocs>(),null);v.Conduire(0,1,0);}uC.Invoke(car,null);
   bool ici=arrete||pj.DernierCoup>0;if(touche<0&&ici){touche=Time.time;porte=Time.time+.4f+(arrete?17f:5f)/6.5f;}if(touche>=0&&vApres==0&&Time.time>touche+.25f)vApres=J.vitesse*3.6f;
   if(!Seul&&touche>=0&&Time.time>porte&&!sorti){if(Mathf.Abs(J.vitesse)<=reg.vitesseSecouer)tient+=dt;else tient=0;if(tient>reg.secondesPortiere){sorti=true;duree=Time.time-touche;return $"sorti de force {duree:0.0} s après";}}
   if(log&&(int)(Time.time*2)!=(int)((Time.time-dt)*2))Console.WriteLine($"  {Time.time:0.0} z {jp.z:0.0} x {jp.x:0.0} {J.vitesse*3.6f:0} km/h | {string.Join(" | ",hs.Select(v=>$"{v.transform.position.x:0.0},{v.transform.position.z:0.0} {v.transform.lacet:0}°"))}");
   if(tr.transform.position.z-4.6f>2){duree=Time.time-touche;return $"passe en {duree:0.0} s (juste après le choc : {vApres:0} km/h)";}}
  return "coincé 40 s";}
 static void Chocs(){var reg=new ReglagesLivraison();if(Environment.GetEnvironmentVariable("ECART") is string ec)Ecart=float.Parse(ec);if(Environment.GetEnvironmentVariable("POIDS") is string p)reg.poidsBlocage=float.Parse(p);if(Environment.GetEnvironmentVariable("POUSSE") is string q)reg.vitessePousser=float.Parse(q);
  foreach(bool arme in new[]{false,true})foreach(var (nom,v,fr) in new[]{("fonce à 70",70f,false),("arrive à 40",40f,false),("s'arrête puis pousse",40f,true)})foreach(float x in new[]{0f,1f,3f,5f,6.3f}){Seul=true;var a=Un(reg,v,x,arme,fr,out _,out _);Seul=false;Console.WriteLine($"{(arme?"arme ":"sans ")} {nom,-22} vise {x,3:0.0} m : si personne ne vient : {a} ; avec les hommes : {Un(reg,v,x,arme,fr,out _,out _)}");}}
}
