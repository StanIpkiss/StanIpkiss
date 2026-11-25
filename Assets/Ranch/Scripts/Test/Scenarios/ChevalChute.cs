#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // Le joueur monte le cheval (vraies touches simulées) et galope droit sur une clôture : le cheval doit la percuter et tomber, le cavalier être
    // projeté, puis tous deux se relever (cheval debout et animé, joueur de nouveau maître de son corps). Images avant le choc, pendant la chute, et après.
    public class ChevalChute : Scenario
    {
        public override string Description => "galoper sur une clôture : chute du cheval et du cavalier, puis relevage";
        public override float DureeMax => 60f;
        protected virtual float Lacet => 0f;   // l'angle d'approche de la clôture (°)

        public override IEnumerator Jouer(Banc banc)
        {
            // La vraie scène du jeu (joueur, interface...) ; l'arène de test est loin du décor.
            yield return banc.ChargerScene("Assets/Ranch/Scenes/BacASable.unity");
            var o = Banc.Arene;
            banc.Sol(300f, o);
            // Une clôture comme celle de la carrière : trois lisses (14 cm) espacées d'environ 35 cm, des poteaux tous les 3 m. Un mur plein cacherait le
            // défaut qu'on cherche : les pattes qui passent entre les lisses et le cheval qui reste accroché.
            var blanc = new Color(0.9f, 0.9f, 0.85f);
            foreach (float h in new[] { 0.45f, 0.9f, 1.35f }) banc.Boite("Lisse", o + new Vector3(0f, h, 50f), new Vector3(140f, 0.14f, 0.08f), blanc);
            for (float x = -69f; x <= 69f; x += 3f) banc.Boite("Poteau", o + new Vector3(x, 0.75f, 50f), new Vector3(0.15f, 1.5f, 0.15f), blanc);
            var joueur = Joueur.Actuel;
            banc.Verifier(joueur, "la scène a un joueur");
            if (!joueur) yield break;
            var joueurObjet = joueur.gameObject;
            var mains = joueurObjet.GetComponent<Mains>();
            var cheval = Cheval.Tous.FirstOrDefault(c => !c.Sauvage);
            banc.Verifier(cheval, "la scène a un cheval");
            if (!cheval) yield break;
            Deplacer(joueurObjet, o + new Vector3(3f, 0.1f, -3f), 0f);
            Deplacer(cheval.gameObject, o + new Vector3(0f, 0.05f, 0f), Lacet);
            yield return banc.Attendre(0.5f);
            // Ni le débourrage (selon la partie sauvegardée, ce cheval n'est pas toujours dressé) ni la selle ne sont ce que ce scénario teste.
            // Un cheval sauvage (le cheval du rond) ne se monte pas : rendu ordinaire le temps de l'essai.
            var sauvage = cheval.GetComponent<BeteSauvage>();
            if (sauvage && sauvage.Sauvage)
            {
                var ss = new UnityEditor.SerializedObject(sauvage);
                ss.FindProperty("sauvage").boolValue = false;
                ss.ApplyModifiedPropertiesWithoutUndo();
            }
            var so = new UnityEditor.SerializedObject(cheval);
            so.ApplyModifiedPropertiesWithoutUndo();

            banc.CameraSuit("profil", cheval.transform, new Vector3(9f, 2.5f, 0f), 1.2f, 40f);
            banc.CameraSuit("arriere", cheval.transform, new Vector3(2f, 3.2f, -9f), 1.2f, 45f);
            var bassin = cheval.GetComponentsInChildren<Transform>().First(t => t.name == "pelvis");
            var tete = cheval.GetComponentsInChildren<Transform>().First(t => t.name == "head");
            banc.CameraSuit("bassin_cote", bassin, new Vector3(9f, 1.5f, 0f), 0f, 45f, true);
            banc.CameraSuit("bassin_face", bassin, new Vector3(-3f, 2f, -9f), 0f, 45f, true);
            banc.Camera("clôture", o + new Vector3(-12f, 3.5f, 56f), o + new Vector3(0f, 0.8f, 50f), 50f);
            banc.Camera("derriere_cloture", o + new Vector3(-6f, 2.5f, 58f), o + new Vector3(0f, 0.6f, 49f), 55f);

            cheval.Interagir(mains);
            banc.Note($"montée : débourré {cheval.EstDebourre}, sauvage {cheval.Sauvage}, en chute {cheval.EnChute}, brouette {mains.Brouette}, bête menée {mains.BeteMenee}, poule {mains.PouleTenue}, tuyau {mains.Tuyau}, selle {cheval.EstSelle}, cheval à {cheval.transform.position}, joueur à {joueurObjet.transform.position}");
            yield return banc.AttendreJusqua(() => cheval.EnSelle, 3f, "le joueur est en selle");
            banc.Verifier(cheval.EnSelle, "le joueur est en selle");
            yield return banc.Attendre(0.5f);
            yield return AvantGalop(banc, cheval);

            // Le galop : [Maj] + [Z] (la touche physique wKey).
            banc.Touche(Key.W, true);
            banc.Touche(Key.LeftShift, true);
            yield return null;
            banc.Note($"clavier du jeu : {Keyboard.current?.name}, W enfoncée : {Keyboard.current?.wKey.isPressed}, Maj : {Keyboard.current?.leftShiftKey.isPressed}");
            yield return banc.AttendreJusqua(() => cheval.Vitesse >= 8.5f, 8f, "le cheval galope (8,5 m/s)");
            banc.Capturer("galop");
            banc.Note($"au galop : position {cheval.transform.position}, au sol {cheval.AuSol}, sol {cheval.Sol?.name}");
            float limite = banc.Temps + 8f;
            while (!cheval.EnChute && banc.Temps < limite)
            {
                banc.Mesurer("vitesse", cheval.Vitesse);
                banc.Mesurer("z", cheval.transform.position.z - Banc.Arene.z);
                banc.Mesurer("y", cheval.transform.position.y);
                yield return null;
            }
            banc.Verifier(cheval.EnChute, "le choc contre la clôture déclenche la chute");
            banc.Note($"le cheval tombe à z = {cheval.transform.position.z:F1} (clôture en z = 50), vitesse avant le choc {banc.Derniere("vitesse"):F1} m/s");
            banc.LacherLesTouches();
            banc.Verifier(!cheval.EnSelle, "le cavalier n'est plus en selle");
            // La chute, image par image : où vont le bassin et la tête (un ragdoll qui explose les envoie à des dizaines de mètres).
            var debutChute = banc.Temps;
            var depart = bassin.position;
            bool c1 = false, c2 = false, c3 = false, projete = false;
            while (cheval.EnChute && banc.Temps - debutChute < 8f)
            {
                float dt = banc.Temps - debutChute;
                if (banc.Temps - debutChute < 0.12f)
                    banc.Note("ragdoll : " + string.Join(" | ", cheval.GetComponent<ChuteCheval>().EtatDesCorps().Select(e => $"{e.nom} y={e.position.y:F2} v=({e.vitesse.x:F1},{e.vitesse.y:F1},{e.vitesse.z:F1})")));
                if (dt > 0.3f && dt < 1f && joueurObjet.GetComponent<Rigidbody>() && !joueurObjet.GetComponent<CharacterController>().enabled) projete = true;
                var etat = cheval.GetComponent<ChuteCheval>().EtatDesCorps().ToList();
                if (etat.Count > 0 && dt > 0.1f)
                {
                    // Des jambes qui fouettent : vitesse de rotation des segments de jambe, et distance sabot - bassin (une jambe fait ~1,3 m).
                    banc.Mesurer("rotation_jambes", etat.Where(e => e.nom.StartsWith("av") || e.nom.StartsWith("ar")).Max(e => e.rotation));
                    var pos = etat.ToDictionary(e => e.nom, e => e.position);
                    banc.Mesurer("ecart_sabot_bassin", new[] { "avG_bas", "avD_bas", "arG_bas", "arD_bas" }.Max(n => Vector3.Distance(pos[n], pos["bassin"])));
                }
                if (etat.Count > 0 && dt < 0.5f)
                {
                    // Un cheval n'est pas un bloc : juste après le choc, la tête et le bassin n'ont plus la même vitesse (m/s).
                    var vit = etat.ToDictionary(e => e.nom, e => e.vitesse);
                    banc.Mesurer("ecart_vitesse_tete_bassin", (vit["tete"] - vit["bassin"]).magnitude);
                    banc.Mesurer("ecart_vitesse_poitrail_bassin", (vit["poitrail"] - vit["bassin"]).magnitude);
                }
                banc.Mesurer("bassin_y", bassin.position.y);
                banc.Mesurer("bassin_distance", Vector3.Distance(bassin.position, depart));
                banc.Mesurer("tete_y", tete.position.y);
                if (cheval.GetComponent<ChuteCheval>().EtatDesCorps().Any()) banc.Mesurer("depasse_cloture", cheval.GetComponent<ChuteCheval>().EtatDesCorps().Select(e => e.position.z).DefaultIfEmpty(float.NegativeInfinity).Max() - (Banc.Arene.z + 50f));
                if (!c1 && dt > 0.15f) { banc.Capturer("chute_a"); c1 = true; }
                if (!c2 && dt > 0.6f) { banc.Capturer("chute_b"); c2 = true; }
                if (!c3 && dt > 1.5f) { banc.Capturer("chute_c"); c3 = true; }
                yield return null;
            }
            banc.Verifier(banc.Maximum("bassin_y") < 6f, $"le ragdoll reste raisonnable : le bassin monte au plus à {banc.Maximum("bassin_y"):F1} m");
            banc.Verifier(banc.Maximum("bassin_distance") < 25f, $"le ragdoll ne part pas au loin : au plus {banc.Maximum("bassin_distance"):F1} m du point de choc");
            banc.Verifier(banc.Maximum("depasse_cloture") < 0.15f, $"le cheval ne passe pas dans la clôture : au plus {banc.Maximum("depasse_cloture"):F2} m au-delà des lisses");
            // Le cavalier a été lancé : il a quitté le cheval.
            float distance = Vector3.Distance(joueurObjet.transform.position, cheval.transform.position);
            banc.Note($"distance cavalier - cheval : {distance:F1} m");
            banc.Verifier(projete, "le cavalier est projeté (corps physique, sans CharacterController) pendant la chute");

            yield return banc.AttendreJusqua(() => !cheval.EnChute, 15f, "le cheval est de nouveau debout");
            banc.Verifier(!cheval.EnChute, "le cheval a fini de se relever");
            yield return banc.AttendreJusqua(() => joueurObjet.GetComponent<CharacterController>().enabled, 10f, "le cavalier reprend son corps (CharacterController)");
            yield return banc.Attendre(1.0f);
            banc.Capturer("apres");
            var animator = cheval.GetComponentInChildren<Animator>();
            banc.Verifier(animator && animator.enabled, "l'Animator du cheval est de nouveau actif");
            banc.Verifier(cheval.Sante < 100f, $"le cheval a perdu de la santé (reste {cheval.Sante:F0})");
            banc.Verifier(Mathf.Abs(cheval.transform.position.y) < 1f, $"le cheval est au sol (y = {cheval.transform.position.y:F2})");
            banc.Verifier(Mathf.Abs(joueurObjet.transform.position.y) < 1f, $"le joueur est au sol (y = {joueurObjet.transform.position.y:F2})");
            // On peut le remonter.
            cheval.Interagir(mains);
            yield return banc.Attendre(1f);
            banc.Verifier(cheval.EnSelle, "on peut remonter sur le cheval après la chute");
            yield return ApresRemontee(banc, cheval);
        }

        // Pour un scénario dérivé : avant le galop (le cheval monté, à l'arrêt), puis une fois remonté après la chute.
        protected virtual IEnumerator AvantGalop(Banc banc, Cheval cheval) { yield break; }
        protected virtual IEnumerator ApresRemontee(Banc banc, Cheval cheval) { yield break; }

        // Pose un objet à un endroit en coupant son CharacterController le temps du déplacement (sinon il le ramène).
        static void Deplacer(GameObject objet, Vector3 position, float lacet)
        {
            var controleur = objet.GetComponent<CharacterController>();
            bool etait = controleur && controleur.enabled;
            if (etait) controleur.enabled = false;
            objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, lacet, 0f));   // face à +Z, tourné de `lacet`
            if (etait) controleur.enabled = true;
        }

    }

    // Le bruit des sabots survit-il à une chute ? (Benjamin : « je suis tombé de mon cheval, je suis remonté dessus et les sons ne marchaient plus. »)
    // Le cheval monté marche 4 s (coups comptés), galope dans la clôture, tombe, se relève ; remonté, il remarche 4 s : les coups doivent revenir.
    public class ChevalSabotsChute : ChevalChute
    {
        public override string Description => "après une chute et la remontée, les sabots sonnent de nouveau";
        public override float DureeMax => 80f;
        int coups, appuis;
        SabotsCheval sabots;

        protected override IEnumerator AvantGalop(Banc banc, Cheval cheval)
        {
            sabots = cheval.GetComponent<SabotsCheval>();
            banc.Verifier(sabots, "le cheval a SabotsCheval");
            if (!sabots) yield break;
            sabots.Coup += (i, clip, h) => coups++;
            sabots.Appui += (i, sol, allure) => appuis++;
            banc.Note($"sons : {(sabots.Sons ? sabots.Sons.name : "aucun")}");
            yield return Marcher(banc, cheval, "avant la chute");
        }

        protected override IEnumerator ApresRemontee(Banc banc, Cheval cheval)
        {
            if (!sabots) yield break;
            // Relevé contre la clôture, face à elle : il pivote d'abord pour avoir de la place devant lui.
            banc.Note($"relevé à z = {cheval.transform.position.z - Banc.Arene.z:F1} (clôture à 50), cap {cheval.transform.eulerAngles.y:F0}°");
            banc.Touche(Key.A, true);
            yield return banc.AttendreJusqua(() => Vector3.Dot(cheval.transform.forward, Vector3.back) > 0.8f, 8f, "le cheval a fait demi-tour");
            banc.LacherLesTouches();
            yield return Marcher(banc, cheval, "après la chute");
        }

        IEnumerator Marcher(Banc banc, Cheval cheval, string quand)
        {
            int c0 = coups, a0 = appuis;
            banc.Touche(Key.W, true);
            float fin = banc.Temps + 4f;
            var hMin = new float[4]; var hMax = new float[4];
            for (int i = 0; i < 4; i++) { hMin[i] = float.MaxValue; hMax[i] = float.MinValue; }
            while (banc.Temps < fin)
            {
                for (int i = 0; i < 4; i++)
                {
                    var e = sabots.EtatSabot(i);
                    if (float.IsNaN(e.hauteur)) continue;
                    hMin[i] = Mathf.Min(hMin[i], e.hauteur);
                    hMax[i] = Mathf.Max(hMax[i], e.hauteur);
                }
                yield return null;
            }
            banc.Note($"{quand} : par sabot, hauteur brute min..max (cm) et point le plus bas retenu : " + string.Join(" ; ", Enumerable.Range(0, 4)
                .Select(i => $"{hMin[i] * 100f:F0}..{hMax[i] * 100f:F0} bas {sabots.EtatSabot(i).bas * 100f:F0}")));
            banc.LacherLesTouches();
            string hauteurs = string.Join(" / ", Enumerable.Range(0, 4).Select(i => $"{sabots.HauteurSabot(i) * 100f:F0}"));
            banc.Note($"{quand} : {appuis - a0} appuis, {coups - c0} coups en 4 s de marche (vitesse {cheval.Vitesse:F1} m/s) ; " +
                      $"hauteur des sabots au-dessus de leur point le plus bas : {hauteurs} cm");
            banc.Verifier(appuis - a0 >= 8 && coups - c0 >= 8, $"{quand} : les sabots sonnent en marchant ({appuis - a0} appuis, {coups - c0} coups en 4 s)");
            yield return banc.AttendreJusqua(() => Mathf.Abs(cheval.Vitesse) < 0.2f, 6f, "le cheval s'arrête");
        }
    }

    // Le même choc, de biais (le cheval arrive à 40° de la clôture, comme en jeu quand on ne la prend pas de face) : le corps se couche le long des lisses.
    public class ChevalChuteBiais : ChevalChute
    {
        public override string Description => "galoper de biais sur une clôture : le cheval tombe sans rester accroché dans les lisses";
        protected override float Lacet => 40f;
    }
}
#endif
