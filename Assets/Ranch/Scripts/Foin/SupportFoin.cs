using System.Threading.Tasks;
using UnityEngine;

namespace Ranch
{
    // LA GROSSE BOTTE SUR SON SUPPORT (2026-12-22, Docs/Foin.md, à l'essai ; Benjamin : « il faut un support », « j'aimais bien avec la fourche »). Un cadre en
    // bois contre la clôture, dehors ; la botte ne se porte pas : on l'entame à la fourche (clic gauche, Fourche), là où on regarde, et elle se CREUSE
    // à cet endroit, jusqu'au support vide. Une fourchée de foin s'y remet aussi (« si on a du foin sur la fourche, qu'on puisse le remettre »). Ce qu'on voit est ce qui reste : aucun chiffre.
    // Le modèle vient de Blender (« nickel, tu peux le mettre ») ; le creux et les brins reposés : MaillageBotte.
    public class SupportFoin : MonoBehaviour, IInteractif
    {
        [SerializeField] Nourriture foin;
        [Tooltip("Foin d'une grosse botte (kg). Le petit râtelier en tient 80.")]
        [SerializeField, Min(10f)] float poidsBotte = 240f;
        [Tooltip("Foin d'une fourchée (kg).")]
        [SerializeField, Min(1f)] float parFourchee = 20f;
        [Tooltip("Le modèle, exporté de Blender (Modeles/Foin/BotteFoin.bytes).")]
        [SerializeField] TextAsset modele;
        [Tooltip("La botte : son maillage est fait en jeu, à partir du modèle.")]
        [SerializeField] MeshFilter botte;
        [Tooltip("Les versions allégées vues de loin (LODGroup), de la plus fournie à la plus légère.")]
        [SerializeField] MeshFilter[] deLoin = new MeshFilter[0];
        [Tooltip("La ficelle d'une botte neuve : à détacher avant d'y piquer la fourche.")]
        [SerializeField] FicelleBotte ficelle;
        [Tooltip("La dénouer à la souris.")]
        [SerializeField] MiniJeuFicelle noeud;
        public MiniJeuFicelle Noeud => noeud;
        [Tooltip("Dimensions de la botte entière (largeur, hauteur, profondeur).")]
        [SerializeField] Vector3 taille = new Vector3(1.45f, 1.1f, 1.05f);
        [Tooltip("Largeur du creux que fait une fourchée (m).")]
        [SerializeField, Range(0.1f, 1f)] float largeurDuCreux = 0.26f;
        [Tooltip("Coché : une botte entière est posée au lancement.")]
        [SerializeField] bool pleinAuDepart = true;

        MaillageBotte maillage;
        Mesh[] formes;
        Mesh forme;                // celle qu'on touche : le corps, sans les brins
        MeshCollider solide;
        Task calcul;               // le creux se calcule à côté, l'image ne s'arrête pas
        bool aRefaire;

        public Nourriture Foin => foin;
        public float Quantite { get; private set; }
        public float PoidsBotte => poidsBotte;
        public bool PeutPrendre => foin && Quantite > 0.5f && !Ficelee;

        // ───── La ficelle (FicelleBotte) : elle serre la botte neuve au milieu, sur une colonne de la grille ─────
        float serre;   // 1 : serrée ; 0 : le foin est détendu (il dépasse un peu en se détendant : valeurs négatives)
        bool seDetend;
        public float HautFicelle => maillage.HautFicelle;
        public float FondFicelle => maillage.FondFicelle;

        public bool Ficelee => Quantite > 0f && ficelle && ficelle.Attachee;

        // La fourche pique une botte encore ficelée : rien ne vient, la ficelle vibre.
        public void Vibrer() { if (ficelle) ficelle.Vibrer(); }

        public void Serrer(float combien)
        {
            serre = combien;
            seDetend = true;
        }

        void LateUpdate()
        {
            if (calcul != null && calcul.IsCompleted) Finir();
            if (!seDetend && !aRefaire) return;
            if (calcul != null) return;   // (l'ancienne forme reste une image de plus)
            Montrer(aRefaire);
            seDetend = aRefaire = false;
        }

        void Awake()
        {
            if (!modele) { Debug.LogError("Grosse botte : il manque son modèle (Modeles/Foin/BotteFoin.bytes).", this); enabled = false; return; }
            // de loin : moins de brins, plus larges
            maillage = new MaillageBotte(modele.bytes, new[] { 1f, 0.4f, 0.12f }, new[] { 1f, 1.5f, 2.4f });
            formes = new Mesh[Mathf.Min(maillage.niveaux.Length, 1 + deLoin.Length)];
            for (int i = 0; i < formes.Length; i++)
            {
                var n = maillage.niveaux[i];
                var f = formes[i] = new Mesh { name = "Grosse botte " + i, hideFlags = HideFlags.DontSave };
                f.MarkDynamic();
                f.SetVertices(n.points);
                f.SetNormals(n.normales);
                f.SetColors(n.couleurs);
                f.SetTriangles(n.triangles, 0);
                f.bounds = new Bounds(new Vector3(0f, taille.y / 2f, 0f), taille * 1.25f);
                (i == 0 ? botte : deLoin[i - 1]).sharedMesh = f;
            }
            forme = new Mesh { name = "Grosse botte (corps)", hideFlags = HideFlags.DontSave };
            forme.SetVertices(maillage.Corps);
            forme.SetTriangles(maillage.TrianglesCorps, 0);
            solide = botte.GetComponent<MeshCollider>();
            if (pleinAuDepart) PoserBotte();
            else Vider();
        }

