#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // La piste d'essai des sols, MONTÉ (Benjamin : « il détecte l'herbe et le sol où je suis », aucun autre cheval autour) : le joueur de la scène en selle
    // sur un cheval posé au début de quelques bandes, vraies touches ([Z] : le pas) ; pour chaque bande, le sol de chaque appui et les fichiers joués.
    public class PisteSolsMonte : Scenario
    {
        public override string Description => "monté, chaque bande de la piste des sols sonne comme son sol (sol lu et fichiers joués)";
        public override float DureeMax => 60f;

        static readonly string[] Bandes = { "Bande Route", "Bande Sable", "Bande Bois", "Bande Herbe" };

        public override IEnumerator Jouer(Banc banc)
        {
            var piste = GameObject.Find("Piste d'essai des sols (sabots)");
            var joueur = Object.FindAnyObjectByType<Joueur>();
            banc.Verifier(piste && joueur, "la piste et le joueur sont dans la scène");
            if (!piste || !joueur) yield break;
            var mains = joueur.GetComponent<Mains>();
            foreach (var nom in Bandes)
            {
                var bande = piste.transform.Find(nom);
                if (!bande) { banc.Note($"pas de {nom}"); continue; }
                var type = bande.GetComponent<SolSonore>().Type;
                Vector3 debut = bande.position - bande.forward * (bande.lossyScale.z / 2f - 4f) + Vector3.up * 0.1f;
                var objet = banc.Poser("Cheval", debut, Quaternion.LookRotation(bande.forward).eulerAngles.y);
                var cheval = objet.GetComponent<Cheval>();
                var so = new UnityEditor.SerializedObject(cheval);
                so.ApplyModifiedPropertiesWithoutUndo();
                var cc = joueur.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                joueur.transform.position = debut + bande.right * 2f;
                if (cc) cc.enabled = true;
                yield return banc.Attendre(0.3f);
                cheval.Interagir(mains);
                yield return banc.AttendreJusqua(() => cheval.EnSelle, 3f, "en selle");
                var sabots = objet.GetComponentInChildren<SabotsCheval>();
                var sols = new List<TypeSol>();
                var fichiers = new List<string>();
                sabots.Appui += (i, sol, allure) => sols.Add(sol);
                sabots.Coup += (i, clip, h) => fichiers.Add(clip ? clip.name : "-");
                banc.Touche(Key.W, true);
                yield return banc.Attendre(5f);
                banc.LacherLesTouches();
                string compte = string.Join(", ", sols.GroupBy(s => s).Select(g => $"{g.Key} ×{g.Count()}"));
                string sons = string.Join(", ", fichiers.GroupBy(f => f).Select(g => $"{g.Key} ×{g.Count()}"));
                banc.Note($"{nom} ({type}), monté : appuis {compte} ; fichiers joués : {sons}");
                banc.Verifier(sols.Count > 0 && sols.All(s => s == type), $"{nom} monté : {sols.Count(s => s == type)}/{sols.Count} appuis en {type}");
                cheval.Descendre();
                yield return banc.Attendre(1f);
                Object.Destroy(objet);
                yield return null;
            }
        }
    }
}
#endif
