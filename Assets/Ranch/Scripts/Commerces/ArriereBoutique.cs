using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // COMMENT LES BÊTES VENDUES VONT AU COMMERCE (2026-12-20, Benjamin : « on livre les bêtes et ensuite comment elles vont au commerce », à
    // l'essai). Payé, le commerçant ouvre le portillon à l'arrière de son enclos (PortillonEnclos) ; les bêtes le suivent à la file
    // (Bovin.SuivreLeConvoi) et entrent une par une dans l'arrière-boutique, juste en face (le 1er chemin, par la rue : 46 s, « un grand détour »).
    // Il referme tout, rentre, emballe et remplit sa vitrine (VitrineBoucherie). Le joueur ne peut pas entrer : « il peut m'enfermer ».
    // Le bâtiment (contre le mur du fond, une porte qui coulisse, une cloison : on ne voit pas la suite) se crée au lancement, aux matériaux de la
    // boutique, comme le bouton du van : la scène n'est pas refaite. Repère : celui de la boutique (Z : de la rue vers le fond).
    public class ArriereBoutique : MonoBehaviour, IOuvrablePnj
    {
        const float DemiLargeur = 3f, Profondeur = 5f, Hauteur = 2.9f, Epaisseur = 0.2f;
        const float PorteBas = 3.1f, PorteHaut = 4.9f, HautPorte = 2.4f, Couloir = 4f;   // la porte et l'axe du couloir, depuis le mur du fond (Z)
        const float EcartFile = 3.2f;      // entre deux bêtes, de centre à centre (m)
        const float TempsMax = 150f;       // garde-fou : le convoi ne dure jamais plus (s)

        Transform porte;
        PortillonEnclos portillon;
        float cote, fond;    // le côté de la porte (±1 en X : vers l'enclos), le mur du fond (Z)
        float ouverture;
        bool voulue;

        // Derrière cette boutique ; null s'il manque ses murs ou l'enclos (les bêtes s'en vont alors comme avant).
        public static ArriereBoutique Creer(Transform boutique, EnclosVente enclos)
        {
            var mur = boutique ? boutique.Find("Mur du fond") : null;
            if (!mur || !enclos) return null;
            var a = new GameObject("Arrière-boutique").AddComponent<ArriereBoutique>();
            a.transform.SetParent(boutique, false);
            a.fond = mur.localPosition.z + mur.localScale.z / 2f;
            a.cote = boutique.InverseTransformPoint(enclos.transform.position).x > 0f ? 1f : -1f;
            a.portillon = PortillonEnclos.Creer(enclos, a.Monde(DemiLargeur, Couloir));
            if (!a.portillon) { Destroy(a.gameObject); return null; }
            a.Construire(Materiau(mur), Materiau(boutique.Find("Toit")), Materiau(boutique.Find("Comptoir")));
            return a;
        }

        static Material Materiau(Transform t) => t && t.TryGetComponent(out Renderer r) ? r.sharedMaterial : null;

        // Un point de l'arrière-boutique : x vers la porte, z depuis le mur du fond.
        Vector3 Local(float x, float y, float z) => new Vector3(cote * x, y, fond + z);
        Vector3 Monde(float x, float z)
        {
            Vector3 p = transform.TransformPoint(Local(x, 0f, z));
            p.y = TerrainJeu.SolOuRoute(p, p.y, null);
            return p;
        }

        void Construire(Material mur, Material toit, Material bois)
        {
            Transform Bloc(string nom, Vector3 p, Vector3 taille, Material m)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.name = nom;
                o.transform.SetParent(transform, false);
                o.transform.localPosition = p;
                o.transform.localScale = taille;
                if (m) o.GetComponent<Renderer>().sharedMaterial = m;
                return o.transform;
            }
            float h = Hauteur / 2f, porteZ = (PorteBas + PorteHaut) / 2f;
            Bloc("Mur du bout", Local(0f, h, Profondeur), new Vector3(DemiLargeur * 2f + Epaisseur, Hauteur, Epaisseur), mur);
            Bloc("Mur opposé", Local(-DemiLargeur, h, Profondeur / 2f), new Vector3(Epaisseur, Hauteur, Profondeur), mur);
            Bloc("Mur avant la porte", Local(DemiLargeur, h, PorteBas / 2f), new Vector3(Epaisseur, Hauteur, PorteBas), mur);
            Bloc("Au-dessus de la porte", Local(DemiLargeur, (Hauteur + HautPorte) / 2f, porteZ), new Vector3(Epaisseur, Hauteur - HautPorte, PorteHaut - PorteBas), mur);
            // la cloison : les bêtes tournent derrière, on ne voit pas la suite
            Bloc("Cloison", Local(DemiLargeur - 1.8f, h, PorteBas - 0.15f), new Vector3(3.6f, Hauteur, 0.12f), mur);
            Bloc("Toit", Local(0f, Hauteur + 0.1f, Profondeur / 2f + 0.1f), new Vector3(DemiLargeur * 2f + 0.6f, 0.2f, Profondeur + 0.4f), toit);
            // LE JOUEUR N'ENTRE PAS : un mur invisible dans l'ouverture (les bêtes y passent sans leur corps, le commerçant reste dehors)
            var barre = new GameObject("Le joueur n'entre pas").AddComponent<BoxCollider>();
            barre.transform.SetParent(transform, false);
            barre.transform.localPosition = Local(DemiLargeur, h, porteZ);
            barre.size = new Vector3(Epaisseur, Hauteur, PorteHaut - PorteBas);
            porte = Bloc("Porte coulissante", Local(DemiLargeur + 0.16f, HautPorte / 2f, porteZ), new Vector3(0.08f, HautPorte, PorteHaut - PorteBas + 0.1f), bois);
            Bloc("Rail", Local(DemiLargeur + 0.16f, HautPorte + 0.08f, PorteBas), new Vector3(0.12f, 0.1f, (PorteHaut - PorteBas) * 2f), bois);
        }

        // ───── La porte (GestePnj : la main du commerçant la fait coulisser) ─────
        public Vector3 Position => porte ? porte.position : transform.position;
        public bool Ouvert => voulue;
        public void OuvrirPar(Vector3 depuis) => voulue = !voulue;
        public Vector3 PointDeMain(Vector3 depuis) => transform.TransformPoint(Local(DemiLargeur + 0.26f, 1.1f, PorteBas + 0.2f - 0.5f * ouverture));

        void Update()
        {
            float but = voulue ? 1f : 0f;
            if (ouverture == but || !porte) return;
            ouverture = Mathf.MoveTowards(ouverture, but, Time.deltaTime / 1.1f);
            float glisse = Mathf.SmoothStep(0f, 1f, ouverture) * (PorteHaut - PorteBas);
            porte.localPosition = Local(DemiLargeur + 0.16f, HautPorte / 2f, (PorteBas + PorteHaut) / 2f - glisse);
        }

        // ───── Le convoi ─────
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Bovin> file = new List<Bovin>();
        Transform meneur;
        bool parti, passage;
        const int AvantPorte = 2;   // le rang du point devant la porte

        public IReadOnlyList<Vector3> Points => points;
        public Transform Meneur => meneur;
        public bool Parti => parti;
        public string Etape { get; private set; } = "";
        // Entre le portillon et la porte, une bête marche avec son corps ; dans un passage étroit, sans.
        public bool Etroit(int rang) => rang != AvantPorte;
        public bool DoitAttendre(int rang) => !parti || (rang > AvantPorte && !passage);

        // Jusqu'où elle peut s'approcher de ce qu'elle suit : celle d'avant, ou le commerçant (la première) ; positif : elle avance.
        public float PlaceDevant(Bovin b)
        {
            int i = file.IndexOf(b);
            for (int j = i - 1; j >= 0; j--)
                if (file[j]) return Vector3.ProjectOnPlane(file[j].transform.position - b.transform.position, Vector3.up).magnitude - EcartFile;
            if (passage || !meneur) return 10f;
            return Vector3.ProjectOnPlane(meneur.position - b.transform.position, Vector3.up).magnitude - 2.5f;
        }

        // Elle est derrière la cloison : c'est fini pour elle.
        public void Rentree(Bovin b)
        {
            file.Remove(b);
            NegociationCommercant.Noter($"{b.Nom} est rentrée dans l'arrière-boutique (encore {file.Count})");
            Destroy(b.gameObject);
        }

        // Le commerçant est libre (payé, dialogue fini) : il va les chercher, les amène, referme. Il reste ensuite devant la porte.
        public IEnumerator Emmener(NegociationCommercant commercant, List<Bovin> vendues)
        {
            meneur = commercant.transform;
            parti = passage = false;
            points.Clear();
            points.Add(portillon.Devant(-3.3f));
            points.Add(portillon.Devant(1.8f));
            points.Add(Monde(DemiLargeur + 1.8f, Couloir));
            points.Add(Monde(-1.4f, Couloir));
            points.Add(Monde(-1.4f, 1.5f));
            Vector3 entree = points[0];
            vendues.RemoveAll(b => !b);
            vendues.Sort((a, b) => (a.transform.position - entree).sqrMagnitude.CompareTo((b.transform.position - entree).sqrMagnitude));
            file.Clear();
            file.AddRange(vendues);
            float debut = Time.time;

            Etape = "va chercher les bêtes dans l'enclos";
            NegociationCommercant.Noter($"{commercant.Nom} va chercher {file.Count} bête(s) dans son enclos");
            Vector3 auPortillon = portillon.Devant(0.9f), versEnclos = portillon.Devant(-1f) - auPortillon;
            yield return Aller(commercant, versEnclos, auPortillon);
            yield return Pousser(commercant);

            Etape = "emmène les bêtes derrière sa boutique";
            parti = true;
            NegociationCommercant.Noter($"{commercant.Nom} a ouvert le portillon, il les emmène");
            Vector3 aCote = Monde(DemiLargeur + 1f, 1.2f), versFile = points[2] - aCote;
            yield return Aller(commercant, Monde(0f, PorteBas) - Monde(1f, PorteBas), Monde(DemiLargeur + 1f, PorteBas + 0.2f));

            Etape = "ouvre la porte";
            yield return Glisser(commercant, true);
            yield return Aller(commercant, versFile, aCote);
            passage = true;
            NegociationCommercant.Noter($"{commercant.Nom} a ouvert : elles entrent");
            Etape = "les fait entrer";
            while (file.Exists(b => b))
            {
                // (garde-fou : une bête coincée ne retient pas le commerçant pour toujours)
                if (Time.time - debut > TempsMax)
                {
                    foreach (var b in file.ToArray()) if (b) { NegociationCommercant.Noter($"{b.Nom} n'est pas arrivée à temps : elle s'en va"); Destroy(b.gameObject); }
                    break;
                }
                yield return new WaitForSeconds(0.2f);
            }
            file.Clear();
            Etape = "referme la porte";
            yield return Glisser(commercant, false);
            yield return Aller(commercant, versEnclos, auPortillon);
            portillon.Fermer();
            while (portillon.Bouge) yield return null;
            passage = parti = false;
            Etape = "";
            NegociationCommercant.Noter($"toutes rentrées en {Time.time - debut:0} s ; {commercant.Nom} referme");
        }

        IEnumerator Pousser(NegociationCommercant commercant)
        {
            var geste = GestePnj.De(commercant.transform);
            if (geste && !DialoguePnj.Parle(commercant.transform))
            {
                geste.Ouvrir(portillon, commercant.transform);
                for (float limite = Time.time + 7f; geste.EnCours && Time.time < limite;) yield return null;
            }
            portillon.OuvrirPar(commercant.transform.position);   // (pas de geste possible : il s'ouvre quand même)
            while (portillon.Bouge) yield return null;
        }

        IEnumerator Glisser(NegociationCommercant commercant, bool ouvrir)
        {
            if (voulue == ouvrir) yield break;
            var geste = GestePnj.De(commercant.transform);
            if (geste && !DialoguePnj.Parle(commercant.transform))
            {
                geste.Ouvrir(this, commercant.transform);
                for (float limite = Time.time + 7f; geste.EnCours && Time.time < limite;) yield return null;
            }
            voulue = ouvrir;   // (pas de geste possible : elle coulisse quand même)
            while (ouverture != (ouvrir ? 1f : 0f)) yield return null;
        }

        // Il y va par ces étapes, sans s'arrêter entre elles, en contournant ce qui gêne ; le joueur lui parle en route : il attend, puis repart.
        static readonly List<Vector3> morceau = new List<Vector3>();
        static IEnumerator Aller(NegociationCommercant commercant, Vector3 face, params Vector3[] etapes)
        {
            var corps = CorpsPnj.De(commercant.transform);
            if (!corps) yield break;
            corps.Courir(false);
            face.y = 0f;
            int suivante = 0;
            for (int essais = 0; essais < 6; essais++)
            {
                while (DialoguePnj.Parle(commercant.transform)) yield return new WaitForSeconds(0.3f);
                var chemin = new List<Vector3>();
                Vector3 depuis = corps.transform.position;
                for (int i = suivante; i < etapes.Length; i++)
                {
                    if (Chemin.Trouver(depuis, etapes[i], 0.3f, new[] { corps.transform }, morceau)) chemin.AddRange(morceau);
                    else chemin.Add(etapes[i]);
                    depuis = etapes[i];
                }
                corps.SuivreChemin(chemin, face);
                yield return null;
                for (float limite = Time.time + 60f; Time.time < limite && !corps.Arrive && !DialoguePnj.Parle(commercant.transform);)
                {
                    if (suivante < etapes.Length - 1 && Loin(corps, etapes[suivante]) < 1.5f) suivante++;
                    yield return new WaitForSeconds(0.1f);
                }
                if (Loin(corps, etapes[etapes.Length - 1]) < 0.8f && !DialoguePnj.Parle(commercant.transform)) yield break;
            }
            NegociationCommercant.Noter($"{commercant.Nom} n'a pas pu aller au bout ({Loin(corps, etapes[etapes.Length - 1]):0.0} m)");
        }

        static float Loin(CorpsPnj corps, Vector3 p) => Vector3.ProjectOnPlane(corps.transform.position - p, Vector3.up).magnitude;
    }
}
