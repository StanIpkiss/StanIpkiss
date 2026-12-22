using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES CONTRATS DANS LA SAUVEGARDE (2026-12-22, Benjamin : « il faut qu'on sauvegarde les contrats, c'est très important ») : pour chaque commerçant
    // (retrouvé par le nom de son objet), son contrat et ses livraisons, la vente à livrer, sa fidélité, son problème (dont la mise), et ses messages.
    // Pas sauvés : une négociation ouverte et pas finie (elle recommence), sa vitrine et la tournée du camion.
    public partial class NegociationCommercant
    {
        [System.Serializable]
        class Sauve
        {
            public string nom;
            public float points;
            public bool devaitLivrer, sousContrat, demandePlus;
            public int contratPasAvant, marchePasAvant;
            // (JsonUtility ne garde pas « null » : un drapeau dit si c'est là)
            public bool aContrat, aVente, aDemande;
            public ContratSigne contrat;
            public Vente vente;
            public int comptees, taureauxComptes;
            public string demandeCle;
            public int demandeNombre, demandePrix;
            public bool demandeEnPlus;
            public bool problemeAccepte, problemeRegle;
            public string probleme;
        }

        [System.Serializable]
        class ToutSauve
        {
            public List<Sauve> commercants = new List<Sauve>();
            public string messages;
        }

        // Null : aucun commerçant qui négocie dans cette scène.
        public static string Sauver()
        {
            var tout = new ToutSauve { messages = MessagesContrat.Sauver() };
            foreach (var c in tous)
            {
                if (!c) continue;
                var s = new Sauve
                {
                    nom = c.name, points = c.Points, devaitLivrer = c.DevaitLivrer, sousContrat = c.AEteSousContrat, demandePlus = c.demandePlus,
                    contratPasAvant = c.contratPasAvant, marchePasAvant = c.marchePasAvant,
                    aContrat = c.Contrat != null, contrat = c.Contrat, aVente = c.ALivrer != null, vente = c.ALivrer,
                    comptees = c.Comptees, taureauxComptes = c.TaureauxComptes,
                };
                if (c.AttendUneReponse)
                {
                    s.aDemande = true;
                    s.demandeCle = c.Demande.cle;
                    s.demandeNombre = c.Demande.nombre;
                    s.demandePrix = c.Demande.prix;
                    s.demandeEnPlus = c.Demande.Plus;
                }
                if (c.Probleme)
                {
                    s.problemeAccepte = c.Probleme.Accepte;
                    s.problemeRegle = c.Probleme.Regle;
                    s.probleme = c.Probleme.SauverLeReste();
                }
                tout.commercants.Add(s);
            }
            return tout.commercants.Count > 0 ? JsonUtility.ToJson(tout) : null;
        }

        // Vide : une partie d'avant (rien ne change). Après l'horloge et les messages du téléphone.
        public static void Restaurer(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var tout = JsonUtility.FromJson<ToutSauve>(json);
            if (tout == null) return;
            MessagesContrat.Restaurer(tout.messages);
            foreach (var s in tout.commercants)
            {
                var c = tous.Find(x => x && x.name == s.nom);
                if (c) c.Reprendre(s);
                else Debug.LogWarning($"Ranch : sauvegarde : le commerçant « {s.nom} » n'est plus dans la scène, son contrat n'est pas repris.");
            }
        }

        void Reprendre(Sauve s)
        {
            OublierLeContrat();
            EnCours = demandes[0] = demandes[1] = demandes[2] = null;
            Points = s.points;
            DevaitLivrer = s.devaitLivrer;
            AEteSousContrat = s.sousContrat;
            demandePlus = s.demandePlus;
            contratPasAvant = s.contratPasAvant;
            marchePasAvant = s.marchePasAvant;
            Contrat = s.aContrat ? s.contrat : null;
            ALivrer = s.aVente ? s.vente : null;
            Comptees = s.aVente ? s.comptees : 0;
            TaureauxComptes = s.aVente ? s.taureauxComptes : 0;
            // (déjà prises par l'abattoir : elles ne sont plus dans l'enclos, on ne les recompte pas)
            if (s.aVente && ALivrer.recue) { Prises = Comptees; TaureauxPris = TaureauxComptes; }
            if (s.aDemande && ALivrer != null)
                Demande = new Changement { cle = s.demandeCle, nombre = s.demandeNombre, prix = s.demandePrix, Plus = s.demandeEnPlus, vente = ALivrer };
            if (Probleme) Probleme.Reprendre(s.problemeAccepte, s.problemeRegle, s.probleme);
            Noter($"sauvegarde relue : {Nom}, {NomsNiveaux[Niveau]}{(Contrat != null ? $", contrat de {Contrat.parSemaine} bêtes par semaine à {Contrat.prix} $ ({Contrat.livraisonsFinies.Count} livraison(s) notée(s))" : "")}"
                + (ALivrer != null ? $", {Comptees}/{ALivrer.offre.nombre} à livrer avant {AvantQuand}" : ""));
        }

        // ───── La semaine d'un contrat, pour l'appli Contrats du téléphone ─────

        public enum EtatJour { Rien, Prevue, Livree, Manquee }

        // Ce que ce commerçant attend ce jour-là (jour absolu du jeu), et combien de bêtes.
        public EtatJour CeJour(int jour, out Negociation.Offre betes)
        {
            betes = default;
            if (Contrat == null) return EtatJour.Rien;
            foreach (var l in Contrat.livraisonsFinies)
                if (l.jour == jour) { betes = new Negociation.Offre { nombre = l.betes, sexes = l.sexes, taureaux = l.taureaux }; return l.faite ? EtatJour.Livree : EtatJour.Manquee; }
            if (ALivrer != null && ALivrer.duContrat && Mathf.FloorToInt(ALivrer.echeance / 24f) == jour)
            {
                betes = ALivrer.offre;
                return EtatJour.Prevue;
            }
            if (jour <= Contrat.dernierJour || jour < Temps.JourActuel) return EtatJour.Rien;
            var jours = JoursDeLivraison[Mathf.Clamp(Contrat.livraisons, 1, 3) - 1];
            int rang = System.Array.IndexOf(jours, (jour - 1) % 7);
            if (rang < 0) return EtatJour.Rien;
            betes = LaLivraison(Contrat.ParSemaine, jours.Length, rang);
            return EtatJour.Prevue;
        }

        // Essai (l'appli Contrats) : fidèle et sous contrat depuis le début de la semaine, les livraisons des jours passés faites.
        public void EssaiSousContrat(int prix, int parSemaine, int livraisons, int taureaux = 0)
        {
            EssaiNiveau(pourPasser.Length);
            Contrat = new ContratSigne { prix = prix, parSemaine = parSemaine, livraisons = livraisons, poidsMin = poidsMin, dernierJour = Temps.JourActuel - 1, avantDemande = 1 };
            if (Commandes && Commandes.ParSexe)
            {
                Contrat.sexes = true;
                Contrat.taureaux = taureaux;
                Contrat.poidsTaureau = Mathf.RoundToInt(poidsTaureauContrat);
                Contrat.plusTaureau = Commandes.PlusParTaureau;
            }
            AEteSousContrat = true;
            var jours = JoursDeLivraison[Mathf.Clamp(livraisons, 1, 3) - 1];
            int lundi = Temps.JourActuel - (Temps.JourActuel - 1) % 7;
            for (int i = 0; i < jours.Length && lundi + jours[i] < Temps.JourActuel; i++)
            {
                var o = LaLivraison(Contrat.ParSemaine, jours.Length, i);
                Contrat.livraisonsFinies.Add(new LivraisonFinie { jour = lundi + jours[i], betes = o.nombre, sexes = o.sexes, taureaux = o.taureaux, paye = o.Total, faite = true });
                Contrat.faites++;
            }
            OuvrirLivraison();
        }
    }
}
