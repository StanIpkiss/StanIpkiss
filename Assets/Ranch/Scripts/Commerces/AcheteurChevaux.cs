using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN ACHETEUR DE CHEVAUX (2026-12-02, Docs/BoucleJouable.md ; Benjamin : « plusieurs acheteurs selon le profil » ; « le prix monte avec
    // ses compétences dressées et son état ») : un pour la COMPÉTITION (saut, arrêt glissé, sprint), un pour le PARTICULIER
    // (désensibilisation, tenir la corde, diriger le troupeau), posés par Benjamin (« Ranch > PNJ > Poser l'acheteur de chevaux … ici »).
    // Sa boutique (l'interface des commerces) montre les chevaux du joueur AMENÉS près de lui (`rayonAcheteurChevaux`), chacun à son prix :
    //   (prixBaseChevalVendu + prixParCompetence × compétences ACQUISES de son profil) × état,
    //   l'état = la moyenne de ses jauges (faim, soif, santé, propreté) et de son pelage brossé, de facteurEtatCheval.x à .y.
    // Refusé : le joueur est dessus (« Descends d'abord »), ou il est en séance. Vendu : sa longe est détachée, il part (détruit).
    public class AcheteurChevaux : MenuMagasin
    {
        public enum Profil { Competition, Particulier }

        [Tooltip("Ce qu'il recherche : les compétences de ce profil font monter son prix.")]
        [SerializeField] Profil profil = Profil.Competition;
        public Profil ProfilRecherche => profil;

        ReglagesRanch R => ReglagesRanch.Charges;

        protected override string Titre => profil == Profil.Competition ? "Chevaux de compétition" : "Chevaux de particulier";

        protected override List<Produit> Produits()
        {
            var liste = new List<Produit>();
            var r = R;
            if (!r) return liste;
            foreach (var c in Cheval.Tous)
            {
                if (!c || c.Sauvage || (c.transform.position - transform.position).sqrMagnitude > r.rayonAcheteurChevaux * r.rayonAcheteurChevaux) continue;
                var cheval = c;
                int competences = Competences(c, profil, out string lesquelles);
                float etat = Etat(c);
                int prix = Prix(competences, etat, r);   // (audit 2026-12-02 : compétences et état calculés une seule fois)
                var education = c.GetComponent<EducationCheval>();
                // (audit 2026-12-02) un cheval sellé est refusé : la selle, enfant de son dos, partait avec lui
                string refus = c.EnSelle ? $"Descends d'abord de {c.name}"
                    : c.EstSelle ? $"Enlève d'abord la selle de {c.name}"
                    : education && (education.EnSeance || education.EnDesensibilisation || education.EnCorde || education.EnTroupeau) ? $"{c.name} est en séance" : null;
                liste.Add(new Produit
                {
                    groupe = "Tes chevaux",
                    nom = c.name,
                    prix = prix,
                    limite = 1,
                    vente = true,
                    refus = refus,
                    details = competences > 0 ? $"{competences} compétence(s) : {lesquelles}" : "Aucune compétence de ce profil",
                    description = $"État : {Mathf.RoundToInt(etat * 100f)} %. Base {r.prixBaseChevalVendu} $ + {competences} × {r.prixParCompetence} $, selon son état.",
                    donner = () => Vendre(cheval),
                });
            }
            // (2026-12-02, 1er essai : « l'interface s'ouvre et se ferme rapidement ») une liste vide refermait la fenêtre aussitôt : une
            // ligne grisée la garde ouverte
            if (liste.Count == 0)
                liste.Add(new Produit
                {
                    groupe = "Tes chevaux",
                    nom = "Aucun cheval",
                    prix = 0,
                    limite = 0,
                    vente = true,
                    refus = "Aucun de tes chevaux n'est ici",
                    description = "",
                    donner = () => { },
                });
            return liste;
        }

        // Ses compétences ACQUISES (à 100 %) de ce profil, et leurs noms.
        public static int Competences(Cheval c, Profil profil, out string lesquelles)
        {
            var noms = new List<string>();
            var e = c ? c.GetComponent<EducationCheval>() : null;
            if (e)
            {
                if (profil == Profil.Competition)
                {
                    foreach (CompetenceCompetition k in System.Enum.GetValues(typeof(CompetenceCompetition)))
                        if (e.Acquise(k)) noms.Add(EducationCheval.Nom(k));
                }
                else
                {
                    if (e.DesensibilisationAcquise) noms.Add("désensibilisation");
                    if (e.CordeAcquise) noms.Add("tenir la corde");
                    if (e.TroupeauAcquis) noms.Add("diriger le troupeau");
                }
            }
            lesquelles = string.Join(", ", noms);
            return noms.Count;
        }

        // Son état, de 0 (négligé) à 1 (parfaitement tenu) : ses jauges (sans l'endurance) et son pelage brossé.
        public static float Etat(Cheval c)
        {
            if (!c) return 0f;
            float somme = 0f;
            int n = 0;
            foreach (var j in c.Jauges())
            {
                if (j == null || j.valeur == null || !j.etat) continue;
                somme += Mathf.Clamp01(j.valeur() / 100f);
                n++;
            }
            float jauges = n > 0 ? somme / n : 1f;
            var pelage = c.GetComponent<Pelage>();
            float brosse = 1f;
            if (pelage)
            {
                float emmele = 0f;
                for (int i = 0; i < Pelage.Zones; i++) emmele += Mathf.Clamp01(pelage.Zone(i));
                brosse = 1f - emmele / Pelage.Zones;
            }
            return Mathf.Clamp01(jauges * 0.8f + brosse * 0.2f);
        }

        public static int Prix(Cheval c, Profil profil, ReglagesRanch r) => Prix(Competences(c, profil, out _), Etat(c), r);

        static int Prix(int competences, float etat, ReglagesRanch r)
        {
            float facteur = Mathf.Lerp(r.facteurEtatCheval.x, r.facteurEtatCheval.y, etat);
            // (2026-12-08, Docs/VentesParPalier.md) × le palier de renommée du joueur
            return Mathf.Max(0, Mathf.RoundToInt(r.PrixAuPalier((r.prixBaseChevalVendu + competences * r.prixParCompetence) * facteur) / 10f) * 10);
        }

        void Vendre(Cheval c)
        {
            if (!c) return;
            if (c.Longe) c.Longe.Detacher();
            Debug.Log($"Ranch : acheteur ({profil}) : « {c.name} » vendu.");
            // (audit 2026-12-02) un cheval de la scène vendu ne revient pas au chargement
            Sauvegarde.NoterChevalVendu(c);
            Destroy(c.gameObject);
        }
    }
}
