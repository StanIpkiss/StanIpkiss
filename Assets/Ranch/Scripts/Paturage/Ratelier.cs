using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Le râtelier d'un pâturage : on y vide la brouette de foin,
    // les bêtes affamées viennent y manger. Comme l'abreuvoir, il prévient
    // les bêtes quand on le remplit, pour qu'elles accourent.
    public class Ratelier : MonoBehaviour, IInteractif
    {
        [SerializeField] ReglagesRanch reglages;
        [Tooltip("Pivot du foin visible, étiré en hauteur selon la quantité.")]
        [SerializeField] Transform niveauFoin;
        [Tooltip("Le foin en vraie paille (2026-12-22) ; vide : le bloc de « Niveau Foin ». Les autres nourritures gardent le bloc.")]
        [SerializeField] FormePaille paille;
        [SerializeField] ParticleSystem brins;
        [Tooltip("Longueur utile, pour répartir les bêtes.")]
        [SerializeField] float longueur = 2f;
        [Tooltip("Distance entre le râtelier et le centre d'une bête qui mange (côté +Z local).")]
        [SerializeField] float distanceBete = 1.4f;

        // Une seule nourriture à la fois.
        readonly Lot contenu = new Lot();
        public Lot Contenu => contenu;
        [Tooltip("0 : petit (offert), 1 : grand. S'achète au magasin de matériel.")]
        [SerializeField, Range(0, 1)] int amelioration;

        [Header("Stockage")]
        [Tooltip("Foin que contient le petit râtelier (en unités de place).")]
        [SerializeField] float contenancePetit = 80f;
        [Tooltip("Foin que contient le grand râtelier (en unités de place).")]
        [SerializeField] float contenanceGrand = 160f;
        [Tooltip("Secondes pour remplir le râtelier vide à la remorque du quad (la brouette, elle, se vide d'un coup).")]
        [SerializeField] float tempsRemplissage = 1.3f;

        public float CapacitePlace => amelioration >= 1 ? contenanceGrand : contenancePetit;
        public float ContenancePetit => contenancePetit;
        public float ContenanceGrand => contenanceGrand;
        // Foin qu'on peut y déposer par seconde : de vide à plein en « temps de remplissage ».
        public float DebitEntree => CapacitePlace / Mathf.Max(0.1f, tempsRemplissage);
        public int Amelioration => amelioration;
        public void Ameliorer() => amelioration = 1;
        public void RestaurerAmelioration(int niveau) => amelioration = Mathf.Clamp(niveau, 0, 1);

        [Header("Debug")]
        [Tooltip("Coché : le râtelier démarre plein (la nourriture d'ici, sinon du foin moyen). Pour les essais seulement ; " +
                 "le menu ⋮ du composant, « Debug : remplir le râtelier », le remplit tout de suite en Play (et coche cette case hors Play).")]
        [SerializeField] Nourriture debugNourriture;
        [SerializeField] bool debugPleinAuLancement;

        public event Action FoinDepose;

        // Seulement pour ces bêtes-là, et la fourche n'y verse pas comme dans un râtelier (la mangeoire des croisements : MangeoireMelange.Recevoir). Null : pour toutes.
        public Func<Bovin, bool> Reserve;

        // ───── Viser pour y verser (2026-12-22, Benjamin : « il faut bien viser quelque part pour pouvoir le verser ») ─────
        // Les barreaux sont fins et le foin ne se touche pas : le regard passait au travers. Ici, tout son volume compte, un peu plus large que lui.
        static readonly List<Ratelier> tous = new List<Ratelier>();
        void OnEnable() => tous.Add(this);
        void OnDisable() => tous.Remove(this);

        public static Ratelier Regarde(Ray regard, float portee, out float distance)
        {
            Ratelier mieux = null;
            distance = portee;
            foreach (var r in tous)
            {
                if (r.Reserve != null) continue;
                var local = new Ray(r.transform.InverseTransformPoint(regard.origin), r.transform.InverseTransformDirection(regard.direction));
                var volume = new Bounds(new Vector3(0f, 0.65f, 0f), new Vector3(r.longueur + 0.5f, 1.5f, 1.2f));
                float d = 0f;
                if (!volume.Contains(local.origin) && !volume.IntersectRay(local, out d)) continue;
                if (d >= distance) continue;
                distance = d;
                mieux = r;
            }
            return mieux;
        }

        void Start()
        {
            if (debugPleinAuLancement) RemplirPourEssai();
        }

        // Remplit jusqu'en haut avec ce qu'il contient déjà, sinon `debugNourriture`, sinon du foin moyen (éditeur). Rend ce qui est entré.
        float RemplirPourEssai()
        {
            var nourriture = contenu.nourriture ? contenu.nourriture : debugNourriture;
#if UNITY_EDITOR
            if (!nourriture) nourriture = UnityEditor.AssetDatabase.LoadAssetAtPath<Nourriture>("Assets/Ranch/Nourritures/FoinMoyen.asset");
#endif
            if (!nourriture)
            {
                Debug.LogWarning($"Râtelier {name} : rien pour le remplir (choisir « Debug Nourriture »).", this);
                return 0f;
            }
            float depose = Deposer(nourriture, CapacitePlace, 0f);
            Debug.Log($"Râtelier {name} : +{depose:0.#} de {nourriture.Nom} ({contenu.quantite:0.#} / {CapacitePlace:0}).", this);
            return depose;
        }

        void Update()
        {
            contenu.VieillirCetteFrame();
            bool enPaille = paille && !contenu.Vide && contenu.nourriture.EnPaille;
            if (!enPaille)
            {
                if (paille && paille.gameObject.activeSelf) paille.gameObject.SetActive(false);
                ViderLesCouches();
                dessous = partMontree = 0f;
                contenu.Afficher(niveauFoin, CapacitePlace);
                return;
            }
            if (niveauFoin.gameObject.activeSelf) niveauFoin.gameObject.SetActive(false);
            CompterLesCouches();
            float part = dessous * contenu.nourriture.encombrement / CapacitePlace;
            partMontree = partMontree <= 0f ? part : Mathf.MoveTowards(partMontree, part, 1.5f * Time.deltaTime);
            bool tas = partMontree > 0.004f;
            if (paille.gameObject.activeSelf != tas) paille.gameObject.SetActive(tas);
            if (tas) paille.MontrerTas(partMontree, contenu.nourriture);
        }

        // ───── Les fourchées posées (2026-12-22, CoucheFoin) : chacune reste comme elle est tombée, sur le tas d'avant. Les bêtes mangent la dernière d'abord,
        // puis le tas. Pour l'œil seulement : ce qui compte (et se sauvegarde) est `contenu` ; au chargement, tout est un tas à plat (validé). ─────
        readonly List<CoucheFoin> couches = new List<CoucheFoin>();
        const int CouchesMax = 10;
        const float Loin = 38f;            // (m) juste avant que le tas change de version (LODGroup : 40 m)
        float dessous, partMontree;        // la quantité du tas sous les couches ; ce qu'on en voit (0 à 1)

        void CompterLesCouches()
        {
            float ecart = contenu.quantite - dessous;
            foreach (var c in couches) ecart -= c.Quantite;
            if (ecart > 0.01f)
            {
                // rempli autrement (brouette, remorque, salarié, chargement) : un seul tas
                if (couches.Count > 0) Fondre();
                dessous = contenu.quantite;
            }
            else if (ecart < 0f)
            {
                float mange = -ecart;
                while (mange > 0f && couches.Count > 0)
                {
                    var derniere = couches[couches.Count - 1];
                    mange -= derniere.Manger(mange);
                    if (derniere.Quantite > 0.01f) break;
                    couches.RemoveAt(couches.Count - 1);
                    Destroy(derniere.gameObject);
                }
                dessous = Mathf.Max(0f, dessous - Mathf.Max(0f, mange));
            }
            if (couches.Count == 0) return;
            var vue = Camera.main;
            if (vue && (vue.transform.position - transform.position).sqrMagnitude > Loin * Loin) Fondre();
        }

        void Fondre()
        {
            ViderLesCouches();
            dessous = contenu.quantite;
            partMontree = 0f;   // (d'un coup)
        }

        void ViderLesCouches()
        {
            foreach (var c in couches) if (c) Destroy(c.gameObject);
            couches.Clear();
        }

        // Le dessus du foin ici (repère du tas) : le tas, plus les fourchées posées dessus.
        float Dessus(float x, float z)
        {
            float bord = Mathf.Abs(z) / 0.25f, y = partMontree * (ChutePaille.HautPlein - 0.08f * bord * bord * bord * bord);
            foreach (var c in couches) y += c.Epaisseur(x, z);
            return y;
        }

        // Une fourchée versée là (Fourche). Retourne ce qui est entré.
        public float VerserFourchee(Lot charge, FormePaille fourchee, Vector3 ou, Quaternion retournee)
        {
            if (charge.nourriture.PourLaTerre) return 0f;
            CompterLesCouches();
            float depose = contenu.Ajouter(charge.nourriture, charge.quantite, charge.age, CapacitePlace);
            if (depose <= 0f) return 0f;
            if (couches.Count >= CouchesMax)
            {
                dessous += couches[0].Quantite;
                Destroy(couches[0].gameObject);
                couches.RemoveAt(0);
            }
            float plein = contenu.nourriture.encombrement / CapacitePlace;
            couches.Add(CoucheFoin.Verser(paille.transform, fourchee, retournee, paille.transform.InverseTransformPoint(ou).x, depose, depose * plein, contenu.quantite * plein, Dessus));
            FoinDepose?.Invoke();
            return depose;
        }

        public bool EnPaille => paille;

        void Brins(float depose)
        {
            brins.transform.SetPositionAndRotation(niveauFoin.position + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            brins.Emit(Mathf.Clamp(Mathf.RoundToInt(depose * 2f), 2, 40));
        }

        // Là où une bête mange : la boîte du foin qu'on voit (dans le râtelier, entre ses rambardes), pas celle de tout le meuble.
        public Bounds ZoneRepas
        {
            get
            {
                bool tas = paille && paille.gameObject.activeInHierarchy;
                var b = tas ? paille.Zone : new Bounds(niveauFoin ? niveauFoin.position : transform.position, Vector3.zero);
                if (couches.Count > 0)
                {
                    // (la première donne la boîte s'il n'y a pas de tas dessous)
                    if (!tas) b = couches[0].Boite;
                    foreach (var c in couches) b.Encapsulate(c.Boite);
                    return b;
                }
                if (tas) return b;
                bool premier = true;
                if (niveauFoin)
                    foreach (var r in niveauFoin.GetComponentsInChildren<Renderer>())
                    {
                        if (premier) { b = r.bounds; premier = false; }
                        else b.Encapsulate(r.bounds);
                    }
                return b;
            }
        }

        public float Retirer(float quantite)
        {
            return contenu.Retirer(quantite);
        }

        // Une place par bête, côte à côte le long du bord ; quand il est complet, les suivantes
        // restent ailleurs (Paturage.RatelierLibrePour) et viennent quand une place se libère.
        readonly List<Bovin> places = new List<Bovin>();
        const float EcartBetes = 1.05f;

        int PlacesParRangee => Mathf.Max(1, Mathf.FloorToInt((longueur + 0.3f) / EcartBetes));

        public Vector3 PlacePour(Bovin bete)
        {
            places.RemoveAll(b => !b);
            if (!places.Contains(bete)) places.Add(bete);
            int i = places.IndexOf(bete);
            int colonne = i % PlacesParRangee, rangee = i / PlacesParRangee;
            float x = (colonne - (PlacesParRangee - 1) / 2f) * EcartBetes;
            return transform.position + transform.right * x + transform.forward * (bete.DistanceAuBac(distanceBete) + rangee * 2f);
        }

        // Reste-t-il une place au bord pour elle ?
        public bool PlaceLibrePour(Bovin bete)
        {
            places.RemoveAll(b => !b);
            if (Reserve != null && !Reserve(bete)) return false;
            return AuBord(bete) || places.Count < PlacesParRangee;
        }

        // Au bord (première rangée) : elle peut boire ou manger ; sinon elle repart (Bovin.RenoncerAuBac).
        public bool AuBord(Bovin bete) => places.IndexOf(bete) is int i && i >= 0 && i < PlacesParRangee;

        public void Liberer(Bovin bete) => places.Remove(bete);

        public string Decrire(Mains mains, out bool peutAgir)
        {
            peutAgir = false;
            // (2026-12-22) la fourche chargée de foin : elle s'y vide elle-même, au clic (Fourche)
            if (mains.Inventaire && mains.Inventaire.EnMain is Fourche fourche)
            {
                peutAgir = fourche.PeutVerser(this);   // (assez près : le viseur ne s'ouvre que si le clic marche)
                return "Râtelier";
            }
            var charge = mains.Brouette ? mains.Brouette.Contenu : null;
            if (charge == null || charge.Vide) return "Il te faut la brouette pleine de nourriture";
            if (charge.nourriture.PourLaTerre) return "La brouette contient du fumier";
            // un salarié a prévu de le remplir (2026-12-03, Benjamin)
            var employe = Employe.QuiFait(this);
            if (employe) return $"{employe.Nom} remplit ce râtelier";
            if (!contenu.Accepte(charge.nourriture)) return $"Le râtelier contient du {contenu.Nom}";
            if (contenu.QuantiteMax(charge.nourriture, CapacitePlace) < 0.5f) return "Râtelier plein";
            peutAgir = true;
            return $"Vider la brouette dans le râtelier ({charge.Nom})";
        }

        public void Interagir(Mains mains)
        {
            var charge = mains.Brouette.Contenu;
            charge.Retirer(Deposer(charge.nourriture, charge.quantite, charge.age));
        }

        // Juste au-dessus du foin qu'il contient : là où la fourche se vide.
        public Vector3 DessusDuFoin => (niveauFoin ? niveauFoin.position : transform.position) + Vector3.up * (0.4f * Mathf.Clamp01(contenu.quantite / CapacitePlace));

        // ───── Où une fourchée se verse : là où on regarde, le long du râtelier ─────
        // À quelle distance est son milieu, à plat (m).
        public float Distance(Vector3 monde)
        {
            Vector3 l = transform.InverseTransformPoint(monde);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(l.x) - 0.68f), l.z).magnitude;
        }

        public Vector3 OuVerser(Ray regard)
        {
            Vector3 dessus = DessusDuFoin, p = dessus;
            if (new Plane(transform.up, dessus).Raycast(regard, out float d)) p = regard.GetPoint(Mathf.Min(d, 4f));
            return OuVerser(p);
        }

        public Vector3 OuVerser(Vector3 p)
        {
            Vector3 l = transform.InverseTransformPoint(p);
            l.x = Mathf.Clamp(l.x, -0.68f, 0.68f);
            l.z = 0f;
            if (!paille) { l.y = transform.InverseTransformPoint(DessusDuFoin).y; return transform.TransformPoint(l); }
            Vector3 foin = paille.transform.InverseTransformPoint(transform.TransformPoint(l));
            foin.y = Dessus(foin.x, 0f);
            return paille.transform.TransformPoint(foin);
        }

        // Du foin déposé (brouette, remorque du quad) : les bêtes affamées accourent. Retourne ce qui est entré.
        public float Deposer(Nourriture nourriture, float quantite, float age)
        {
            if (nourriture && nourriture.PourLaTerre) return 0f;
            float depose = contenu.Ajouter(nourriture, quantite, age, CapacitePlace);
            if (depose <= 0f) return 0f;
            Brins(depose);
            FoinDepose?.Invoke();
            return depose;
        }

#if UNITY_EDITOR
        // Debug (menu ⋮ du composant) : en Play, remplit tout de suite ; hors Play, coche « plein au lancement » (le contenu n'existe qu'en jeu).
        [ContextMenu("Debug : remplir le râtelier")]
        void RemplirDebug()
        {
            if (Application.isPlaying)
            {
                RemplirPourEssai();
                return;
            }
            UnityEditor.Undo.RecordObject(this, "Râtelier plein au lancement");
            debugPleinAuLancement = true;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"Râtelier {name} : hors Play, il démarrera plein au lancement (case « Debug Plein Au Lancement » cochée ; enregistre la scène pour la garder).", this);
        }
#endif
    }
}
