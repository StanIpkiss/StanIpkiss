using UnityEngine;

namespace Ranch
{
    // Le vol de la fiche du cheval (Benjamin, 2026-11-05 : « la pancarte vient au joueur ») : quand on la prend, elle quitte sa place sur le mur ou la clôture, se retourne et arrive
    // devant la caméra ; quand on la raccroche, elle y retourne. Ensuite elle flotte doucement, comme portée à deux mains. Sur le canvas de la fiche, qui reste actif pendant le retour
    // (la planche en main, elle, est déjà éteinte). Tard dans l'image : la caméra a fini de bouger (Pancarte).
    [DefaultExecutionOrder(1000)]
    public class VolPancarte : MonoBehaviour
    {
        const float DureeAller = 0.5f, DureeRetour = 0.4f;
        // De combien elle s'élève en route : elle ne glisse pas tout droit.
        const float HauteurArc = 0.05f;
        // La largeur du panneau accroché, en mètres, et un peu devant lui pour ne pas se confondre avec le mur.
        const float LargeurPanneau = 0.55f, DevantPanneau = 0.03f;

        Transform cameraJoueur, panneau;
        float distance, inclinaison, echelle, echelleDepart, part;
        System.Action fini;

        public bool Rentre { get; private set; }

        // La fiche part du panneau vers la caméra. Si elle était en train de rentrer, elle repart d'où elle est.
        public void Aller(Transform laCamera, Transform lePanneau, float saDistance, float sonInclinaison, float sonEchelle, float largeurFiche)
        {
            Finir();
            cameraJoueur = laCamera;
            panneau = lePanneau;
            distance = saDistance;
            inclinaison = sonInclinaison;
            echelle = sonEchelle;
            echelleDepart = LargeurPanneau / largeurFiche;
            if (!gameObject.activeSelf) part = 0f;
            Rentre = false;
            Appliquer();
        }

        // Elle retourne sur son panneau ; `alors` est appelé à l'arrivée (le panneau réapparaît).
        public void Rentrer(System.Action alors)
        {
            Rentre = true;
            fini = alors;
        }

        void Finir()
        {
            var action = fini;
            fini = null;
            action?.Invoke();
        }

        void LateUpdate()
        {
            if (!cameraJoueur) return;
            part = Mathf.MoveTowards(part, Rentre ? 0f : 1f, Time.deltaTime / (Rentre ? DureeRetour : DureeAller));
            if (Rentre && (part <= 0f || !panneau))
            {
                Rentre = false;
                gameObject.SetActive(false);
                Finir();
                return;
            }
            Appliquer();
        }

        void Appliquer()
        {
            float t = Time.time;
            var enLecture = cameraJoueur.TransformPoint(new Vector3(Mathf.Sin(t * 0.7f) * 0.002f, Mathf.Sin(t * 1.4f) * 0.003f, distance));
            var regardLecture = cameraJoueur.rotation * Quaternion.Euler(inclinaison, 0f, 0f);
            if (!panneau || part >= 1f)
            {
                transform.SetPositionAndRotation(enLecture, regardLecture);
                transform.localScale = Vector3.one * echelle;
                return;
            }
            float s = Mathf.SmoothStep(0f, 1f, part);
            // Un canvas se lit par-derrière son axe : retourné, il présente la face du panneau.
            var surPanneau = panneau.position + panneau.forward * DevantPanneau;
            var regardPanneau = panneau.rotation * Quaternion.Euler(0f, 180f, 0f);
            transform.SetPositionAndRotation(Vector3.Lerp(surPanneau, enLecture, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * HauteurArc), Quaternion.Slerp(regardPanneau, regardLecture, s));
            transform.localScale = Vector3.one * Mathf.Lerp(echelleDepart, echelle, s);
        }
    }
}
