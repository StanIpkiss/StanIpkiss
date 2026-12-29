using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN MORCEAU DE FORÊT DU RANCH (essai du 2026-12-29, Benjamin : « plus on enlève d'arbres, plus on a d'espace ») : un carré du ranch, couvert de sapins. Les hommes
    // l'ouvrent arbre par arbre ; son sol passe de la forêt à la prairie ; le dernier arbre tombé, on peut y construire.
    public class MorceauForet : TravailRanch
    {
        [Tooltip("Son nom, avec l'article : « la forêt du nord ».")]
        [SerializeField] string nom = "la forêt";
        [SerializeField] Vector2 taille = new Vector2(20f, 20f);
        [Tooltip("Son sol de forêt, qui s'efface à mesure que les arbres tombent.")]
        [SerializeField] Renderer sol;
        [SerializeField] Color couleurForet = new Color(0.3f, 0.3f, 0.17f), couleurOuverte = new Color(0.5f, 0.55f, 0.3f);
        [Tooltip("À cette distance du tronc (m), un homme abat l'arbre.")]
        [SerializeField, Min(0.5f)] float distanceCoupe = 1.15f;

        ArbreRanch[] arbres = System.Array.Empty<ArbreRanch>();
        readonly Dictionary<Employe, ArbreRanch> places = new Dictionary<Employe, ArbreRanch>();
        int debout;
        MaterialPropertyBlock teinte;
        static readonly int CouleurBase = Shader.PropertyToID("_BaseColor");

        public override string Nom => nom;
        public Vector2 Taille => taille;
        public IReadOnlyList<ArbreRanch> Arbres => arbres;
        public int Restants => debout;
        public bool Ouvert => debout == 0;
        public override bool Fini => Ouvert;
        public override float Avancement => arbres.Length == 0 ? 1f : 1f - debout / (float)arbres.Length;
        public override string Detail => debout == 1 ? "1 arbre à couper" : $"{debout} arbres à couper";
        public override GenreOutil Outil => GenreOutil.Hache;
        public override string CeQuIlFait => "abat un arbre";
        public override EmpriseOrientee Emprise => new EmpriseOrientee(new Vector2(transform.position.x, transform.position.z), taille / 2f, transform.eulerAngles.y);
        public override Vector3 PointVisages => transform.position + Vector3.up * 6f;

        void Awake()
        {
            arbres = GetComponentsInChildren<ArbreRanch>(true);
            debout = arbres.Length;
            Teinter();
        }

        public bool Contient(Vector2 point) => Emprise.Contient(point);

        // L'arbre debout le plus près de lui, que personne n'abat ; il se tient du côté d'où il vient, s'il y a la place.
        public override bool Place(Employe homme, out Vector3 pied, out Vector3 vise)
        {
            pied = vise = homme.transform.position;
            Quitter(homme);
            ArbreRanch choisi = null;
            float plusPres = float.MaxValue;
            foreach (var a in arbres)
            {
                if (!a.Debout || (a.Bucheron && a.Bucheron != homme)) continue;
                float d = (a.transform.position - homme.transform.position).sqrMagnitude;
                if (d < plusPres) { plusPres = d; choisi = a; }
            }
            if (!choisi) return false;
            choisi.Bucheron = homme;
            places[homme] = choisi;
            Vector3 b = choisi.transform.position, vers = homme.transform.position - b;
            vers.y = 0f;
            vers = vers.sqrMagnitude > 0.01f ? vers.normalized : Vector3.forward;
            var ignores = new[] { homme.transform };
            pied = b + vers * distanceCoupe;
            for (int i = 0; i < 8; i++)
            {
                var p = b + Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 45f : -45f), 0f) * vers * distanceCoupe;
                if (!Chemin.Libre(p, 0.3f, ignores)) continue;
                pied = p;
                break;
            }
            vise = b + Vector3.up * 0.9f;
            return true;
        }

        public override bool PlaceFinie(Employe homme) => !places.TryGetValue(homme, out var a) || !a.Debout;

        public override void Coup(Employe homme)
        {
            var foret = ForetRanch.Actuelle;
            if (!foret || !places.TryGetValue(homme, out var a)) return;
            a.Coup(homme.transform.position, this, a.Grand ? foret.Reglages.coupsGrandSapin : foret.Reglages.coupsPetitSapin);
        }

        public override void Quitter(Employe homme)
        {
            if (!places.TryGetValue(homme, out var a)) return;
            if (a && a.Bucheron == homme) a.Bucheron = null;
            places.Remove(homme);
        }

        public void ArbreTombe(ArbreRanch arbre)
        {
            debout = Mathf.Max(0, debout - 1);
            Teinter();
            if (ForetRanch.Actuelle) ForetRanch.Actuelle.Noter($"{nom} : un arbre de moins, reste {debout}");
            if (debout == 0 && ForetRanch.Actuelle) ForetRanch.Actuelle.MorceauOuvert(this);
        }

        // De l'autre côté du bûcheron, sauf s'il y a là un bâtiment, la clôture ou John : alors le côté libre le plus proche.
        public Vector3 SensDeChute(ArbreRanch arbre, Vector3 depuis)
        {
            Vector3 b = arbre.transform.position, loin = b - depuis;
            loin.y = 0f;
            loin = loin.sqrMagnitude > 0.01f ? loin.normalized : Vector3.forward;
            for (int i = 0; i < 12; i++)
            {
                var sens = Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 30f : -30f), 0f) * loin;
                if (ChuteLibre(b, sens, arbre.Hauteur)) return sens;
            }
            return loin;
        }

        static bool ChuteLibre(Vector3 b, Vector3 sens, float hauteur)
        {
            var foret = ForetRanch.Actuelle;
            var milieu = b + sens * (hauteur * 0.5f);
            var place = new EmpriseOrientee(new Vector2(milieu.x, milieu.z), new Vector2(1.2f, hauteur * 0.5f), Quaternion.LookRotation(sens).eulerAngles.y);
            if (foret && !foret.Zone.Contient(b + sens * hauteur)) return false;
            foreach (var d in Deplacable.Tous) if (d.EmpriseActuelle.Chevauche(place, 0f)) return false;
            var john = Joueur.Actuel ? Joueur.Actuel.transform.position : b - sens * 50f;
            return !place.Contient(new Vector2(john.x, john.z));
        }

        void Teinter()
        {
            if (!sol) return;
            sol.enabled = debout > 0;
            if (teinte == null) teinte = new MaterialPropertyBlock();
            teinte.SetColor(CouleurBase, Color.Lerp(couleurForet, couleurOuverte, Avancement));
            sol.SetPropertyBlock(teinte);
        }

        // ───── Les étapes de l'essai ─────

        // Tout le morceau d'un coup, sans rien montrer.
        public void OuvrirMaintenant() { foreach (var a in arbres) a.Enlever(this); }
        public void EnleverMaintenant(int nombre) { foreach (var a in arbres) if (nombre > 0 && a.Debout) { a.Enlever(this); nombre--; } }

#if UNITY_EDITOR
        public void Configurer(string sonNom, Vector2 saTaille, Renderer sonSol, Color foret, Color ouverte)
        {
            nom = sonNom;
            taille = saTaille;
            sol = sonSol;
            couleurForet = foret;
            couleurOuverte = ouverte;
        }
#endif
    }
}
