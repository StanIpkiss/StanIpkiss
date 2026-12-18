using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DE LA VENTE DES BÊTES (scène Assets/Ranch/Scenes/Essais/VenteBetes.unity, 2026-12-07, Benjamin : « une scène séparée ; on
    // travaille les bêtes pour qu'on puisse les prendre pour les livrer, puis comment on les livre »). La chaîne telle qu'elle est dans le
    // jeu : ton pâturage, tes bêtes, ton pick-up et la remorque, le boucher et l'abattoir en ville avec leur enclos de vente.
    // Au départ, les bêtes du pâturage sont réglées d'après les paliers du boucher (une « Excellent », une « Supérieur », une pas prête, en
    // taureau et en vache), comme une bête rechargée d'une sauvegarde.
    // État dans l'inspecteur (EssaiVenteBetesEditeur) ; journal Logs/Tests/vente_betes.txt : chaque changement (où est chaque bête, son âge,
    // son palier chez le boucher), chaque vente (à qui, combien), et une mesure toutes les 5 s.
    public class EssaiVenteBetes : MonoBehaviour
    {
        public enum Preparation { Excellent, Superieur, PasPrete }

        [System.Serializable]
        public class BeteDEssai
        {
            public string nom = "Taureau";
            public Bovin.Sexe sexe = Bovin.Sexe.Taureau;
            public Preparation preparation = Preparation.Excellent;
        }

        [SerializeField] Paturage paturage;
        [SerializeField] Bovin modeleVache, modeleTaureau;
        [SerializeField] Boucher boucher;
        [SerializeField] Abattoir abattoir;
        [SerializeField] List<BeteDEssai> betes = new List<BeteDEssai>();
        [Tooltip("L'argent de John au début de l'essai.")]
        [SerializeField, Min(0)] int argentDepart = 500;
        [Tooltip("L'heure au début de l'essai (les acheteurs ont leurs horaires).")]
        [SerializeField, Range(0f, 24f)] float heure = 9f;

        const string Journal = "Logs/Tests/vente_betes.txt";
        readonly List<Bovin> creees = new List<Bovin>();
        readonly Dictionary<Bovin, string> etats = new Dictionary<Bovin, string>();
        Temps temps;
        float prochaineMesure;
        int ventes, gagne;

        public IReadOnlyList<Bovin> Betes => creees;
        public Boucher LeBoucher => boucher;
        public int Ventes => ventes;
        public int Gagne => gagne;

        void Start()
        {
            temps = FindAnyObjectByType<Temps>();
            if (temps) temps.Restaurer(temps.Jour, heure);
            Argent.Restaurer(argentDepart);
            Directory.CreateDirectory(Path.GetDirectoryName(Journal));
            File.WriteAllText(Journal, $"Essai de la vente des bêtes — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            Acheteur.BeteVendue += Vendue;
            CreerBetes();
        }

        void OnDestroy() => Acheteur.BeteVendue -= Vendue;

        // Une bête par ligne, dans le pâturage, réglée comme une bête rechargée (PreparerRestauration, avant son Start).
        void CreerBetes()
        {
            var paliers = boucher ? boucher.LesPaliers : new Boucher.Palier[0];
            var r = boucher ? boucher.Reglages : null;
            if (paliers.Length == 0 || !r || !paturage) { Noter("PAS DE BÊTES : il manque le boucher, ses paliers, les réglages ou le pâturage."); return; }
            var haut = paliers[paliers.Length - 1];
            var bas = paliers[0];
            for (int i = 0; i < betes.Count; i++)
            {
                var d = betes[i];
                var modele = d.sexe == Bovin.Sexe.Vache ? modeleVache : modeleTaureau;
                if (!modele) continue;
                // l'âge : au DÉBUT de la fenêtre du palier (elle ne dure que quelques minutes de jeu : la bête a le temps d'être livrée)
                float sante, poids, mois, qualite;
                switch (d.preparation)
                {
                    case Preparation.Excellent:
                        (sante, poids, mois, qualite) = (Mathf.Min(100f, haut.santeMin + 5f), haut.poidsMin + 30f, haut.ageMois.x + 0.2f, r.qualiteElevageExcellent + 4f);
                        break;
                    case Preparation.Superieur:
                        (sante, poids, mois, qualite) = (Mathf.Min(100f, bas.santeMin + 4f), bas.poidsMin + 20f, bas.ageMois.x + 0.2f, (r.qualiteElevageBon + r.qualiteElevageExcellent) / 2f);
                        break;
                    default:
                        (sante, poids, mois, qualite) = (Mathf.Min(100f, bas.santeMin + 4f), Mathf.Max(150f, bas.poidsMin - 150f), Mathf.Max(6f, bas.ageMois.x - 6f), r.qualiteElevageBon + 2f);
                        break;
                }
                var sauvee = new BeteSauvee
                {
                    numero = Paturage.AttribuerNumero(), sexe = (int)d.sexe, paturage = paturage.name,
                    position = paturage.PointAleatoire(), rotationY = Random.Range(0f, 360f),
                    soif = 90f, faim = 90f, sante = sante, poids = poids, ageMinutes = mois * r.secondesParMois / 60f,
                    // la qualité d'élevage (moyenne des jauges sur sa vie) : une longue vie déjà suivie, elle ne glisse pas pendant l'essai
                    cumulJauges = qualite * 100000f, minutesSuivies = 100000f,
                };
                var bete = Instantiate(modele, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                bete.PreparerRestauration(sauvee, paturage);
                bete.name = $"{d.nom} ({NomPreparation(d.preparation)})";   // (son nom en jeu, Gaston…, vient de son numéro, dans son Start)
                creees.Add(bete);
            }
            Noter($"{creees.Count} bêtes dans le pâturage. Paliers du boucher : {Paliers(paliers)} ; 1 mois = {r.secondesParMois:0} s.");
        }

        static string NomPreparation(Preparation p) => p == Preparation.Excellent ? "prête, Excellent" : p == Preparation.Superieur ? "prête, Supérieur" : "pas prête";

        static string Paliers(Boucher.Palier[] paliers)
        {
            var sb = new StringBuilder();
            foreach (var p in paliers)
                sb.Append($"{p.nom} (santé > {p.santeMin:0}, poids > {p.poidsMin:0} kg, {p.ageMois.x:0}-{p.ageMois.y:0} mois, qualité {p.qualiteMin}, ×{p.multiplicateur:0.##}) ");
            return sb.ToString().TrimEnd();
        }

        void Vendue(Acheteur acheteur, Bovin bete, int prix)
        {
            ventes++;
            gagne += prix;
            Noter($"VENTE : {(bete ? bete.name : "?")} à {(acheteur ? acheteur.NomAffiche : "?")} pour {prix} $ ({Decrire(bete)}).");
            if (bete) etats.Remove(bete);
        }

        float prochainEcart;

        void Update()
        {
            // la bête au licol : l'écart entre John et le bout de son corps, chaque seconde (Benjamin : « elle reste collée à moi »)
            if (Time.time >= prochainEcart && Joueur.Actuel)
            {
                prochainEcart = Time.time + 1f;
                foreach (var b in creees)
                    if (b && b.DansLeCheminDuVan && b.transform.parent)
                    {
                        // (2026-12-07, le van) dans le repère du van : où elle est, sa hauteur, sa pente, et la longueur de son modèle
                        var l = b.transform.localPosition;
                        float pente = Mathf.DeltaAngle(0f, b.transform.localEulerAngles.x);
                        Noter($"(van) {b.name} : {b.EtapeDuVan} ; x {l.x:0.00} z {l.z:0.00} hauteur {l.y:0.00} m, penchée {-pente:0} ° " +
                              $"(modèle {b.BoutAvantMetres:0.00} m devant + {b.BoutArriereMetres:0.00} m derrière)");
                    }
                    else if (b && b.AvecLeJoueur && !b.Transportee && !b.DansLeCheminDuVan)
                    {
                        Vector3 centre = b.transform.position - Joueur.Actuel.transform.position;
                        centre.y = 0f;
                        Noter($"(suit John) {b.name} : {b.EcartAuCorps(Joueur.Actuel.transform.position):0.00} m entre John et son corps ({centre.magnitude:0.00} m entre les centres)");
                    }
            }
            // chaque changement de place ou de palier, tout de suite ; une mesure complète toutes les 5 s
            foreach (var b in creees)
            {
                if (!b) continue;
                string e = Ou(b) + " ; " + PalierBoucher(b);
                if (etats.TryGetValue(b, out var avant) && avant == e) continue;
                etats[b] = e;
                Noter($"{b.name} « {b.Nom} » : {e} ({Decrire(b)})");
            }
            if (Time.time < prochaineMesure) return;
            prochaineMesure = Time.time + 5f;
            Noter($"(mesure) {Etat()}");
        }

        // Où est la bête : pâturage, au licol, dans la remorque, dans un enclos de vente, ailleurs.
        public static string Ou(Bovin b)
        {
            if (!b) return "vendue";
            if (b.EtapeDuVan != null) return b.EtapeDuVan;
            if (b.Transportee) return "dans le van";
            if (b.VaDansEnclos) return "va seule dans l'enclos";
            if (b.AvecLeJoueur) return "suit John";
            if (EnclosVente.Contenant(b.transform.position)) return "dans l'enclos de vente";
            if (b.Paturage && b.Paturage.Contient(b.transform.position)) return "au pâturage";
            if (b.Echappee) return "échappée";
            return $"dehors ({b.transform.position.x:0},{b.transform.position.z:0})";
        }

        // Le plus haut palier du boucher qu'elle atteint maintenant (ou ce qui manque au premier).
        public string PalierBoucher(Bovin b)
        {
            if (!b || !boucher) return "";
            var paliers = boucher.LesPaliers;
            for (int i = paliers.Length - 1; i >= 0; i--)
                if (boucher.PalierAtteint(b, paliers[i])) return $"boucher : {paliers[i].nom}";
            return "boucher : refusée";
        }

        public string Decrire(Bovin b) =>
            !b ? "" : $"{b.AgeMois:0.0} mois, {b.Poids:0} kg, santé {b.Sante:0}, qualité {b.Qualite:0}";

        // Tout en une ligne : chaque bête, l'argent, les ventes.
        public string Etat()
        {
            var sb = new StringBuilder();
            sb.Append($"argent {Argent.Solde} $ ; ventes {ventes} ({gagne} $)");
            foreach (var b in creees)
                if (b) sb.Append($" | {b.name} : {Ou(b)}, {PalierBoucher(b)}, {Decrire(b)}");
            return sb.ToString();
        }

        void Noter(string quoi)
        {
            string heureJeu = temps ? $" {temps.Heure:00.0} h" : "";
            string ligne = $"[{Time.timeSinceLevelLoad:0.0} s{heureJeu}] {quoi}";
            if (!quoi.StartsWith("(")) Debug.Log("Ranch : vente des bêtes : " + ligne, this);
            try { File.AppendAllText(Journal, ligne + "\n"); } catch (System.Exception) { }
        }
    }
}
