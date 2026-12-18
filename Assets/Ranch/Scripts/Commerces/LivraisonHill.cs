using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // LES HILL LIVRENT UN COMMERÇANT, EN VRAI (2026-12-18, Benjamin : « un bouton pour voir comment les Hill livrent… je vois les bêtes livrées…
    // que ça change le magasin… que ça se voie visuellement » ; déroulé validé : « ok ça me va » ; Docs/NegociationBoucherie.md « La vitrine »).
    // Les pièces du vol de bêtes (prefab VolDesHill : leur pick-up, leur remorque, deux hommes ; Docs/VolDeBetes.md) :
    //  1. leur pick-up et sa remorque arrivent par la rue, entrent dans l'allée du quai et RECULENT jusqu'au quai (2026-12-18, Benjamin : « qu'il
    //     les gare sur l'allée et pas sur la route ») ;
    //  2. le passager descend, la barrière du quai s'ouvre : les bêtes vont droit dans l'enclos ;
    //  3. le boucher, dans sa boutique, EMBALLE leur viande sur la table derrière son comptoir, puis la met en rayon (VitrineBoucherie ;
    //     Benjamin : « derrière son rayon, ils viennent emballer… et les mettre en rayon, mais pas devant le pâturage ») ; les bêtes s'en vont
    //     dès que le joueur ne les regarde plus ;
    //  4. l'homme remonte, le pick-up repart par l'allée jusqu'au bout de la rue, retiré dès que le joueur ne le voit plus.
    // La nuit (le joueur dort), le passage des Hill reste d'un coup : on ne voit que le résultat au matin.
    // PAS SAUVÉ (prototype) : une livraison en cours ne reprend pas au chargement.
    public class LivraisonHill : MonoBehaviour
    {
        [SerializeField] VitrineBoucherie vitrine;
        [SerializeField] EnclosVente enclos;
        [Tooltip("Leur pick-up, sa remorque et leurs deux hommes (le prefab du vol de bêtes).")]
        [SerializeField] GameObject modeleHill;
        [Tooltip("La bête qu'ils livrent.")]
        [SerializeField] Bovin modeleBete;
        [Tooltip("Où ils apparaissent (le bout de la rue, hors de vue), tournés vers la boutique.")]
        [SerializeField] Transform naissance;
        [Tooltip("Le chemin du pick-up : la rue, puis l'allée du quai, le nez vers son bout (il recule ensuite jusqu'au quai).")]
        [SerializeField] Transform[] arrivee = new Transform[0];
        [Tooltip("Le chemin pour repartir (jusqu'à l'autre bout de la rue).")]
        [SerializeField] Transform[] depart = new Transform[0];
        [Tooltip("Combien de bêtes (au plus les places de leur remorque).")]
        [Min(1)] [SerializeField] int betes = 2;
        [Tooltip("Leur allure (m/s).")]
        [Min(2f)] [SerializeField] float vitesse = 8f;

        public bool EnCours { get; private set; }
        public string Etape { get; private set; } = "";
        public Transform Suivi { get; private set; }   // ce que la caméra de l'essai regarde

        public static LivraisonHill De(VitrineBoucherie v)
        {
            foreach (var l in FindObjectsByType<LivraisonHill>(FindObjectsSortMode.None)) if (l.vitrine == v) return l;
            return null;
        }

        void Dire(string quoi)
        {
            Etape = quoi;
            NegociationCommercant.Noter($"LIVRAISON DES HILL : {quoi}");
        }

        public bool Lancer()
        {
            if (EnCours) return false;
            if (!modeleHill || !modeleBete || !naissance || !vitrine || !enclos) { Debug.LogWarning("Ranch : la livraison des Hill n'est pas branchée (modèle, bête, vitrine ou enclos)."); return false; }
            StartCoroutine(Derouler());
            return true;
        }

        IEnumerator Derouler()
        {
            EnCours = true;
            var objet = Instantiate(modeleHill, naissance.position, naissance.rotation);
            objet.name = "Livraison des Hill";
            var vol = objet.GetComponent<VolDeBetes>();
            var pickUp = vol ? vol.PickUp : null;
            var homme = vol ? vol.Guetteur : null;
            if (!pickUp || !homme) { Debug.LogWarning("Ranch : le prefab des Hill n'a pas de pick-up ou d'homme."); Destroy(objet); EnCours = false; yield break; }
            Suivi = pickUp.transform;
            // ils s'installent (VolDeBetes.Start : la remorque attelée, les deux assis)
            for (float limite = Time.time + 6f; Time.time < limite && !(homme.Assis && vol.Chargeur.Assis);) yield return null;
            var remorque = pickUp.GetComponentInChildren<Remorque>();
            if (!remorque) { Debug.LogWarning("Ranch : le pick-up des Hill n'a pas de remorque."); vol.Retirer(); EnCours = false; yield break; }

            // les bêtes dans la remorque
            var chargees = new List<Bovin>();
            int n = Mathf.Min(betes, remorque.PlacesBetes);
            for (int i = 0; i < n; i++)
            {
                var bete = Instantiate(modeleBete, remorque.PlaceBete(i).position, remorque.PlaceBete(i).rotation);
                bete.name = $"Bête des Hill {i + 1}";
                chargees.Add(bete);
            }
            yield return null;
            yield return null;   // (leur Start passé : elles se croient au pâturage le plus proche)
            foreach (var b in chargees) if (b) remorque.ChargerParPnj(b);
            Dire($"leur pick-up arrive avec {remorque.NombreBetes} bête(s)");

            // 1. jusqu'au bout de l'allée du quai, le nez vers le bout (2026-12-18, Benjamin : « qu'il les gare sur l'allée et pas sur la route »)
            var pilote = PiloteTrajet.De(pickUp);
            pilote.Aller(Points(arrivee), vitesse);
            for (float limite = Time.time + 90f; !pilote.Arrive && Time.time < limite;) yield return null;
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;
            // 2. il recule la remorque jusqu'au quai
            var quai = enclos.GetComponentInChildren<QuaiLivraison>();
            if (quai)
            {
                Dire("il recule la remorque dans l'allée, jusqu'au quai");
                var recul = new Recul(remorque, quai);
                pickUp.Pilote = recul;
                for (float limite = Time.time + 40f; !recul.Arrive && Time.time < limite;) yield return null;
                pickUp.Pilote = null;
                Dire(recul.Arrive ? "la remorque est à quai" : $"pas tout à fait à quai (encore {recul.Reste:0.0} m)");
            }
            while (Mathf.Abs(pickUp.Vitesse) > 0.2f) yield return null;

            // 3. le passager descend, ouvre ; les bêtes vont droit dans l'enclos
            Vector3 portiere = AuSol(pickUp.transform.TransformPoint(new Vector3(1.7f, 0f, 0.4f)), pickUp.transform.position.y);
            homme.SeLever(portiere, pickUp.transform.right);
            yield return new WaitForSeconds(0.5f);
            Vector3 cote = AuSol(remorque.transform.TransformPoint(new Vector3(1.9f, 0f, -1.8f)), pickUp.transform.position.y);
            yield return homme.Aller(cote, () => false);
            homme.Regarder(Arriere(remorque));
            if (quai) quai.OuvertPourPnj = true;
            yield return new WaitForSeconds(0.9f);
            remorque.ToutDecharger();
            Dire("le Hill ouvre la remorque : les bêtes entrent dans l'enclos");
            foreach (var b in chargees)
            {
                yield return new WaitForSeconds(0.8f);
                if (b) b.AllerDansEnclos(enclos, quai);
            }
            for (float limite = Time.time + 45f; Time.time < limite;)
            {
                bool toutes = true;
                foreach (var b in chargees) if (b && (b.VaDansEnclos || !enclos.Contient(b.transform.position))) toutes = false;
                if (toutes) break;
                yield return new WaitForSeconds(0.3f);
            }
            if (quai) quai.OuvertPourPnj = false;
            Dire("les bêtes des Hill sont dans l'enclos ; le boucher emballe leur viande derrière son comptoir");
            // 4. le boucher emballe derrière son comptoir et met en rayon ; les bêtes s'en vont quand on ne les regarde plus
            vitrine.RangerHill();
            StartCoroutine(RetirerQuandPasVues(chargees));

            // 5. il remonte, ils repartent par l'allée
            yield return homme.Aller(portiere, () => false);
            var assise = Trouver(pickUp.transform, "AssisePassagerVoleur");
            if (assise) homme.Asseoir(pickUp.transform, assise, null, null);
            else homme.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.6f);
            Dire("leur pick-up repart");
            pilote.Aller(Points(depart), vitesse + 2f);
            for (float limite = Time.time + 120f; !pilote.Arrive && Time.time < limite;) yield return null;
            Suivi = null;
            EnCours = false;
            Dire("au bout de la rue");
            while (HommeDeMain.Vu(pickUp.transform.position, 150f)) yield return new WaitForSeconds(1f);
            vol.Retirer();
        }

        // Les bêtes livrées s'en vont (l'abattage, hors de vue) dès que le joueur ne les voit plus.
        IEnumerator RetirerQuandPasVues(List<Bovin> livrees)
        {
            while (livrees.Exists(b => b))
            {
                foreach (var b in livrees) if (b && !HommeDeMain.Vu(b.transform.position, 150f)) Destroy(b.gameObject);
                yield return new WaitForSeconds(1f);
            }
            NegociationCommercant.Noter("LIVRAISON DES HILL : les bêtes ne sont plus dans l'enclos");
        }

        // Il RECULE tout droit jusqu'au quai (leur remorque est fixée au pick-up : l'ensemble recule comme une longue voiture) : il vise le
        // milieu de la barrière, ralentit sur les derniers mètres, s'arrête l'arrière à « arret » m de la barrière.
        class Recul : IPiloteVehicule
        {
            readonly Remorque remorque;
            readonly QuaiLivraison quai;
            const float Arret = 1.4f;
            public bool Arrive { get; private set; }
            public float Reste => Vector3.Dot(Arriere(remorque) - quai.transform.position, quai.transform.forward) - Arret;

            public Recul(Remorque r, QuaiLivraison q) { remorque = r; quai = q; }

            public bool Commandes(VehiculeAMoteur v, out float gaz, out float frein, out float tourner)
            {
                gaz = tourner = 0f;
                frein = 1f;
                if (Arrive) return true;
                float reste = Reste;
                if (reste <= 0f) { Arrive = true; return true; }
                // l'arrière vise le milieu de la barrière (un peu devant elle)
                Vector3 but = quai.transform.position + quai.transform.forward * Arret;
                Vector3 arriere = -Vector3.ProjectOnPlane(v.transform.forward, Vector3.up);
                float angle = Vector3.SignedAngle(arriere, Vector3.ProjectOnPlane(but - v.transform.position, Vector3.up), Vector3.up);
                tourner = Mathf.Clamp(-angle / 20f, -0.6f, 0.6f);
                float voulue = reste < 5f ? 0.8f : 2.2f;   // m/s
                if (-v.Vitesse > voulue) { frein = 0.6f; return true; }
                frein = 0f;
                gaz = -0.5f;
                return true;
            }
        }

        static Vector3 AuSol(Vector3 p, float y) { p.y = y; return p; }

        // L'arrière de leur remorque (sans porte, son PointArriere est son centre) : le bout de ses rendus, vers l'arrière.
        static readonly Dictionary<Remorque, float> arrieres = new Dictionary<Remorque, float>();
        static Vector3 Arriere(Remorque r)
        {
            if (!arrieres.TryGetValue(r, out float z))
            {
                z = 0f;
                foreach (var rendu in r.GetComponentsInChildren<MeshRenderer>())
                {
                    if (rendu.GetComponentInParent<Bovin>()) continue;
                    var b = rendu.localBounds;
                    var m = r.transform.worldToLocalMatrix * rendu.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                        z = Mathf.Min(z, m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))).z);
                }
                arrieres[r] = z;
            }
            return r.transform.TransformPoint(new Vector3(0f, 0f, z));
        }

        static IEnumerable<Vector3> Points(Transform[] liste)
        {
            foreach (var t in liste) if (t) yield return t.position;
        }

        static Transform Trouver(Transform racine, string nom)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true)) if (t.name == nom) return t;
            return null;
        }
    }
}
