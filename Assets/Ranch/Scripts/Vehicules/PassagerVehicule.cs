using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN PNJ PASSAGER D'UN VÉHICULE (2026-11-27, Benjamin : « on peut proposer à l'employé de l'emmener au terrain ; une fois au terrain,
    // le PNJ descend de la voiture et va à son poste » ; Docs/Vehicules.md, Docs/Employes.md). La base commune : où est la place du
    // passager (le volant mis en miroir), sa portière, l'asseoir (portière ouverte, pose assise des PNJ conducteurs, il suit la carrosserie,
    // portière refermée) et le relever à côté de sa portière. Même façon que Stanley dans le tutoriel (EtapeEnCamionnette, pas retouchée).
    public class PassagerVehicule
    {
        // Le bassin du passager depuis le volant mis en miroir (repère du véhicule) : comme le PNJ conducteur et Stanley.
        static readonly Vector3 BassinDepuisVolant = new Vector3(0f, -0.38f, -0.55f);

        public readonly Vehicule vehicule;
        readonly Transform pnj;
        Transform parentAvant;
        PoseAssisePnj pose;
        CorpsPnj corpsCoupe;
        readonly List<Collider> collidersCoupes = new List<Collider>();
        public bool Assis { get; private set; }

        public PassagerVehicule(Vehicule vehicule, Transform pnj)
        {
            this.vehicule = vehicule;
            this.pnj = pnj;
        }

        // Un véhicule qui a une place passager : un volant (pick-up, voitures), pas le quad.
        public static bool APlacePassager(Vehicule v) => v && !(v is Quad) && Volant(v);

        static Transform Volant(Vehicule v)
        {
            foreach (var t in v.GetComponentsInChildren<Transform>(true))
                if (t.name == "SteeringWheel") return t;
            return null;
        }

        // Le repère du bassin côté passager, accroché à la carrosserie posée sur la route (null : pas de volant).
        public static Transform Assise(Vehicule v)
        {
            if (!v) return null;
            var sol = v.GetComponent<RouesAuSol>();
            var parent = sol && sol.Modele ? sol.Modele : v.transform;
            var deja = parent.Find("AssisePassager");
            if (deja) return deja;
            var volant = Volant(v);
            if (!volant) return null;
            var t = v.transform;
            Vector3 local = t.InverseTransformPoint(volant.position);
            local.x = -local.x;
            var assise = new GameObject("AssisePassager").transform;
            assise.SetParent(parent, true);
            assise.SetPositionAndRotation(t.TransformPoint(local) + t.TransformVector(BassinDepuisVolant), Quaternion.LookRotation(t.forward));
            return assise;
        }

        // La portière passager : une pièce ouvrante qui n'est pas celle du conducteur, sur le côté droit (null : pas de portière).
        public static PieceOuvrante Portiere(Vehicule v)
        {
            if (!v) return null;
            foreach (var p in v.GetComponentsInChildren<PieceOuvrante>(true))
                if (!p.Entree && v.transform.InverseTransformPoint(p.transform.position).x > 0.3f) return p;
            return null;
        }

        // Où le passager se tient pour monter ou en descendant : dehors, à côté de sa portière, au sol.
        public static Vector3 Dehors(Vehicule v)
        {
            var t = v.transform;
            var assise = Assise(v);
            float z = assise ? t.InverseTransformPoint(assise.position).z : 0f;
            float largeur = 1.1f;
            var corps = v.Corps as CharacterController;
            if (corps) largeur = corps.radius + 0.6f;
            var point = t.TransformPoint(new Vector3(largeur + 0.4f, 0f, z));
            if (Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out var sol, 8f, ~0, QueryTriggerInteraction.Ignore) && !sol.collider.transform.IsChildOf(t))
                point.y = sol.point.y;
            else point.y = t.position.y;
            return point;
        }

        // Il monte : portière ouverte (le temps de l'ouvrir), assis, portière refermée. À lancer en coroutine.
        public System.Collections.IEnumerator Monter()
        {
            if (Assis || !vehicule) yield break;
            var assise = Assise(vehicule);
            if (!assise) yield break;
            var porte = Portiere(vehicule);
            if (porte)
            {
                porte.Ouvrir();
                yield return new WaitForSeconds(porte.Duree * 0.85f);
            }
            collidersCoupes.Clear();
            foreach (var c in pnj.GetComponentsInChildren<Collider>())
                if (c.enabled) { c.enabled = false; collidersCoupes.Add(c); }
            corpsCoupe = pnj.GetComponentInChildren<CorpsPnj>();
            if (corpsCoupe && corpsCoupe.enabled) { corpsCoupe.Arreter(); corpsCoupe.enabled = false; } else corpsCoupe = null;
            parentAvant = pnj.parent;
            pnj.SetParent(assise.parent, true);
            var animator = pnj.GetComponentInChildren<Animator>();
            if (animator && animator.isHuman)
            {
                pnj.SetPositionAndRotation(assise.position, assise.rotation);
                pose = pnj.GetComponent<PoseAssisePnj>();
                if (!pose) pose = pnj.gameObject.AddComponent<PoseAssisePnj>();
                pose.assise = assise;
                pose.mainGauche = pose.mainDroite = null;
                pose.enabled = true;
            }
            else pnj.SetPositionAndRotation(assise.position - Vector3.up * 0.9f, assise.rotation);   // sans squelette : enfoncé dans le siège
            Assis = true;
            if (porte) porte.FermerDoucement();
        }

        // Il descend : portière ouverte, debout dehors à côté d'elle, son corps et ses colliders rendus ; la portière se referme.
        public System.Collections.IEnumerator Descendre()
        {
            if (!Assis) yield break;
            var porte = vehicule ? Portiere(vehicule) : null;
            if (porte)
            {
                porte.Ouvrir();
                yield return new WaitForSeconds(porte.Duree * 0.85f);
            }
            Lever();
            if (porte)
            {
                yield return new WaitForSeconds(0.6f);
                if (porte) porte.FermerDoucement();
            }
        }

        // Debout tout de suite (le véhicule a disparu, une sauvegarde rechargée…), à côté de la portière.
        public void Lever()
        {
            if (!Assis) return;
            Assis = false;
            if (pose) pose.enabled = false;
            pnj.SetParent(parentAvant, true);
            Vector3 dehors = vehicule ? Dehors(vehicule) : pnj.position;
            Vector3 face = vehicule ? vehicule.transform.right : pnj.forward;
            face.y = 0f;
            foreach (var c in collidersCoupes) if (c) c.enabled = true;
            collidersCoupes.Clear();
            if (corpsCoupe)
            {
                corpsCoupe.enabled = true;
                corpsCoupe.Teleporter(dehors, face);
            }
            else pnj.SetPositionAndRotation(dehors, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
            corpsCoupe = null;
        }
    }
}
