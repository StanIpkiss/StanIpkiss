using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UNE BÊTE FICTIVE (2026-12-16, Benjamin : « tu mets des bêtes fictives » ; Docs/NegociationBoucherie.md) : le corps de la vache de décor, sans
    // besoins, ni âge, ni poids (les vraies : Bovin). Elle flâne dans son enclos, suit quelqu'un en file, va d'un enclos à l'autre par les
    // ouvertures, entre chez le boucher. Sa robe dit à qui elle est : NOIRE = les Hill, BRUNE = le joueur (et le marché).
    //  [E] sur une bête du marché : l'acheter (elle te suit) ; sur une des tiennes : elle te suit ; si elle te suit déjà : elle rentre seule
    //  dans ton enclos. Un veau ne se livre pas.
    public class BeteFictive : MonoBehaviour, IInteractif
    {
        public enum Maitre { Hill, Marche, Joueur, Boucher }

        const float VitesseFlane = 0.8f, VitesseTrajet = 2.2f, VitesseFile = 7.5f, TailleVeau = 0.55f;

        static readonly List<BeteFictive> toutes = new List<BeteFictive>();
        public static IReadOnlyList<BeteFictive> Toutes => toutes;

        public Maitre AQui { get; private set; }
        public bool VientDesHill { get; private set; }
        public bool Veau { get; private set; }
        public EnclosFictif Enclos { get; private set; }
        public FileDeBetes File { get; private set; }
        public bool EntreChezLeBoucher => sortie;

        struct Jambe { public Transform t; public Vector3 haut, ecart; public float sens; }
        readonly List<Jambe> jambes = new List<Jambe>();
        Vector3? but;
        Transform sortie;        // la porte du boucher : arrivée là, elle n'existe plus
        float pause, phase, taille = 1f;

        void Awake()
        {
            foreach (Transform t in transform)
            {
                if (t.name != "Patte" && t.name != "Sabot") continue;
                var p = t.localPosition;
                var haut = new Vector3(p.x, 0.7f, p.z);
                jambes.Add(new Jambe { t = t, haut = haut, ecart = p - haut, sens = p.x * p.z > 0f ? 1f : -1f });
            }
        }

        void OnEnable() => toutes.Add(this);
        void OnDisable() { toutes.Remove(this); if (File) File.Lacher(this); }

        public void Preparer(Maitre maitre, EnclosFictif enclos, bool veau, Material robe, Material tache)
        {
            AQui = maitre;
            VientDesHill = maitre == Maitre.Hill;
            Enclos = enclos;
            Veau = veau;
            taille = veau ? TailleVeau : 1f;
            transform.localScale = Vector3.one * taille;
            phase = Random.value * 10f;
            pause = Random.Range(0f, 4f);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Tache") { if (tache) r.sharedMaterial = tache; }
                else if (r.name != "Sabot" && r.name != "Museau" && robe) r.sharedMaterial = robe;
            }
        }

        public void Grandir() => Veau = false;   // (la taille suit, Update)

        // ───── Les ordres ─────

        public void SuivreFile(FileDeBetes file) { File = file; but = null; }

        // Elle quitte la file et va dans cet enclos, à ce maître.
        public void AllerA(EnclosFictif enclos, Maitre maitre)
        {
            if (File) File.Lacher(this);
            File = null;
            sortie = null;
            AQui = maitre;
            Enclos = enclos;
            but = enclos ? enclos.PointInterieur() : (Vector3?)null;
            pause = 0f;
        }

        // Elle entre chez le boucher (fin de la semaine).
        public void EntrerChezLeBoucher(Transform porte, float dans)
        {
            sortie = porte;
            but = porte.position;
            pause = dans;
        }

        // ───── [E] ─────

        static FileDeBetes FileDe(Mains mains) => FileDeBetes.De(mains.Joueur.transform);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            var n = NegociationBoucherie.Instance;
            peutAgir = false;
            if (!n || !mains || Veau) return null;
            if (AQui == Maitre.Marche) { peutAgir = Argent.Solde >= n.PrixMarche; return "Acheter"; }
            if (AQui != Maitre.Joueur) return null;
            peutAgir = true;
            return File ? "Laisser" : "Emmener";
        }

        public void Interagir(Mains mains)
        {
            var n = NegociationBoucherie.Instance;
            if (!n || !mains || Veau) return;
            if (AQui == Maitre.Marche)
            {
                if (!Argent.Depenser(n.PrixMarche)) return;
                AQui = Maitre.Joueur;
                Enclos = n.EnclosJoueur;
                FileDe(mains).Prendre(this);
                MenuBoucher.JouerSonVente();
                NegociationBoucherie.Noter($"le joueur achète une bête au marché ({n.PrixMarche} $) : il lui reste {Argent.Solde} $");
            }
            else if (AQui == Maitre.Joueur)
            {
                if (File) AllerA(n.EnclosJoueur, Maitre.Joueur);
                else FileDe(mains).Prendre(this);
            }
        }

        // ───── Le mouvement ─────

        void Update()
        {
            float voulue = Veau ? TailleVeau : 1f;
            if (!Mathf.Approximately(taille, voulue))
            {
                taille = Mathf.MoveTowards(taille, voulue, Time.deltaTime * 0.3f);
                transform.localScale = Vector3.one * taille;
            }

            if (File)
            {
                if (File.Place(this, out var place)) Marcher(place, Mathf.Min(VitesseFile, Vector3.Distance(transform.position, place) * 1.8f), 0.15f);
                return;
            }
            if (pause > 0f) { pause -= Time.deltaTime; return; }
            if (but == null)
            {
                if (Enclos) but = PointLibre();
                return;
            }
            bool chezElle = Enclos && Enclos.Contient(transform.position);
            if (!Marcher(but.Value, chezElle && !sortie ? VitesseFlane : VitesseTrajet, 0.4f)) return;
            if (sortie) { Destroy(gameObject); return; }
            but = null;
            pause = Random.Range(2f, 9f);
        }

        // Un point de l'enclos où aucune autre bête n'est ni ne va.
        Vector3 PointLibre()
        {
            Vector3 p = Enclos.PointInterieur();
            for (int essai = 0; essai < 8; essai++)
            {
                bool libre = true;
                foreach (var b in toutes)
                    if (b != this && b.Enclos == Enclos && ((b.transform.position - p).sqrMagnitude < 5f || (b.but is Vector3 v && (v - p).sqrMagnitude < 5f))) { libre = false; break; }
                if (libre) break;
                p = Enclos.PointInterieur();
            }
            return p;
        }

        // Vers où aller maintenant pour finir à « fin » : d'un enclos à dehors (ou l'inverse), toujours par l'ouverture.
        Vector3 Viser(Vector3 fin)
        {
            Vector3 ici = transform.position;
            var dans = EnclosFictif.Contenant(ici);
            var la = EnclosFictif.Contenant(fin);
            if (dans == la) return fin;
            if (dans) return dans.DansLePassage(ici) ? dans.PorteDehors : dans.PorteDedans;
            return la.DansLePassage(ici) ? la.PorteDedans : la.PorteDehors;
        }

        // Vrai : arrivée.
        bool Marcher(Vector3 fin, float vitesse, float tolerance)
        {
            Vector3 ici = transform.position;
            fin.y = ici.y;
            if ((fin - ici).sqrMagnitude < tolerance * tolerance) { Jambes(0f); return true; }
            Vector3 vers = Viser(fin) - ici;
            vers.y = 0f;
            float d = vers.magnitude;
            if (d < 0.001f) return false;
            float pas = Mathf.Min(d, vitesse * Time.deltaTime);
            transform.position = ici + vers / d * pas;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vers / d), 260f * Time.deltaTime);
            phase += pas * 3.2f / Mathf.Max(0.3f, taille);
            Jambes(Mathf.Clamp01(vitesse / 1.5f) * 24f);
            return false;
        }

        void Jambes(float amplitude)
        {
            foreach (var j in jambes)
            {
                var r = Quaternion.Euler(Mathf.Sin(phase) * amplitude * j.sens, 0f, 0f);
                j.t.localPosition = j.haut + r * j.ecart;
                j.t.localRotation = r;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Oublier() => toutes.Clear();
    }
}
