using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // Le ramassage des œufs d'un nid, sur chaque nid d'un poulailler : panier en main, on vise le nid et [E].
    // La caméra se place au-dessus du nid et le curseur apparaît. Les œufs sont cachés sous du foin et des plumes :
    // on clique dessus un à un pour les écarter. Un œuf dégagé : on appuie dessus et, sans
    // lâcher, on le porte au panier (tenu en bas à gauche) ; relâché dessus, il y tombe ; relâché ailleurs, il retourne
    // doucement dans son nid (un œuf ne casse jamais). On revient au joueur quand le nid est vide ou le panier plein.
    // [E] : repartir à tout moment. Repère : le nid ; cadrage dans « Caméra ».
    public class RamassageOeufs : MiniJeu
    {
        [Header("Ramassage")]
        [Tooltip("Distance (pixels, sur un écran de 1080 de haut) à laquelle un clic touche un brin, une plume, l'œuf ou le panier.")]
        [SerializeField] float rayonClic = 45f;
        [Tooltip("Secondes pour qu'un œuf lâché à côté du panier retourne dans son nid.")]
        [SerializeField, Min(0.05f)] float dureeRetourNid = 0.3f;
        [Tooltip("Secondes avant de revenir au joueur, une fois le dernier œuf posé.")]
        [SerializeField] float delaiRetour = 0.6f;

        Poulailler poulailler;
        int nid = -1;
        Panier panier;
        Camera vue;
        GameObject oeufTenu;
        float finRamassage = -1f;

        protected override bool InclinaisonActive => false;

        Vector2 Curseur => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        float RayonClicEcran => rayonClic * Screen.height / 1080f;
        int OeufsDansLeNid => poulailler.OeufsDans(nid);
        int PlaceDansPanier => panier ? panier.Places - (oeufTenu ? 1 : 0) : 0;

        void Awake()
        {
            poulailler = GetComponentInParent<Poulailler>();
            if (poulailler) nid = poulailler.IndexDuNid(transform);
            if (nid < 0) Debug.LogError("Ranch : le ramassage des œufs doit être sur un nid d'un poulailler.", this);
        }

        public override string Decrire(Mains mainsDuJoueur, out bool peutAgir)
        {
            peutAgir = false;
            if (nid < 0) return "";
            int oeufs = OeufsDansLeNid;
            if (poulailler.Couve(nid))
            {
                int secondes = poulailler.SecondesAvantEclosion(nid);
                return $"Un œuf couve : éclosion dans {secondes / 60} min {secondes % 60:00}";
            }
            if (oeufs == 0)
            {
                // Nid vide : avec un œuf dans le panier, on peut le laisser couver (il deviendra un poussin).
                var panierCouvaison = mainsDuJoueur.Inventaire.EnMain as Panier;
                if (!panierCouvaison || panierCouvaison.Oeufs == 0) return "Nid vide (un œuf dans le panier : [E] pour le laisser couver)";
                if (!poulailler.PlacePourCouver) return $"Poulailler plein : plus de place pour un poussin ({poulailler.MaxPoules} poules au plus)";
                peutAgir = true;
                return "Laisser couver un œuf du panier (il éclora en poussin)";
            }
            string nombre = oeufs == 1 ? "1 œuf" : $"{oeufs} œufs";
            // un salarié a prévu de ramasser les œufs de ce poulailler : ils sont à lui (2026-12-03, Benjamin)
            var employe = Employe.QuiFait(poulailler);
            if (employe) return $"{employe.Nom} ramasse ces œufs";
            var panierEnMain = mainsDuJoueur.Inventaire.EnMain as Panier;
            if (!panierEnMain) return $"{nombre} : il faut un panier pour les ramasser";
            if (panierEnMain.Plein) return $"Panier plein ({panierEnMain.Oeufs}/{panierEnMain.Contenance})";
            peutAgir = true;
            return $"Ramasser les œufs ({nombre})";
        }

        // Nid vide et œuf dans le panier : l'œuf est laissé à couver (pas de mini-jeu). Sinon : le ramassage.
        public override void Interagir(Mains mainsDuJoueur)
        {
            if (nid >= 0 && OeufsDansLeNid == 0 && !poulailler.Couve(nid))
            {
                var panierCouvaison = mainsDuJoueur.Inventaire.EnMain as Panier;
                if (panierCouvaison && panierCouvaison.Oeufs > 0 && poulailler.LaisserCouver(nid)) panierCouvaison.RetirerOeuf();
                return;
            }
            base.Interagir(mainsDuJoueur);
        }

        protected override void Commencer()
        {
            panier = mains.Inventaire.EnMain as Panier;
            if (panier) panier.AuRamassage = true;
            vue = mains.CameraJoueur.GetComponent<Camera>();
            finRamassage = -1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (journalDebug) Noter($"début : nid {nid}, {OeufsDansLeNid} œuf(s), panier {(panier ? $"{panier.Oeufs}/{panier.Contenance}" : "AUCUN")}");
        }

        // ───── Journal de mesure (2026-11-16, Benjamin : « on ne voit pas le panier, et prendre les œufs bug ») ─────
        // Dans la console et Logs/Tests/ramassage_oeufs.txt (éditeur) : à chaque clic, relâcher et toutes les 0,5 s, où est le panier par
        // rapport à la caméra, s'il est dans l'image, le décalage du point de tenue, ce que le clic touche.
        [Header("Debug")]
        [Tooltip("Coché : le journal du ramassage (console + Logs/Tests/ramassage_oeufs.txt) est écrit à chaque clic et toutes les 0,5 s. " +
                 "Décoché : aucun journal, aucun travail.")]
        [SerializeField] bool journalDebug = false;
        float prochaineMesure;
        static System.IO.StreamWriter journal;

        string EtatPanier()
        {
            if (!panier) return "panier : aucun";
            var bornes = panier.Bornes;
            Vector3 local = vue.transform.InverseTransformPoint(bornes.center);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            int derriere = 0;
            for (int i = 0; i < 8; i++)
            {
                Vector3 coin = new Vector3((i & 1) == 0 ? bornes.min.x : bornes.max.x, (i & 2) == 0 ? bornes.min.y : bornes.max.y,
                    (i & 4) == 0 ? bornes.min.z : bornes.max.z);
                Vector3 ecran = vue.WorldToScreenPoint(coin);
                if (ecran.z <= vue.nearClipPlane) derriere++;
                min = Vector2.Min(min, ecran);
                max = Vector2.Max(max, ecran);
            }
            bool dansImage = derriere == 0 && max.x > 0f && min.x < Screen.width && max.y > 0f && min.y < Screen.height;
            var tenue = mains.PointDeTenue;
            return $"panier : centre caméra {local:F2}, taille {bornes.size:F2}, actif {panier.gameObject.activeInHierarchy}, " +
                   $"écran x {min.x:0}-{max.x:0} y {min.y:0}-{max.y:0} (écran {Screen.width}×{Screen.height}), coins devant le plan proche " +
                   $"{8 - derriere}/8 (plan {vue.nearClipPlane:F2}), DANS L'IMAGE {(dansImage ? "oui" : "NON")} ; point de tenue " +
                   $"{(tenue && tenue != vue.transform ? tenue.localPosition.ToString("F2") : "caméra")}, parent du panier " +
                   $"{(panier.transform.parent ? panier.transform.parent.name : "aucun")}, local {panier.transform.localPosition:F2}";
        }

        void Noter(string ligne)
        {
            if (!journalDebug) return;
            string texte = $"{Time.time,7:0.00}s {ligne} | {EtatPanier()} | curseur {Curseur:0}";
            Debug.Log("Ranch : ramassage : " + texte, this);
#if UNITY_EDITOR
            try
            {
                if (journal == null)
                {
                    System.IO.Directory.CreateDirectory("Logs/Tests");
                    journal = new System.IO.StreamWriter("Logs/Tests/ramassage_oeufs.txt", false) { AutoFlush = true };
                    UnityEditor.EditorApplication.playModeStateChanged += e =>
                    {
                        if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) { journal?.Dispose(); journal = null; }
                    };
                }
                journal.WriteLine(texte);
            }
            catch (System.Exception e) { Debug.LogWarning($"Ranch : journal du ramassage impossible ({e.Message})."); }
#endif
        }

        // Rien à placer : on clique, on ne déplace pas d'outil.
        protected override void PlacerOutil() { }

        // Un œuf encore tenu retourne au nid (ceux en route vers le panier finissent d'y arriver).
        protected override void Terminer()
        {
            if (oeufTenu) poulailler.RemettreOeuf(oeufTenu, nid);
            oeufTenu = null;
            if (panier) panier.AuRamassage = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        protected override void MettreAJour()
        {
            if (!actif) return;

            // Le dernier œuf posé : on revient au joueur après un instant (le temps de le voir tomber).
            if (finRamassage >= 0f)
            {
                if (Time.time >= finRamassage) Quitter();
                return;
            }

            if (oeufTenu) oeufTenu.transform.position = OeufSousLeCurseur();
            if (journalDebug && Time.time >= prochaineMesure)
            {
                prochaineMesure = Time.time + 0.5f;
                Noter(oeufTenu ? $"œuf tenu à {vue.transform.InverseTransformPoint(oeufTenu.transform.position):F2} (caméra)" : "en cours");
            }
            var bouton = Mouse.current?.leftButton;
            if (bouton != null)
            {
                if (bouton.wasPressedThisFrame && Time.frameCount != frameEntree) Appuyer();   // (le clic qui ouvre le nid n'écarte rien)
                if (bouton.wasReleasedThisFrame) Relacher();
            }
        }

        // Un clic : sur le foin ou les plumes, écarte le morceau visé ; sur un œuf dégagé, le prend (à porter
        // sans lâcher le bouton).
        void Appuyer()
        {
            if (oeufTenu) return;
            var morceau = MorceauSousLeCurseur();
            if (morceau)
            {
                if (journalDebug) Noter($"clic : brin « {morceau.name} » écarté");
                StartCoroutine(Ecarter(morceau));
                return;
            }
            var oeuf = OeufDegageSousLeCurseur();
            if (!oeuf)
            {
                if (!journalDebug) return;
                // Rien sous le curseur : à quelle distance (pixels) sont les œufs et les brins, recouverts ou non.
                var distances = new List<string>();
                foreach (var o in poulailler.OeufsDuNid(nid))
                {
                    var couverture = Poulailler.CouvertureDe(o);
                    distances.Add($"œuf {DistanceAuCurseur(o.transform.position + Vector3.up * 0.03f):0}px " +
                                  $"({(Poulailler.Degage(o) ? "dégagé" : $"{couverture.childCount} brin(s)")})");
                }
                Noter($"clic dans le vide (rayon {RayonClicEcran:0}px) : {string.Join(", ", distances)}");
                return;
            }
            if (PlaceDansPanier <= 0) { mains.Inventaire.Annoncer("Panier plein"); Noter("clic : panier plein"); }
            else if (poulailler.PrendreOeuf(nid, oeuf)) { oeufTenu = oeuf; Noter("clic : œuf pris"); }
            else Noter("clic : œuf refusé par le nid");
        }

        // Le bouton se relâche : l'œuf porté tombe dans le panier si on est dessus ; ailleurs, il retourne doucement
        // dans son nid (il ne casse jamais).
        void Relacher()
        {
            if (!oeufTenu) return;
            bool dessus = AuDessusDuPanier();
            if (journalDebug) Noter($"relâché : {(dessus ? "sur le panier" : "À CÔTÉ du panier (retour au nid)")}, œuf à {vue.transform.InverseTransformPoint(oeufTenu.transform.position):F2} (caméra)");
            if (!dessus)
            {
                StartCoroutine(RevenirAuNid(oeufTenu));
                oeufTenu = null;
                return;
            }
            panier.Recevoir(oeufTenu);
            oeufTenu = null;
            // Nid vide ou panier plein : on revient au joueur (le temps de voir l'œuf tomber).
            if (OeufsDansLeNid == 0 || PlaceDansPanier <= 0) finRamassage = Time.time + delaiRetour;
        }

        // ───── Ce que le curseur touche (à l'écran) ─────

        // Distance à l'écran entre ce point et le curseur (infinie s'il est derrière la caméra).
        float DistanceAuCurseur(Vector3 point)
        {
            Vector3 ecran = vue.WorldToScreenPoint(point);
            return ecran.z > 0f ? Vector2.Distance(ecran, Curseur) : float.MaxValue;
        }

        // Le brin ou la plume le plus proche du curseur, sur tous les œufs du nid (null : aucun).
        Transform MorceauSousLeCurseur()
        {
            Transform choisi = null;
            float meilleur = RayonClicEcran;
            foreach (var oeuf in poulailler.OeufsDuNid(nid))
            {
                var couverture = Poulailler.CouvertureDe(oeuf);
                if (!couverture) continue;
                foreach (Transform morceau in couverture)
                {
                    float distance = DistanceAuCurseur(morceau.position);
                    if (distance <= meilleur) { meilleur = distance; choisi = morceau; }
                }
            }
            return choisi;
        }

        // L'œuf dégagé le plus proche du curseur (null : aucun).
        GameObject OeufDegageSousLeCurseur()
        {
            GameObject choisi = null;
            float meilleur = RayonClicEcran;
            foreach (var oeuf in poulailler.OeufsDuNid(nid))
            {
                if (!Poulailler.Degage(oeuf)) continue;
                float distance = DistanceAuCurseur(oeuf.transform.position + Vector3.up * 0.03f);
                if (distance <= meilleur) { meilleur = distance; choisi = oeuf; }
            }
            return choisi;
        }

        // L'œuf tenu, sous le curseur, levé vers soi : à la même distance de la caméra que le panier,
        // pour qu'il passe devant la paille et arrive au niveau du panier (pas derrière lui).
        Vector3 OeufSousLeCurseur()
        {
            var rayon = vue.ScreenPointToRay(Curseur);
            Vector3 avant = vue.transform.forward;
            float profondeur = panier ? Vector3.Dot(panier.Bornes.center - vue.transform.position, avant) : 0.45f;
            return rayon.GetPoint(profondeur / Mathf.Max(0.1f, Vector3.Dot(rayon.direction, avant)));
        }

        // Le curseur est-il sur le panier ? (tout le panier à l'écran, avec une petite marge)
        bool AuDessusDuPanier()
        {
            if (!panier) return false;
            var bornes = panier.Bornes;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 coin = new Vector3((i & 1) == 0 ? bornes.min.x : bornes.max.x, (i & 2) == 0 ? bornes.min.y : bornes.max.y,
                    (i & 4) == 0 ? bornes.min.z : bornes.max.z);
                Vector3 ecran = vue.WorldToScreenPoint(coin);
                if (ecran.z <= 0f) return false;
                min = Vector2.Min(min, ecran);
                max = Vector2.Max(max, ecran);
            }
            float marge = RayonClicEcran * 0.5f;
            Vector2 curseur = Curseur;
            return curseur.x >= min.x - marge && curseur.x <= max.x + marge && curseur.y >= min.y - marge && curseur.y <= max.y + marge;
        }

        // ───── Animations ─────

        // Le brin ou la plume est écarté d'une pichenette : il saute de côté et disparaît.
        IEnumerator Ecarter(Transform morceau)
        {
            morceau.SetParent(null, true);
            Vector3 depart = morceau.position;
            Vector2 cote = Random.insideUnitCircle.normalized * 0.25f;
            Vector3 arrivee = depart + new Vector3(cote.x, 0f, cote.y);
            Quaternion rotation = morceau.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                morceau.position = Vector3.Lerp(depart, arrivee, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f;
                morceau.rotation = rotation * Quaternion.Euler(0f, t * 360f, t * 180f);
                morceau.localScale *= 1f - Time.deltaTime * 1.5f;
                yield return null;
            }
            Destroy(morceau.gameObject);
        }

        // Lâché à côté du panier : il reprend tout de suite sa place dans le nid (on peut le reprendre), et glisse
        // en douceur de là où on l'a lâché jusqu'à elle, avec un petit arc.
        IEnumerator RevenirAuNid(GameObject oeuf)
        {
            Vector3 depart = oeuf.transform.position;
            poulailler.RemettreOeuf(oeuf, nid);
            if (!oeuf || oeuf.transform.parent == null) yield break;
            var place = oeuf.transform.localPosition;
            Vector3 departLocal = oeuf.transform.parent.InverseTransformPoint(depart);
            // Repris en route (il n'est plus dans le nid) : on le laisse au curseur.
            bool DansLeNid() => oeuf && oeuf.transform.parent;
            for (float t = 0f; t < 1f && DansLeNid(); t += Time.deltaTime / dureeRetourNid)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                oeuf.transform.localPosition = Vector3.Lerp(departLocal, place, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.03f;
                yield return null;
            }
            if (DansLeNid()) oeuf.transform.localPosition = place;
        }
    }
}
