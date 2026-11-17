using UnityEngine;

namespace Ranch
{
    // Le mini-jeu « attacher la longe » (Longe, colonne des actions d'un cheval qui porte le licol ; Docs/Elevage.md), sur la base MiniJeuMousqueton : un seul bout, le
    // mousqueton de la longe, qui pend au bout de la corde tenue par le joueur (en bas de l'image, vers sa main) ; on le branche sur l'anneau du bas du licol, de
    // son côté (Attache_Licol_G / _D). Branché : la longe est attachée, le cheval suit le joueur. [E] abandonne : rien n'est attaché.
    public class MiniJeuLonge : MiniJeuMousqueton
    {
        Longe longe;
        Transform anneau;
        LineRenderer ligne;
        Material matCorde;   // créé ici : détruit avec le mini-jeu
        const int PointsCorde = 16;

        void OnDestroy()
        {
            if (matCorde) Destroy(matCorde);
        }
        readonly Vector3[] pointsCorde = new Vector3[PointsCorde];

        public override Vector3 Anneau(int i) => anneau.position;
        public Transform AnneauChoisi => anneau;
        protected override int NombreBouts => 1;
        protected override Vector3 HautDuCadrage => anneau.position + Vector3.up * 0.3f;

        // La main du joueur pendant le mini-jeu (son corps est caché) : en bas de l'image, d'où vient la corde. Le mousqueton, lui, pend toujours dans l'image
        // (à mi-hauteur basse, entre le milieu et l'anneau) : dans un box, placé « sous la main » il tombait hors du cadre (retour de Benjamin, 2026-10-29).
        float Profondeur => vue ? Mathf.Max(0.3f, Vector3.Dot(anneau.position - vue.transform.position, vue.transform.forward) * 0.8f) : 0.6f;
        Vector3 Main => vue ? vue.ViewportToWorldPoint(new Vector3(0.5f, -0.08f, Profondeur)) : anneau.position + Vector3.down * 0.4f;

        public void Lancer(Cheval c, Mains mainsDuJoueur, Longe l)
        {
            if (actif || !c || !l || mainsDuJoueur.Occupe || c.Longe) return;
            longe = l;
            if (!PrendreLeCheval(c, l)) return;
            var equipement = c.GetComponent<EquipementCheval>();
            var g = equipement.Attache("Attache_Licol_G");
            var d = equipement.Attache("Attache_Licol_D");
            if (!g && !d)
            {
                Debug.LogWarning("Ranch : ce cheval n'a pas de licol (anneaux Attache_Licol_G / _D) : la longe ne s'attache pas.", this);
                return;
            }
            // L'anneau du côté où se tient le joueur.
            Vector3 joueur = mainsDuJoueur.Joueur.transform.position;
            anneau = !g ? d : !d ? g : (joueur - g.position).sqrMagnitude <= (joueur - d.position).sqrMagnitude ? g : d;
            ReleverCoque();
            base.Interagir(mainsDuJoueur);
        }

        protected override void Preparer()
        {
            cote = 0;
            if (!ligne)
            {
                var o = new GameObject("CordeLonge");
                o.transform.SetParent(transform, false);
                ligne = o.AddComponent<LineRenderer>();
                ligne.useWorldSpace = true;
                ligne.widthMultiplier = 0.014f;
                ligne.numCapVertices = 2;
                ligne.generateLightingData = true;
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit) ligne.material = matCorde = new Material(lit) { color = new Color(0.55f, 0.46f, 0.3f) };
            }
            ligne.enabled = true;
        }

        protected override void Finir(bool fini)
        {
            if (ligne) ligne.enabled = false;
            if (fini) longe.Attacher(cheval, anneau, mains);
        }

        protected override Vector3 PositionPendante(int i)
        {
            if (!vue) return HorsDeLaTete(Main + Vector3.down * 0.12f, out _);
            Vector3 ecranAnneau = vue.WorldToViewportPoint(anneau.position);
            float x = Mathf.Lerp(0.5f, Mathf.Clamp01(ecranAnneau.x), 0.4f);
            return HorsDeLaTete(vue.ViewportToWorldPoint(new Vector3(x, 0.25f, Profondeur)), out _);
        }

        // La corde : de la main (bas de l'image) au mousqueton, une courbe qui pend un peu sous son poids. (Simulée avec CordeSimulee, un bout si proche et
        // tenu laissait un trou de 57 cm en ligne droite sous le mousqueton : banc LongeBox du 2026-10-29. La vraie physique est celle de la longe attachée.)
        protected override void DessinerBout(int i)
        {
            if (!ligne) return;
            Vector3 main = Main, bout = bouts[i];
            float creux = 0.08f + 0.1f * Vector3.Distance(main, bout);
            for (int k = 0; k < PointsCorde; k++)
            {
                float t = k / (PointsCorde - 1f);
                pointsCorde[k] = HorsDeLaTete(Vector3.Lerp(main, bout, t) - Vector3.up * creux * 4f * t * (1f - t), out _);
            }
            ligne.positionCount = PointsCorde;
            ligne.SetPositions(pointsCorde);
        }
    }
}
