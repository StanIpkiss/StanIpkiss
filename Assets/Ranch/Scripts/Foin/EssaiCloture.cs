using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI DU PÂTURAGE À LA CLÔTURE (2026-12-22, Docs/Foin.md) : 8 bêtes qui ont faim, plus d'herbe, une grosse botte sur son support
    // dehors, la fourche, un râtelier et un abreuvoir pris dans la clôture. Ici : l'état de départ, les boutons et le journal. La mécanique : SupportFoin, Fourche.
    public class EssaiCloture : MonoBehaviour
    {
        [HideInInspector] public int version;
        [SerializeField] Paturage paturage;
        [SerializeField] Abreuvoir abreuvoir;
        [SerializeField] Bovin modeleVache;
        [SerializeField] SupportFoin support;
        [Tooltip("Où John arrive.")]
        [SerializeField] Vector3 depart;
        [Tooltip("Devant le PC de la maison, et vers où il regarde.")]
        [SerializeField] Vector3 departPC, regardPC = Vector3.back;
        [Tooltip("La propriété : son stock reçoit les pâturages à poser.")]
        [SerializeField] ZoneRanch zone;
        [SerializeField, Min(1)] int nombreBetes = 8;
        [Tooltip("La faim des bêtes au départ (elles vont manger sous 60).")]
        [SerializeField] Vector2 faimAuDepart = new Vector2(20f, 65f);

        public static EssaiCloture Instance { get; private set; }
        public Ratelier Ratelier => paturage.Ratelier;
        public Abreuvoir Abreuvoir => abreuvoir;
        public SupportFoin Support => support;
        public float Vitesse { get; private set; } = 1f;

        const string Journal = "Logs/Tests/cloture.txt";
        readonly List<Bovin> betes = new List<Bovin>();
        readonly HashSet<Bovin> auRepas = new HashSet<Bovin>();
        bool ficeleeAvant;
        float prochain, priseA, reste, eauAvant, botteAvant, foinAvant;
        int prises, donnees, repas, refaites;
        Mains mains;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        void Start()
        {
            Noter($"───── la clôture, {System.DateTime.Now:dd/MM HH:mm} ─────");
            for (int i = 0; i < nombreBetes; i++)
            {
                var sauvee = new BeteSauvee
                {
                    numero = Paturage.AttribuerNumero(), sexe = (int)Bovin.Sexe.Vache, paturage = paturage.name,
                    position = paturage.PointAleatoire(), rotationY = Random.Range(0f, 360f), soif = Random.Range(50f, 95f), faim = Faim(i), sante = 90f,
                    ageMinutes = modeleVache.MinutesCroissance + 10f, poids = modeleVache.PoidsDepart * Random.Range(0.95f, 1.1f),
                    cumulJauges = 70f * 100000f, minutesSuivies = 100000f,
                };
                var bete = Instantiate(modeleVache, sauvee.position, Quaternion.Euler(0f, sauvee.rotationY, 0f));
                bete.PreparerRestauration(sauvee, paturage);
                betes.Add(bete);
            }
            botteAvant = support.Quantite;
            eauAvant = abreuvoir.Eau;
            RemplirLeStock();
            StartCoroutine(Arriver());
        }

        // John devant le PC, une fois le joueur prêt.
        System.Collections.IEnumerator Arriver()
        {
            yield return null;
            yield return null;
            AllerAuPC();
        }

        float Faim(int i) => Mathf.Lerp(faimAuDepart.x, faimAuDepart.y, nombreBetes < 2 ? 0f : i / (nombreBetes - 1f));

        public void Aller() => EssaiNegociation.PlacerJohn(depart, Vector3.forward);
        public void AllerAuPC() => EssaiNegociation.PlacerJohn(departPC, regardPC);

        // ───── Les boutons ─────

        // Un pâturage de chaque taille à poser.
        public void RemplirLeStock() { for (int niveau = 1; niveau <= 4; niveau++) if (!Contient(zone.TerrainsEnAttente, niveau)) zone.RecevoirTerrain(niveau); }
        static bool Contient(IReadOnlyList<int> liste, int n) { foreach (int i in liste) if (i == n) return true; return false; }
        public int AuStock => zone.TerrainsEnAttente.Count;

        public void NouvelleBotte() { support.PoserBotte(); botteAvant = support.Quantite; }
        public void ViderRatelier() => Ratelier.Retirer(1000f);
        public void ViderAbreuvoir() => abreuvoir.Restaurer(0f);
        public void DonnerFaim() { foreach (var b in betes) if (b) b.EssaiFaim(Random.Range(20f, 45f)); }

        public void ChangerVitesse(float v)
        {
            Vitesse = v;
            Time.timeScale = v;
            Noter($"vitesse ×{v:0}");
        }

        // ───── Ce qui se passe ─────

        public int AuFoin { get { int n = 0; foreach (var b in betes) if (b && b.AuFoin) n++; return n; } }
        public int VersLeFoin { get { int n = 0; foreach (var b in betes) if (b && b.VersLeFoin) n++; return n; } }
        public int ALEau { get { int n = 0; foreach (var b in betes) if (b && b.ALEau) n++; return n; } }
        public int Dehors { get { int n = 0; foreach (var b in betes) if (b && !paturage.Contient(b.transform.position)) n++; return n; } }
        public Fourche Fourche => mains && mains.Inventaire ? mains.Inventaire.EnMain as Fourche : null;

        public string Etat()
        {
            float faim = 0f, soif = 0f;
            foreach (var b in betes) if (b) { faim += b.Faim; soif += b.Soif; }
            int n = Mathf.Max(1, betes.Count);
            return $"râtelier {Ratelier.Contenu.quantite:0.0} / {Ratelier.CapacitePlace:0} kg · {AuFoin} au foin, {VersLeFoin} y vont, {repas} repas · abreuvoir {abreuvoir.Eau:0} / {abreuvoir.Capacite:0} L, {ALEau} à l'eau · " +
                   $"faim {faim / n:0}, soif {soif / n:0} · botte {support.Quantite:0} / {support.PoidsBotte:0} kg, {prises} fourchées prises, {donnees} données · {Dehors} bêtes hors du pâturage";
        }

        void Update()
        {
            if (!mains) mains = FindAnyObjectByType<Mains>();
            paturage.RestaurerHerbe(0f);   // jamais d'herbe ici : sinon elles la mangent d'abord (à son premier essai, aucune n'est allée au foin)
            if (PaturageCloture.Refaites != refaites)
            {
                refaites = PaturageCloture.Refaites;
                Noter("CLÔTURES : " + PaturageCloture.Resume());
                foreach (var p in PaturageCloture.Tous) Noter($"   {p.name} : {(p.Support ? $"botte {p.Support.Quantite:0}{(p.Support.Ficelee ? ", ficelée" : "")}" : "PAS DE SUPPORT")}, fourche {(p.FourcheRangee ? "rangée" : "pas là")}");
            }
            if (ficeleeAvant && !support.Ficelee) Noter("ficelle détachée");
            ficeleeAvant = support.Ficelee;
            if (support.Quantite < botteAvant - 0.1f)
            {
                prises++;
                priseA = Time.unscaledTime;
                Noter($"fourchée prise ({botteAvant - support.Quantite:0} kg) ; botte {support.Quantite:0} / {support.PoidsBotte:0}");
            }
            else if (support.Quantite > botteAvant + 0.1f) Noter($"foin REMIS dans la botte (+{support.Quantite - botteAvant:0} kg) ; botte {support.Quantite:0} / {support.PoidsBotte:0}");
            botteAvant = support.Quantite;
            if (Ratelier.Contenu.quantite > foinAvant + 1f)
            {
                donnees++;
                Noter($"FOURCHÉE DONNÉE (+{Ratelier.Contenu.quantite - foinAvant:0} kg), {Time.unscaledTime - priseA:0.0} s après l'avoir prise ; râtelier {Ratelier.Contenu.quantite:0} / {Ratelier.CapacitePlace:0}");
            }
            foinAvant = Ratelier.Contenu.quantite;
            foreach (var b in betes)
            {
                if (!b) continue;
                if (!b.AuFoin) auRepas.Remove(b);
                else if (auRepas.Add(b)) { repas++; Noter($"une vache commence à manger (faim {b.Faim:0}), {AuFoin} au râtelier"); }
            }
            // (l'eau versée par John : elle ne monte que comme ça)
            if (abreuvoir.Eau > eauAvant) reste += abreuvoir.Eau - eauAvant;
            else if (reste > 1f && mains && !mains.MiniJeuEnCours) { Noter($"{reste:0} L versés dans l'abreuvoir"); reste = 0f; }
            eauAvant = abreuvoir.Eau;
            if (Time.unscaledTime < prochain) return;
            prochain = Time.unscaledTime + 15f;
            Noter(Etat());
        }

        static void Noter(string ligne)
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
