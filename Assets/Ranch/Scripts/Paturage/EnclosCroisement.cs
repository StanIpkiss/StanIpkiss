using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // L'ENCLOS DES CROISEMENTS (prototype du 2026-12-30, Docs/Croisement.md) : le joueur y mène un taureau et une vache, met deux nourritures dans la mangeoire et les
    // mélange à la fourche (MangeoireMelange) : elles viennent manger, et la vache est pleine. La race du veau : ses parents et les deux nourritures.
    public class EnclosCroisement : MonoBehaviour
    {
        [SerializeField] Paturage paturage;
        [SerializeField] Barriere barriere;
        [SerializeField] MangeoireMelange mangeoire;
        [SerializeField] ReglagesCroisement reglages;

        // Ce qui vient de se passer, en clair (la fenêtre d'essai et son journal).
        public static event System.Action<string> Dit;
        public string Etat { get; private set; } = "attend un taureau et une vache";
        public Paturage Paturage => paturage;
        public Barriere Barriere => barriere;
        public MangeoireMelange Mangeoire => mangeoire;
        public ReglagesCroisement Reglages => reglages;

        bool mangeaient;
        float verifierA = -1f;

        void OnEnable()
        {
            Bovin.TravailCommence += AnnoncerLeTravail;
            NaissanceVeau.Decouverte += Decouvrir;
            Bovin.VeauDeRaceNe += AnnoncerLaNaissance;
        }

        void OnDisable()
        {
            Bovin.TravailCommence -= AnnoncerLeTravail;
            NaissanceVeau.Decouverte -= Decouvrir;
            Bovin.VeauDeRaceNe -= AnnoncerLaNaissance;
        }

        void Update()
        {
            bool mangent = mangeoire.Pleine;
            if (mangeaient && !mangent) verifierA = Time.time + reglages.delaiApresRepas;
            mangeaient = mangent;
            if (verifierA < 0f || Time.time < verifierA) return;
            verifierA = -1f;
            Verifier();
        }

        // ───── Qui est là ─────

        readonly List<Bovin> vaches = new List<Bovin>(), taureaux = new List<Bovin>();
        int imageCouple = -1;
        Bovin vacheDuCouple, taureauDuCouple;

        // Le couple de l'enclos (faux : il en manque une ; celle qui est là est quand même rendue). Plus de deux bêtes, un veau par exemple : celles qui conviennent d'abord.
        public bool Couple(out Bovin vache, out Bovin taureau)
        {
            if (imageCouple != Time.frameCount)
            {
                imageCouple = Time.frameCount;
                vaches.Clear();
                taureaux.Clear();
                foreach (var b in Bovin.Toutes)
                    if (b && b.Race && !b.Transportee && paturage.Contient(b.transform.position)) (b.SexeBete == Bovin.Sexe.Vache ? vaches : taureaux).Add(b);
                vacheDuCouple = Choisir(vaches);
                taureauDuCouple = Choisir(taureaux);
            }
            vache = vacheDuCouple;
            taureau = taureauDuCouple;
            return vache && taureau;
        }

        // Le couple, si rien ne l'empêche de se croiser et qu'il est lâché dans l'enclos : il peut manger.
        public bool CouplePret(out Bovin vache, out Bovin taureau) => Couple(out vache, out taureau) && Pret(vache) && Pret(taureau);
        bool Pret(Bovin b) => !b.AvecLeJoueur && b.Paturage == paturage && b.RefusCroisement() == null;

        static Bovin Choisir(List<Bovin> betes)
        {
            foreach (var b in betes) if (b.RefusCroisement() == null) return b;
            foreach (var b in betes) if (b.EstAdulte) return b;
            return betes.Count > 0 ? betes[0] : null;
        }

        // ───── Elles ont fini de manger ─────

        void Verifier()
        {
            Couple(out var vache, out var taureau);
            var veau = mangeoire.CeQuiVaNaitre(vache, taureau);
            if (veau && vache.RefusCroisement() == null && taureau.RefusCroisement() == null) { Reussir(vache, taureau, veau); return; }
            Noter("elles ont mangé, mais le couple n'est plus là");
            mangeoire.Oublier();
        }

        public void Reussir(Bovin vache, Bovin taureau, RaceBovin veau)
        {
            Noter($"croisement réussi : {vache.Nom} ({vache.Race.nom}) et {taureau.Nom} ({taureau.Race.nom}), le veau sera {veau.nom}");
            mangeoire.Attendre(vache);
            vache.Feconder(veau);
            Annoncer("La vache est pleine.");
        }

        void AnnoncerLeTravail(Bovin mere)
        {
            Noter($"{mere.Nom} ({mere.Race.nom}) va mettre bas, elle attend John");
            Annoncer("La vache va mettre bas.");
        }

        // Le veau est sec : on voit sa race.
        void Decouvrir(Bovin mere, RaceBovin race, Vector3 ou)
        {
            Noter($"le veau de {mere.Nom} est sec : {race.nom}");
            mangeoire.Decouvrir(race, ou);
        }

        void AnnoncerLaNaissance(Bovin mere, Bovin veau)
        {
            Noter($"naissance : {mere.Nom} ({mere.Race.nom}) a eu un veau {veau.Race.nom} ({(veau.SexeBete == Bovin.Sexe.Vache ? "femelle" : "mâle")})");
            mangeoire.Naissance(mere);
        }

        void Annoncer(string message)
        {
            var inventaire = FindAnyObjectByType<InventaireJoueur>();
            if (inventaire) inventaire.Annoncer(message, reglages.dureeMessage);
        }

        public void Noter(string quoi)
        {
            Etat = quoi;
            Dit?.Invoke(quoi);
        }
    }
}
