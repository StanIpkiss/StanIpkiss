using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Les équipements que porte le cheval (le licol ; plus tard la selle…). Chaque pièce est faite sous Blender sur le MÊME squelette que le cheval
    // (EquipementsCheval.blend, Docs/Chevaux.md « Équipement ») et rangée en prefab : ses maillages sont branchés sur les os du modèle animé par leur nom (elle suit
    // la tête, la mâchoire… exactement comme la peau), et ses points d'accroche (les vides « Attache_… », enfants d'un os dans la pièce) passent sur l'os du même nom
    // du cheval. Le squelette propre à la pièce ne sert plus : il est caché.
    // Les pièces de `pieces` sont posées au lancement ; d'autres se posent en jeu (Equiper : le licol, après son mini-jeu). Ajouté tout seul au cheval qui en a besoin.
    public class EquipementCheval : MonoBehaviour
    {
        [Tooltip("Les pièces portées dès le lancement (prefabs de Prefabs/Chevaux/Equipements).")]
        [SerializeField] GameObject[] pieces;

        readonly Dictionary<string, Transform> attaches = new Dictionary<string, Transform>();
        readonly List<GameObject> portees = new List<GameObject>();
        Dictionary<string, Transform> os;
        Transform modele;

        // Un point d'accroche d'une pièce portée (« Attache_Clip_G »…) : il suit l'os du cheval. Null : aucune pièce ne l'a.
        public Transform Attache(string nom) => attaches.TryGetValue(nom, out var t) && t ? t : null;
        public IReadOnlyCollection<string> NomsDesAttaches => attaches.Keys;
        // Porte-t-il cette pièce (nom du prefab) ?
        public bool Porte(string nomPiece) => Piece(nomPiece);
        public GameObject Piece(string nomPiece) => portees.Find(p => p && p.name == nomPiece);
        // Un os du modèle animé, par son nom (« head »…).
        public Transform Os(string nom) => Preparer() && os.TryGetValue(nom, out var t) ? t : null;

        void Start()
        {
            if (pieces == null) return;
            foreach (var prefab in pieces)
                if (prefab && !Porte(prefab.name)) Equiper(prefab);
        }

        // Les os du modèle animé (celui que pilote ChevalAnimation : le premier Animator sous le cheval), lus une fois.
        bool Preparer()
        {
            if (os != null) return true;
            var animator = GetComponentInChildren<Animator>();
            if (!animator)
            {
                Debug.LogWarning("Ranch : EquipementCheval ne trouve pas le modèle animé du cheval : rien n'est posé.", this);
                return false;
            }
            modele = animator.transform;
            os = new Dictionary<string, Transform>();
            foreach (var t in modele.GetComponentsInChildren<Transform>(true))
                if (!os.ContainsKey(t.name)) os[t.name] = t;
            return true;
        }

        // Pose cette pièce sur le cheval (déjà portée : rend celle qui est là).
        public GameObject Equiper(GameObject prefab)
        {
            if (!prefab || !Preparer()) return null;
            var deja = Piece(prefab.name);
            if (deja) return deja;
            var piece = Instantiate(prefab, modele, false);
            piece.name = prefab.name;
            piece.transform.localPosition = Vector3.zero;
            piece.transform.localRotation = Quaternion.identity;
            piece.transform.localScale = Vector3.one;
            portees.Add(piece);
            // L'Animator de l'import (FBX importé avec son squelette) ne sert pas : ce sont les os du cheval qui bougent la pièce.
            foreach (var animateur in piece.GetComponentsInChildren<Animator>(true)) Destroy(animateur);

            // Les maillages : chaque os de la pièce remplacé par celui du cheval qui porte le même nom (mêmes os, même pose de repos : les poses de liaison
            // du FBX restent justes).
            Transform squeletteDeLaPiece = null;
            foreach (var peau in piece.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var liste = peau.bones;
                for (int i = 0; i < liste.Length; i++)
                    if (liste[i] && os.TryGetValue(liste[i].name, out var t)) liste[i] = t;
                peau.bones = liste;
                if (peau.rootBone)
                {
                    if (!squeletteDeLaPiece) squeletteDeLaPiece = RacineDuSquelette(peau.rootBone, piece.transform);
                    if (os.TryGetValue(peau.rootBone.name, out var racine)) peau.rootBone = racine;
                }
                // La tête bouge beaucoup (broute, cabre) : la boîte suit la pose plutôt que d'être figée sur la pose de repos.
                peau.updateWhenOffscreen = true;
            }

            // Les points d'accroche : même place par rapport au même os, mais sur l'os du cheval.
            var vides = new List<Transform>();
            foreach (var t in piece.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Attache_")) vides.Add(t);
            foreach (var t in vides)
            {
                if (t.parent && os.TryGetValue(t.parent.name, out var osDuCheval))
                {
                    Vector3 p = t.localPosition, s = t.localScale;
                    Quaternion r = t.localRotation;
                    t.SetParent(osDuCheval, false);
                    t.localPosition = p;
                    t.localRotation = r;
                    t.localScale = s;
                }
                attaches[t.name] = t;
                origineDesAttaches[t] = piece;
            }
            if (squeletteDeLaPiece) squeletteDeLaPiece.gameObject.SetActive(false);
            return piece;
        }

        // Retire cette pièce, avec ses points d'accroche (qui avaient quitté la pièce pour les os du cheval).
        public void Retirer(string nomPiece)
        {
            var piece = Piece(nomPiece);
            if (!piece) return;
            var aRetirer = new List<string>();
            foreach (var kv in attaches)
                if (!kv.Value || (origineDesAttaches.TryGetValue(kv.Value, out var p) && p == piece)) aRetirer.Add(kv.Key);
            foreach (var nom in aRetirer)
            {
                var t = attaches[nom];
                if (t)
                {
                    origineDesAttaches.Remove(t);
                    Destroy(t.gameObject);
                }
                attaches.Remove(nom);
            }
            portees.Remove(piece);
            Destroy(piece);
        }

        // La pièce d'où vient chaque point d'accroche.
        readonly Dictionary<Transform, GameObject> origineDesAttaches = new Dictionary<Transform, GameObject>();

        // Le nœud du squelette de la pièce (l'ancêtre de la racine des os, juste sous la pièce).
        static Transform RacineDuSquelette(Transform os, Transform piece)
        {
            var t = os;
            while (t.parent && t.parent != piece) t = t.parent;
            return t.parent == piece ? t : null;
        }
    }
}
