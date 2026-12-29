using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA LIVRAISON À L'ABATTOIR dans la carte principale (2026-12-29, Benjamin : « des tests de livraison à l'abattoir, pour que je voie comment
    // c'est ; est-ce que c'est trop long, est-ce que c'est trop court »). Créé pendant le Play par « TOUT LANCER : livrer à l'abattoir » :
    //  - John au volant devant sa cabane, la remorque accrochée et pleine de bêtes adultes (ou, second bouton, déjà devant l'abattoir, prêt à reculer) ;
    //  - il chronomètre : la route, la manœuvre, puis du déchargement à l'argent. Tout va dans Logs/Tests/livraison_abattoir.txt.
    public class EssaiLivraisonAbattoir : MonoBehaviour
    {
        public static EssaiLivraisonAbattoir Instance { get; private set; }

        public Bovin modeleVache, modeleTaureau;
        public Pose depart;   // le pick-up devant la cabane

        const string Fichier = "Logs/Tests/livraison_abattoir.txt";
        const float PresDuQuai = 45f;

        public enum Moment { Prepare, Route, Recule, Decharge, Fini }
        public Moment EnCours { get; private set; }
        public string Resume { get; private set; } = "";

        VehiculeAMoteur pickUp;
        Remorque remorque;
        QuaiLivraison quai;
        bool depuisLeRanch;
        float debut, metres, vitesseMax, tRoute, tRecul, tPaye;
        int vendues, argent, chargees;
        Vector3 avant;

        void OnEnable() { Instance = this; Acheteur.BeteVendue += Vendue; }
        void OnDisable() { if (Instance == this) Instance = null; Acheteur.BeteVendue -= Vendue; }

        static void Noter(string quoi)
        {
            Debug.Log($"Ranch : livraison à l'abattoir : {quoi}");
#if UNITY_EDITOR
            Directory.CreateDirectory("Logs/Tests");
            File.AppendAllText(Fichier, quoi + "\n");
#endif
        }

        static string Duree(float s) => $"{Mathf.FloorToInt(s / 60f)} min {Mathf.FloorToInt(s % 60f):00} s";

        public string Etat => EnCours switch
        {
            Moment.Prepare => "On prépare le pick-up et les bêtes…",
            Moment.Route => $"Sur la route : {Duree(Time.time - debut)}, {metres:0} m parcourus. Encore {Loin():0} m à vol d'oiseau.",
            Moment.Recule => $"Devant l'abattoir : recule la remorque contre la barrière ({Duree(Time.time - debut - tRoute)}).",
            Moment.Decharge => $"À quai : ouvre la porte de la remorque, puis le bouton rouge dedans ({Duree(Time.time - debut - tRecul)}).",
            _ => "Fini. " + Resume,
        };

        float Loin() => quai && pickUp ? Vector3.ProjectOnPlane(quai.transform.position - pickUp.transform.position, Vector3.up).magnitude : 0f;

        public void Lancer(bool devantLAbattoir)
        {
            StopAllCoroutines();
            StartCoroutine(Preparer(devantLAbattoir));
        }

        IEnumerator Preparer(bool devantLAbattoir)
        {
            EnCours = Moment.Prepare;
            while (!Joueur.Actuel) yield return null;
            yield return new WaitForSeconds(1.5f);   // (la partie sauvée est relue)
            var mains = Joueur.Actuel.GetComponentInChildren<Mains>();
            if (mains && mains.Vehicule) mains.Vehicule.Descendre();
            yield return null;

            var objet = GameObject.Find("Pick-up du joueur");
            pickUp = objet ? objet.GetComponent<VehiculeAMoteur>() : null;
            foreach (var a in FindObjectsByType<AbattoirCentral>(FindObjectsSortMode.None)) if (a.Enclos) quai = a.Enclos.GetComponentInChildren<QuaiLivraison>();
            remorque = pickUp ? pickUp.GetComponentInChildren<Remorque>() : null;
            if (!remorque)
                foreach (var r in Remorque.Toutes)
                    if (r && r.EstUnVan && !r.Camion && !r.AUnPnj && (!remorque || r.GetComponent<VehiculeOffert>())) remorque = r;
            if (!mains || !pickUp || !remorque || !quai)
            {
                Debug.LogError($"Livraison à l'abattoir : il manque {(!mains ? "John" : !pickUp ? "le pick-up du joueur" : !remorque ? "une remorque à bêtes" : "l'abattoir (son quai)")} dans la carte.");
                yield break;
            }

            // les bêtes d'abord : la remorque pleine, la porte fermée
            remorque.PorteParPnj(false);
            var neuves = new List<Bovin>();
            for (int i = remorque.NombreBetes; i < remorque.PlacesBetes; i++)
            {
                bool taureau = i == remorque.PlacesBetes - 1;
                var b = Instantiate(taureau ? modeleTaureau : modeleVache, remorque.transform.position - remorque.transform.forward * 8f, remorque.transform.rotation);
                b.PreparerAchatAuPaturage(taureau ? Bovin.Sexe.Taureau : Bovin.Sexe.Vache, false, null);
                neuves.Add(b);
            }
            yield return null;
            yield return null;
            for (int i = 0; i < neuves.Count; i++)
            {
                neuves[i].EssaiCroissance(1f, 1.7f + 0.2f * i);   // (une adulte achetée pèse 250 kg, trop peu pour l'abattoir : ici 425 kg et plus)
                if (!remorque.ChargerParPnj(neuves[i])) Destroy(neuves[i].gameObject);
            }

            var place = depart;
            remorque.AccrocherA(pickUp);
            if (devantLAbattoir)
            {
                Vector3 dehors = quai.transform.forward;
                place = new Pose(quai.transform.position + dehors * (12f + remorque.LongueurDerriere), Quaternion.LookRotation(dehors));
            }
            Vector3 p = place.position;
            p.y = TerrainJeu.SolOuRoute(p, p.y, pickUp.transform) + 0.05f;
            pickUp.Arreter();
            pickUp.Restaurer(p, place.rotation, -1);
            remorque.Redresser();
            yield return null;
            remorque.Redresser();
            pickUp.MettreAuVolant(mains);

            depuisLeRanch = !devantLAbattoir;
            debut = Time.time;
            metres = vitesseMax = tRoute = tRecul = tPaye = 0f;
            vendues = argent = 0;
            chargees = remorque.NombreBetes;
            avant = pickUp.transform.position;
            Resume = "";
            Noter($"\n===== {System.DateTime.Now:yyyy-MM-dd HH:mm:ss} : {(depuisLeRanch ? "du ranch à l'abattoir" : "déjà devant l'abattoir")}, {chargees} bête(s), {Loin():0} m à vol d'oiseau =====");
            EnCours = depuisLeRanch ? Moment.Route : Moment.Recule;
        }

        void Update()
        {
            if (EnCours == Moment.Prepare || EnCours == Moment.Fini || !pickUp || !quai) return;
            float t = Time.time - debut;
            if (EnCours == Moment.Route)
            {
                Vector3 ici = pickUp.transform.position;
                metres += Vector3.ProjectOnPlane(ici - avant, Vector3.up).magnitude;
                avant = ici;
                vitesseMax = Mathf.Max(vitesseMax, Mathf.Abs(pickUp.Vitesse) * 3.6f);
                if (Loin() > PresDuQuai) return;
                tRoute = t;
                Noter($"route : {Duree(t)} pour {metres:0} m (moyenne {metres / Mathf.Max(1f, t) * 3.6f:0} km/h, pointe {vitesseMax:0} km/h)");
                EnCours = Moment.Recule;
            }
            else if (EnCours == Moment.Recule && quai.Remorque == remorque && !pickUp.EstConduite)
            {
                tRecul = t;
                Noter($"manœuvre, jusqu'à descendre du pick-up : {Duree(t - tRoute)}");
                EnCours = Moment.Decharge;
            }
        }

        void Vendue(Acheteur a, Bovin b, int prix)
        {
            if (EnCours == Moment.Prepare || EnCours == Moment.Fini || !pickUp) return;
            vendues++;
            argent += prix;
            if (vendues > 1) return;
            tPaye = Time.time - debut;
            StartCoroutine(Conclure());
        }

        IEnumerator Conclure()
        {
            yield return null;   // (toutes sont payées dans la même image)
            Resume = $"{(depuisLeRanch ? $"Route {Duree(tRoute)} ({metres:0} m), manœuvre {Duree(tRecul - tRoute)}" : $"Manœuvre {Duree(tRecul)}")}, déchargement et paie {Duree(tPaye - tRecul)}. " +
                     $"En tout {Duree(tPaye)} pour {argent} $ ({vendues} bêtes sur {chargees}).";
            Noter(Resume);
            EnCours = Moment.Fini;
        }
    }
}
