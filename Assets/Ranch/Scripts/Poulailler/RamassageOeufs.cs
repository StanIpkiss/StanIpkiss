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
        string message;
        float finMessage;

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

        protected override string TexteConsigne()
        {
            bool unDegage = false, unCouvert = false;
            foreach (var oeuf in poulailler.OeufsDuNid(nid))
                if (Poulailler.Degage(oeuf)) unDegage = true;
                else unCouvert = true;
            string consigne = oeufTenu ? "Garde appuyé et relâche l'œuf au-dessus du panier"
                : finRamassage >= 0f ? ""
                : unDegage && unCouvert ? "Appuie sur un œuf et porte-le au panier sans lâcher, ou clique sur le foin et les plumes"
                : unDegage ? "Appuie sur un œuf et porte-le au panier sans lâcher"
                : unCouvert ? "Clique sur le foin et les plumes pour dégager les œufs"
                : "";
            string etat = panier ? $"Panier {panier.Contenance - panier.Places}/{panier.Contenance}    " : "";
            if (Time.time < finMessage) etat = message + "    " + etat;
            return etat + consigne + "    [E] Repartir";
        }

        protected override void Commencer()
        {
            panier = mains.Inventaire.EnMain as Panier;
            if (panier) panier.AuRamassage = true;
            vue = mains.CameraJoueur.GetComponent<Camera>();
            finRamassage = -1f;
            message = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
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
                else mains.Consigne = TexteConsigne();
                return;
            }

            if (oeufTenu) oeufTenu.transform.position = OeufSousLeCurseur();
            var bouton = Mouse.current?.leftButton;
            if (bouton != null)
            {
                if (bouton.wasPressedThisFrame) Appuyer();
                if (bouton.wasReleasedThisFrame) Relacher();
            }
            mains.Consigne = TexteConsigne();
        }

        // Un clic : sur le foin ou les plumes, écarte le morceau visé ; sur un œuf dégagé, le prend (à porter
        // sans lâcher le bouton).
        void Appuyer()
        {
            if (oeufTenu) return;
            var morceau = MorceauSousLeCurseur();
            if (morceau)
            {
                StartCoroutine(Ecarter(morceau));
                return;
            }
            var oeuf = OeufDegageSousLeCurseur();
            if (!oeuf) return;
            if (PlaceDansPanier <= 0) Annoncer("Panier plein");
            else if (poulailler.PrendreOeuf(nid, oeuf)) oeufTenu = oeuf;
        }

        // Le bouton se relâche : l'œuf porté tombe dans le panier si on est dessus ; ailleurs, il retourne doucement
        // dans son nid (il ne casse jamais).
        void Relacher()
        {
            if (!oeufTenu) return;
            if (!AuDessusDuPanier())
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

        void Annoncer(string texte)
        {
            message = texte;
            finMessage = Time.time + 1.5f;
        }
    }
}
