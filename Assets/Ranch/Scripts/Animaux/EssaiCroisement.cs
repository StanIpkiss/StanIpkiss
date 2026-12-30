using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // L'ESSAI DES CROISEMENTS (2026-12-30, Docs/Croisement.md) : les bêtes de départ, le lasso, le temps accéléré ([F4]), les boutons de la fenêtre et le journal.
    // La mécanique est ailleurs : BovinRace, EnclosCroisement, MangeoireMelange, Abattoir.
    public class EssaiCroisement : MonoBehaviour
    {
        [HideInInspector] public int version;
        [Tooltip("Les ingrédients, les croisements, les durées : tout se règle là.")]
        [SerializeField] ReglagesCroisement reglages;
        [SerializeField] Paturage paturage;
        [SerializeField] EnclosCroisement enclos;
        [SerializeField] AbattoirCentral abattoir;
        [SerializeField] Bovin modeleVache;
        [SerializeField] Lasso modeleLasso;
        [Tooltip("Les grosses bottes à côté de la mangeoire : foin, luzerne, trèfle.")]
        [SerializeField] SupportFoin[] bottes = new SupportFoin[0];
        [Header("Au départ")]
        [Tooltip("Une vache et un taureau de chacune.")]
        [SerializeField] RaceBovin[] racesAuDepart = new RaceBovin[0];
        [Tooltip("La santé des bêtes de départ.")]
        [SerializeField, Range(1f, 100f)] float santeAuDepart = 90f;
        [Header("Le temps")]
        [Tooltip("La touche pour accélérer (tout le jeu va plus vite, John aussi), et les vitesses qu'elle parcourt.")]
        [SerializeField] Key toucheTemps = Key.F4;
        [SerializeField] float[] vitesses = { 1f, 5f, 10f };
        [Header("Où amener John")]
        [SerializeField] Transform devantPaturage, devantEnclos, devantAbattoir;

        public static EssaiCroisement Instance { get; private set; }
        public ReglagesCroisement Reglages => reglages;
        public EnclosCroisement Enclos => enclos;
        public Key ToucheTemps => toucheTemps;
        public float[] Vitesses => vitesses;
        public float Vitesse { get; private set; } = 1f;
        public string Dernier { get; private set; } = "";

        const string Journal = "Logs/Tests/croisement.txt";
        Temps temps;
        float prochain;
        readonly Dictionary<Bovin, string> lieux = new Dictionary<Bovin, string>();

        void Awake()
        {
            Instance = this;
            Bovin.EvasionsPossibles = false;   // (l'essai ne porte pas sur les évasions)
        }

        void OnEnable()
        {
            EnclosCroisement.Dit += Noter;
            NaissanceVeau.Dit += Noter;
            Acheteur.BeteVendue += NoterVente;
        }

        void OnDisable()
        {
            EnclosCroisement.Dit -= Noter;
            NaissanceVeau.Dit -= Noter;
            Acheteur.BeteVendue -= NoterVente;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Bovin.EvasionsPossibles = true;
            Time.timeScale = 1f;
        }

        IEnumerator Start()
        {
            Noter($"───── le mélange et les croisements, {System.DateTime.Now:dd/MM HH:mm} ─────");
            // il fait toujours jour, et le pâturage ne s'use pas
            temps = FindAnyObjectByType<Temps>();
            if (temps) { temps.Restaurer(temps.Jour, 10f); temps.HeureFigee = true; }
            if (paturage.HerbeLocale) paturage.HerbeLocale.vitesseEssai = 0f;
            BetesDeDepart();
            FaireLePlein();
            yield return null;
            yield return null;
            Aller(devantPaturage);
            var inventaire = FindAnyObjectByType<InventaireJoueur>();
            if (inventaire && !inventaire.Possede(TypeObjet.Lasso)) inventaire.Ajouter(Lasso.Tous.Count > 0 ? Lasso.Tous[0] : Instantiate(modeleLasso));
        }

        // ───── Les boutons ─────

        // Une vache et un taureau de chaque race, adultes. (Il n'y a pas de marché dans cet essai : c'est ce qu'on achèterait.)
        public void BetesDeDepart()
        {
            foreach (var race in racesAuDepart)
                foreach (var sexe in new[] { Bovin.Sexe.Vache, Bovin.Sexe.Taureau }) Creer(race, sexe, paturage);
        }

        // Trois grosses bottes entières, déjà sans leur ficelle.
        public void FaireLePlein()
        {
            foreach (var b in bottes) if (b) b.Restaurer(new SupportFoin.EtatBotte { quantite = b.PoidsBotte }, null);
        }

        // Une vache de la première race et un taureau de la deuxième, déjà dans l'enclos des croisements (sans passer par le lasso).
        public void CoupleDansLEnclos()
        {
            if (enclos.Paturage.Plein) { Noter("bouton : l'enclos est plein"); return; }
            Creer(racesAuDepart[0], Bovin.Sexe.Vache, enclos.Paturage);
            Creer(racesAuDepart[1], Bovin.Sexe.Taureau, enclos.Paturage);
            Noter("bouton : un couple dans l'enclos");
            AllerALEnclos();
        }

        // Une vache prête à mettre bas dans l'enclos, John à côté d'elle. La race du veau : une des croisées de l'essai, au hasard.
        public void UneNaissance() => StartCoroutine(PreparerUneNaissance());

        IEnumerator PreparerUneNaissance()
        {
            if (Vitesse > 1f) ChangerVitesse(1f);
            Bovin vache = null;
            foreach (var b in Bovin.Toutes)
                if (b && b.Race && b.SexeBete == Bovin.Sexe.Vache && b.EstAdulte && b.Libre && b.Paturage == enclos.Paturage && (!vache || b.EnTravail)) vache = b;
            if (!vache)
            {
                if (enclos.Paturage.Plein) { Noter("bouton : l'enclos est plein"); yield break; }
                vache = Creer(racesAuDepart[0], Bovin.Sexe.Vache, enclos.Paturage);
                for (int i = 0; i < 3; i++) yield return null;   // (son départ est fait)
            }
            if (!vache.EnTravail)
            {
                var veaux = new List<RaceBovin>();
                foreach (var c in reglages.croisements)
                    if (System.Array.IndexOf(racesAuDepart, c.a) >= 0 && System.Array.IndexOf(racesAuDepart, c.b) >= 0 && c.veau) veaux.Add(c.veau);
                if (vache.MinutesAvantNaissance <= 0f) vache.Feconder(veaux.Count > 0 ? veaux[Random.Range(0, veaux.Count)] : vache.Race);
                vache.RendrePleine(0.01f);
            }
            Noter($"bouton : {vache.Nom} va mettre bas");
            for (float t = 0f; t < 35f && vache && !vache.EnPlacePourMettreBas; t += Time.deltaTime) yield return null;
            if (!vache || !vache.EnPlacePourMettreBas) { Noter("bouton : elle n'a pas trouvé sa place"); yield break; }
            var elle = vache.transform;
            Vector3 cote = elle.right;
            Aller(elle.position + cote * 1.9f - elle.forward * 1.2f, -cote + elle.forward * 0.4f);
        }

        Bovin Creer(RaceBovin race, Bovin.Sexe sexe, Paturage ou)
        {
            var modele = modeleVache.ModelePour(sexe);
            if (!modele) modele = modeleVache;
            var sauvee = new BeteSauvee
            {
                numero = Paturage.AttribuerNumero(), sexe = (int)sexe, paturage = ou.name, position = ou.PointAleatoire(), rotationY = Random.Range(0f, 360f),
                soif = Random.Range(70f, 95f), faim = Random.Range(70f, 95f), sante = santeAuDepart, ageMinutes = reglages.minutesCroissance + 1f,
                poids = race.poidsAdulte * (sexe == Bovin.Sexe.Taureau ? reglages.facteurTaureau : 1f), cumulJauges = 70f * 100000f, minutesSuivies = 100000f,
            };
            var bete = Instantiate(modele, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
            bete.PreparerRestauration(sauvee, ou);
            bete.PreparerRace(race);
            return bete;
        }

        public void AllerAuPaturage() => Aller(devantPaturage);
        public void AllerALEnclos() => Aller(devantEnclos);
        public void AllerALAbattoir() => Aller(devantAbattoir);
        static void Aller(Transform ou) { if (ou) Aller(ou.position, ou.forward); }
        static void Aller(Vector3 ou, Vector3 regard) => EssaiNegociation.PlacerJohn(ou + Vector3.up * 0.05f, regard);

        public void ChangerVitesse(float v)
        {
            Vitesse = v;
            Time.timeScale = v;
            Noter($"temps ×{v:0.#}");
        }

        void VitesseSuivante()
        {
            if (vitesses.Length == 0) return;
            int i = System.Array.FindIndex(vitesses, v => Mathf.Approximately(v, Vitesse));
            ChangerVitesse(vitesses[(i + 1) % vitesses.Length]);
        }

        // ───── Ce qui se passe ─────

        void Update()
        {
            var clavier = Keyboard.current;
            if (clavier != null && toucheTemps != Key.None && clavier[toucheTemps].wasPressedThisFrame) VitesseSuivante();
            // (en accéléré, on ne pourrait pas tirer le veau)
            if (NaissanceVeau.EnTrain && Vitesse > 1f) ChangerVitesse(1f);
            // (un menu qui met le jeu en pause le remet à ×1 en se fermant)
            if (Time.timeScale > 0f && !Mathf.Approximately(Time.timeScale, Vitesse)) Time.timeScale = Vitesse;
            foreach (var p in new[] { paturage, enclos.Paturage })
            {
                p.RestaurerHerbe(p.HerbeMax);
                if (p.Abreuvoir && p.Abreuvoir.Eau < p.Abreuvoir.Capacite * 0.5f) p.Abreuvoir.Restaurer(p.Abreuvoir.Capacite);
            }
            Suivre();
            if (Time.unscaledTime < prochain) return;
            prochain = Time.unscaledTime + 20f;
            foreach (var b in Bovin.Toutes) if (b && b.Race) Ecrire("   " + EnClair(b));
        }

        // Ce qui change : une bête qui change d'enclos.
        void Suivre()
        {
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.Race || b.Nom == null) continue;
                string ou = Ou(b);
                if (lieux.TryGetValue(b, out var la) && la != ou) Noter($"{Qui(b)} : {la} → {ou}");
                lieux[b] = ou;
            }
        }

        public string Ou(Bovin b)
        {
            if (b.AvecLeJoueur) return b.Transportee ? "transportée" : b.VaDansEnclos ? "va dans l'enclos de l'abattoir" : "avec John";
            if (abattoir && abattoir.Enclos && abattoir.Enclos.Contient(b.transform.position)) return "à l'abattoir";
            var ici = Paturage.Contenant(b.transform.position);
            return ici ? ici.NomAffiche : "dehors";
        }

        public static string Qui(Bovin b) => $"{b.Nom} ({(b.EstAdulte ? b.SexeBete == Bovin.Sexe.Vache ? "vache" : "taureau" : "veau")} {b.Race.nom})";

        public string EnClair(Bovin b)
        {
            string s = $"{Qui(b)} : {b.Poids:0} kg, {b.EtatPourCroiser(out _).ToLower()}, santé {b.Sante:0}, {Ou(b)}";
            if (b.AuFoin) s += ", mange à la mangeoire";
            if (b.EnTravail) s += b.Naissance ? $", MET BAS : {b.Naissance.EnClair}" : b.EnPlacePourMettreBas ? ", va mettre bas : s'agite, se couche" : ", va mettre bas, cherche sa place";
            else if (b.MinutesAvantNaissance > 0f) s += $", PLEINE, naissance dans {b.MinutesAvantNaissance * 60f:0} s";
            if (!b.EstAdulte) s += $", adulte dans {b.MinutesAvantAdulte * 60f:0} s";
            return s;
        }

        void NoterVente(Acheteur a, Bovin b, int prix) { if (b && b.Race) Noter($"VENDUE : {Qui(b)}, {b.Poids:0} kg × {b.PrixKgAbattoir:0.##} $ = {prix} $"); }

        void Noter(string ligne)
        {
            Dernier = ligne;
            Debug.Log("Ranch, croisement : " + ligne);
            Ecrire(ligne);
        }

        static void Ecrire(string ligne)
        {
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                File.AppendAllText(Journal, $"[{Time.time:0}s] {ligne}\n");
            }
            catch (IOException) { }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => Instance = null;
    }
}
