using System; using System.Globalization; using UnityEngine; using Ranch;
// « vitre » : le bras de John par la fenêtre (PoseFenetre), pour tous les regards. « vitre poses » : les poses, une par ligne, pour les dessiner.
static class BancVitre {
 const float Bras = 0.535f;   // épaule -> poignet, mesuré sur Joueur.fbx (x 0,9736)
 static Vector3 Tourner(Vector3 v, float lacet) { float a = lacet * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }
 public static Vector3 Epaule(float lacet, Vector3 tete, float buste) => tete - Tourner(new Vector3(0, 0, .1f), lacet) + new Vector3(0, -.087f, 0) + Tourner(new Vector3(-.185f, -.115f, -.033f), buste);
 static Vector3 Sens(float lacet, float haut) => Tourner(new Vector3(0, Mathf.Sin(haut * Mathf.Deg2Rad), Mathf.Cos(haut * Mathf.Deg2Rad)), lacet);
 static float VitreX(float y) => PoseFenetre.AppuiX + (PoseFenetre.HautX - PoseFenetre.AppuiX) * (y - PoseFenetre.AppuiY) / (PoseFenetre.HautY - PoseFenetre.AppuiY);
 // le regard tenu : un joueur qui tourne n'importe comment, de n'importe où
 static void Bloque() { var h = new System.Random(5); int sauts = 0, dehors = 0; for (int e = 0; e < 4000; e++) { float regard = (float)h.NextDouble() * 360 - 180, suivi = PoseFenetre.Depart(regard), marge = PoseFenetre.Depasse(suivi); float sens = h.Next(2) * 2 - 1, vite = 2 + (float)h.NextDouble() * 90;
   for (int i = 0; i < 120; i++) { float avant = suivi; marge = Mathf.MoveTowards(marge, 0, 420 / 60f); regard = Mathf.DeltaAngle(0, suivi + sens * vite); suivi = PoseFenetre.Retenir(suivi, regard, marge); if (Mathf.Abs(suivi - avant) > Mathf.Max(vite, 7.01f) + .01f) sauts++; if (i > 30 && (suivi < PoseFenetre.Derriere - .01f || suivi > PoseFenetre.ADroite + .01f)) dehors++; } }
  Console.WriteLine($"regard tenu : 4000 rotations ; sauts d'un bord à l'autre {sauts}, regards hors des bornes {dehors}"); }
 public static void Lancer(string[] A) {
  if (A.Length > 1 && A[1] == "bloque") { Bloque(); return; }
  var I = CultureInfo.InvariantCulture; bool poses = A.Length > 1 && A[1] == "poses"; int rate = 0, n = 0; float pire = 0;
  if (!poses) Console.WriteLine("lacet  haut | manque au bras | bras dans l'ouverture | arme à l'écran (droite ; haut, degrés) | tir libre à 6 / 15 / 40 m");
  for (float l = 40; l >= -172; l -= poses ? 1 : 5) foreach (float h in poses ? new[] { 0f } : new[] { -15f, 0f, 15f }) {
   PoseFenetre.Lire(l, h, out var tete, out var arme, out float buste); var sens = Sens(l, h); var ep = Epaule(l, tete, buste);
   var poignet = arme + new Vector3(0, -.045f, 0) - sens * .06f; float manque = Mathf.Max(0, (poignet - ep).magnitude - Bras);
   var canon = arme + new Vector3(0, .056f, 0) + sens * .198f;
   if (poses) { Console.WriteLine(string.Format(I, "{0} {1} {2} {3} {4} {5} {6} {7}", l, buste, tete.x, tete.y, tete.z, arme.x, arme.y, arme.z)); continue; }
   n++; pire = Mathf.Max(pire, manque); string ouverture = "déjà dehors";
   if (ep.x > VitreX(ep.y)) { float k = 0; while (k < 1 && (ep + (poignet - ep) * k).x > VitreX((ep + (poignet - ep) * k).y)) k += .01f; var p = ep + (poignet - ep) * k; float dev = PoseFenetre.FenetreAvantBas + (PoseFenetre.FenetreAvantHaut - PoseFenetre.FenetreAvantBas) * (p.y - PoseFenetre.AppuiY) / .414f;
    bool ok = p.y > PoseFenetre.AppuiY + .04f && p.y < PoseFenetre.HautY - .04f && p.z > PoseFenetre.FenetreArriere + .03f && p.z < dev - .03f; if (!ok) rate++; ouverture = (ok ? "ok" : "RATE") + string.Format(I, " y {0:0.00} z {1:0.00}", p.y, p.z); }
   var r = arme - tete; float droite = Vector3.Dot(r, Tourner(new Vector3(1, 0, 0), l)), devant = Vector3.Dot(r, sens), hautV = r.y * Mathf.Cos(h * Mathf.Deg2Rad) - Vector3.Dot(r, Tourner(new Vector3(0, 0, 1), l)) * Mathf.Sin(h * Mathf.Deg2Rad);
   string tir = ""; foreach (float d in new[] { 6f, 15f, 40f }) { var but = tete + sens * d; if (but.y < .1f) but = tete + sens * ((tete.y - .1f) / -sens.y); tir += PoseFenetre.Libre(canon, but) ? " oui" : " NON"; }
   Console.WriteLine(string.Format(I, "{0,5} {1,5} | {2:0.00} m | {3,-22} | {4,4:0} ; {5,4:0} |{6}", l, h, manque, ouverture, Mathf.Atan2(droite, devant) * Mathf.Rad2Deg, Mathf.Atan2(hautV, devant) * Mathf.Rad2Deg, tir));
  }
  if (!poses) Console.WriteLine($"{n} regards : bras hors de l'ouverture {rate}, le plus qu'il manque au bras {pire * 100:0} cm");
 }
}