        void OnDestroy()
        {
            try { calcul?.Wait(); } catch (System.Exception) { }
            if (formes != null) foreach (var f in formes) if (f) Destroy(f);
            if (forme) Destroy(forme);
        }

        // Le calcul d'avant d'abord : un seul à la fois touche au maillage.
        void Finir()
        {
            if (calcul == null) return;
            try { calcul.Wait(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
            calcul = null;
            aRefaire = true;
        }

        void Creuser(Vector3 l, bool remplir)
        {
            Finir();
            float part = Quantite / poidsBotte;
            calcul = Task.Run(() => maillage.Changer(part, l.x, l.z, largeurDuCreux, remplir));
        }

        // Une botte neuve prend la place de ce qui restait.
        public void PoserBotte()
        {
            Quantite = poidsBotte;
            serre = ficelle ? 1f : 0f;
            Finir();
            maillage.Remplir();
            Montrer();
            if (ficelle) ficelle.Attacher();
        }

        public void Vider()
        {
            Quantite = 0f;
            Finir();
            maillage.Vider();
            Montrer();
        }

        // Une fourchée, prise à cet endroit (monde) : rend ce qui est sorti.
        public float Prendre(Vector3 ou)
        {
            if (!PeutPrendre) return 0f;
            float pris = Mathf.Min(parFourchee, Quantite);
            Quantite -= pris;
            if (Quantite < 0.5f) { pris += Quantite; Vider(); return pris; }
            Creuser(DansLaBotte(ou), false);
            return pris;
        }

        // Le même foin, et il reste de la place : pas plus qu'une botte entière.
        public bool PeutRemettre(Nourriture n) => foin && n == foin && poidsBotte - Quantite > 0.5f;

        // Une fourchée remise à cet endroit : le creux se remplit là (jamais plus haut que la botte neuve). Rend ce qui est entré.
        public float Remettre(Nourriture n, float quantite, Vector3 ou)
        {
            if (!PeutRemettre(n) || quantite <= 0f) return 0f;
            float mis = Mathf.Min(quantite, poidsBotte - Quantite);
            Quantite += mis;
            if (poidsBotte - Quantite < 0.5f) Quantite = poidsBotte;
            Creuser(DansLaBotte(ou), true);
            return mis;
        }

        // Le point visé, ramené dans la botte (repère de la botte) : on peut viser son bord ou le bois du cadre.
        Vector3 DansLaBotte(Vector3 monde)
        {
            Vector3 l = botte.transform.InverseTransformPoint(monde);
            l.x = Mathf.Clamp(l.x, -taille.x * 0.42f, taille.x * 0.42f);
            l.z = Mathf.Clamp(l.z, -taille.z * 0.42f, taille.z * 0.42f);
            return l;
        }

        // Où piquer : dans le foin qui reste, au plus près de ce qu'on regarde.
        public Vector3 PointDeLaBotte(Vector3 regarde)
        {
            Vector3 l = DansLaBotte(regarde);
            Finir();
            l.y = Mathf.Clamp(l.y, 0.05f, Mathf.Max(0.05f, maillage.Haut(l.x, l.z) - 0.05f));
            return botte.transform.TransformPoint(l);
        }

        // ───── Le maillage ─────

        void Montrer(bool aussiSolide = true)
        {
            bool vide = Quantite <= 0f;
            botte.gameObject.SetActive(!vide);
            if (vide) return;
            // ficelée, toute la botte est plus tassée, et la ficelle creuse son sillon
            botte.transform.localScale = Vector3.LerpUnclamped(Vector3.one, new Vector3(0.98f, 0.93f, 0.98f), serre);
            for (int i = 0; i < formes.Length; i++)
            {
                formes[i].SetVertices(maillage.Serrer(maillage.niveaux[i], serre));
                if (aussiSolide) formes[i].SetNormals(maillage.niveaux[i].normales);
            }
            if (!solide || !aussiSolide) return;
            forme.SetVertices(maillage.Corps);
            forme.RecalculateBounds();
            solide.sharedMesh = null;   // (sinon la physique garde l'ancienne forme)
            solide.sharedMesh = forme;
        }

        // ───── Visé : la fourche fait elle-même son geste (Fourche) ─────

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = mains.Inventaire && mains.Inventaire.EnMain is Fourche fourche && (fourche.PeutPrendre(this) || fourche.PeutRemettre(this));
            return "Foin";
        }

        public void Interagir(Mains mains) { }
    }
}
