using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE LIVRAISON D'UN CONTRAT (2026-11-29, les services des Reed : les caisses d'armes, les pièces de la casse) : des objets qu'on porte
    // (ObjetTransportable) posés dans une zone de DÉPART, à porter (à la main ou dans le coffre d'un véhicule) jusqu'à la zone de dépôt
    // jaune d'ARRIVÉE (DemenagementFox : objectif « … · 2 / 4 », boussole, cadre au sol) ; quelqu'un peut attendre à l'arrivée (l'acheteur).
    // Tout livré : « fini » (le service du contrat compte). Le contrat l'arrête (`Retirer`). Sauvée par son contrat (`Instantane`, monde).
    public class LivraisonClan : MonoBehaviour
    {
        readonly List<ObjetTransportable> objets = new List<ObjetTransportable>();
        GameObject personne;
        DemenagementFox mission;
        Vector3 arrivee;
        Quaternion rotationArrivee;
        Vector2 tailleArrivee;

        // Pose la livraison. « sauve » (Instantane) : les objets là où ils étaient, la même zone d'arrivée ; sinon au départ.
        public static LivraisonClan Creer(string nom, GameObject[] modeles, Transform repereDepart, Vector2 centreDepart, Vector2 tailleDepart,
            Vector3 arriveeMonde, Quaternion rotationArrivee, Vector2 tailleArrivee, GameObject modelePersonne, Vector3 personneMonde,
            Quaternion rotationPersonne, string cle, string texte, System.Action fini, System.Func<bool> enCours, int[] sauve = null)
        {
            var l = new GameObject(nom).AddComponent<LivraisonClan>();
            int n = 0;
            if (sauve != null && sauve.Length >= 1) n = sauve[0];
            // l'arrivée : sauvée (après les objets), sinon celle donnée
            int z = 1 + n * 5;
            if (sauve != null && z + 5 < sauve.Length)
            {
                arriveeMonde = new Vector3(sauve[z], sauve[z + 1], sauve[z + 2]) / 100f;
                rotationArrivee = Quaternion.Euler(0f, sauve[z + 3] / 10f, 0f);
                tailleArrivee = new Vector2(sauve[z + 4], sauve[z + 5]) / 100f;
            }
            l.arrivee = arriveeMonde;
            l.rotationArrivee = rotationArrivee;
            l.tailleArrivee = tailleArrivee;
            // les objets : en grille dans la zone de départ (sauvés : leur place)
            var aRanger = new List<(ObjetTransportable, Vector3)>();
            int colonnes = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(modeles.Length)));
            for (int i = 0; i < modeles.Length; i++)
            {
                if (!modeles[i]) continue;
                Vector3 position;
                Quaternion rotation;
                int etat = 0, k = 1 + i * 5;
                if (sauve != null && i < n && k + 4 < sauve.Length)
                {
                    etat = sauve[k];
                    position = new Vector3(sauve[k + 1], sauve[k + 2], sauve[k + 3]) / 100f;
                    rotation = Quaternion.Euler(0f, sauve[k + 4] / 10f, 0f);
                }
                else
                {
                    int lignes = Mathf.CeilToInt(modeles.Length / (float)colonnes);
                    float x = centreDepart.x + tailleDepart.x * (((i % colonnes) + 0.5f) / colonnes - 0.5f) * 0.8f;
                    float zz = centreDepart.y + tailleDepart.y * (((i / colonnes) + 0.5f) / lignes - 0.5f) * 0.8f;
                    var p = repereDepart.TransformPoint(new Vector3(x, 0f, zz));
                    position = QuartierResidentiel.AuSol(p, repereDepart.position.y) + Vector3.up * 0.02f;
                    rotation = repereDepart.rotation * Quaternion.Euler(0f, Random.Range(-15f, 15f), 0f);
                }
                var o = Instantiate(modeles[i], position, rotation);
                o.name = $"{modeles[i].name} ({nom})";
                var objet = o.GetComponent<ObjetTransportable>();
                if (!objet) { Destroy(o); continue; }
                l.objets.Add(objet);
                if (etat == 1) aRanger.Add((objet, position));
            }
            // quelqu'un qui attend à l'arrivée
            if (modelePersonne)
            {
                if (sauve != null && z + 9 < sauve.Length)
                {
                    personneMonde = new Vector3(sauve[z + 6], sauve[z + 7], sauve[z + 8]) / 100f;
                    rotationPersonne = Quaternion.Euler(0f, sauve[z + 9] / 10f, 0f);
                }
                l.personne = Instantiate(modelePersonne, personneMonde, rotationPersonne);
                l.personne.name = modelePersonne.name + $" ({nom})";
            }
            // la zone de dépôt (une DemenagementFox, posée sur le sol de l'arrivée)
            var m = new GameObject($"{nom} (zone de dépôt)");
            m.transform.SetParent(l.transform, false);
            m.transform.SetPositionAndRotation(arriveeMonde, rotationArrivee);
            l.mission = m.AddComponent<DemenagementFox>();
            l.mission.Configurer(l.objets, new Vector3(0f, 1f, 0f), new Vector3(tailleArrivee.x, 2f, tailleArrivee.y), cle, texte, fini, enCours);
            l.mission.Commencer();
            if (aRanger.Count > 0) l.StartCoroutine(RemettreDansLesCoffres(aRanger));
            Debug.Log($"Ranch : livraison « {nom} » : {l.objets.Count} objet(s) ; zone de dépôt à ({arriveeMonde.x:0}, {arriveeMonde.z:0}), {tailleArrivee.x:0.0} × {tailleArrivee.y:0.0} m{(sauve != null ? " (reprise de la sauvegarde)" : "")}.");
            return l;
        }

        // Retire tout (le contrat annulé ou raté) ; les objets dans un coffre ou en main aussi.
        public void Retirer()
        {
            foreach (var o in objets) if (o) Destroy(o.gameObject);
            if (personne) Destroy(personne);
            Destroy(gameObject);
        }

        // Le lieu de la zone de dépôt (la fenêtre de debug y téléporte).
        public Transform Zone => mission ? mission.transform : transform;
        public Transform Premier { get { foreach (var o in objets) if (o && o.EtatActuel == ObjetTransportable.Etat.AuSol) return o.transform; return null; } }

        // objets (nombre, puis par objet : état 0 au sol/porté, 1 dans un coffre ; position cm ; rotation dixièmes de degré), la zone
        // d'arrivée (position cm, rotation, taille cm), puis la personne (position cm, rotation) s'il y en a une
        public int[] Instantane()
        {
            var v = new List<int> { objets.Count };
            foreach (var o in objets)
            {
                var p = o ? o.transform.position : Vector3.zero;
                v.Add(o && o.EtatActuel == ObjetTransportable.Etat.Range ? 1 : 0);
                v.Add(Mathf.RoundToInt(p.x * 100f)); v.Add(Mathf.RoundToInt(p.y * 100f)); v.Add(Mathf.RoundToInt(p.z * 100f));
                v.Add(o ? Mathf.RoundToInt(o.transform.eulerAngles.y * 10f) : 0);
            }
            v.Add(Mathf.RoundToInt(arrivee.x * 100f)); v.Add(Mathf.RoundToInt(arrivee.y * 100f)); v.Add(Mathf.RoundToInt(arrivee.z * 100f));
            v.Add(Mathf.RoundToInt(rotationArrivee.eulerAngles.y * 10f));
            v.Add(Mathf.RoundToInt(tailleArrivee.x * 100f)); v.Add(Mathf.RoundToInt(tailleArrivee.y * 100f));
            if (personne)
            {
                var p = personne.transform.position;
                v.Add(Mathf.RoundToInt(p.x * 100f)); v.Add(Mathf.RoundToInt(p.y * 100f)); v.Add(Mathf.RoundToInt(p.z * 100f));
                v.Add(Mathf.RoundToInt(personne.transform.eulerAngles.y * 10f));
            }
            return v.ToArray();
        }

        // Celles qui étaient dans le coffre d'un véhicule : remises dedans (une image après : les véhicules sont relus).
        static IEnumerator RemettreDansLesCoffres(List<(ObjetTransportable objet, Vector3 ou)> liste)
        {
            yield return null;
            foreach (var (objet, ou) in liste)
            {
                if (!objet) continue;
                CoffreVehicule meilleur = null;
                float d2 = 36f;
                foreach (var v in FindObjectsByType<Vehicule>(FindObjectsSortMode.None))
                {
                    var c = CoffreVehicule.De(v);
                    if (!c || c.CaseLibre < 0) continue;
                    float d = (v.transform.position - ou).sqrMagnitude;
                    if (d < d2) { d2 = d; meilleur = c; }
                }
                if (meilleur) meilleur.Remplacer(meilleur.CaseLibre, objet);
            }
        }
    }

    // DES ZONES LIBRES AUTOUR D'UN POINT (2026-11-29) : comme la zone de dépôt du déménagement (rien ne gêne, sol à peu près plat :
    // ContratFox.GeneDansZone), mais cherchée en spirale autour d'un point du repère (le chef des Reed, la casse), de plus en plus loin,
    // puis plus petite.
    public static class ZonesLibres
    {
        static readonly Vector2[] Tailles = { new Vector2(4f, 4f), new Vector2(3.2f, 3.2f), new Vector2(2.6f, 2.6f) };

        public static bool Autour(Transform repere, Vector2 depart, out Vector2 centre, out Vector2 taille)
        {
            foreach (var t in Tailles)
                for (float r = 0f; r <= 16f; r += 2f)
                {
                    int pas = r <= 0f ? 1 : 8 + (int)r * 2;
                    for (int k = 0; k < pas; k++)
                    {
                        float a = k * Mathf.PI * 2f / pas;
                        var c = depart + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (ContratFox.GeneDansZone(repere, c, t) == null) { centre = c; taille = t; return true; }
                    }
                }
            centre = depart;
            taille = Tailles[Tailles.Length - 1];
            return false;
        }
    }
}
