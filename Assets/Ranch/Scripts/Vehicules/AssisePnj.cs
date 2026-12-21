using UnityEngine;

namespace Ranch
{
    // Un PNJ s'assoit dans un véhicule et en descend (2026-12-21, sorti de HommeDeMain : le camion de l'abattoir s'en sert aussi).
    public static class AssisePnj
    {
        public static void Asseoir(CorpsPnj corps, Transform vehicule, Transform assise, Transform mainGauche, Transform mainDroite)
        {
            var t = corps.transform;
            corps.Arreter();
            corps.enabled = false;
            Colliders(t, false);
            t.SetParent(vehicule, true);
            t.SetPositionAndRotation(assise.position, assise.rotation);
            var pose = t.GetComponent<PoseAssisePnj>();
            if (!pose) pose = t.gameObject.AddComponent<PoseAssisePnj>();
            pose.enabled = false;
            pose.assise = assise;
            pose.mainGauche = mainGauche;
            pose.mainDroite = mainDroite;
            pose.enabled = true;
        }

        public static void SeLever(CorpsPnj corps, Vector3 dehors, Vector3 face)
        {
            var t = corps.transform;
            if (t.TryGetComponent(out PoseAssisePnj pose)) pose.enabled = false;
            t.SetParent(null, true);
            corps.enabled = true;
            corps.Teleporter(dehors, face);
            Colliders(t, true);
        }

        public static void Colliders(Transform pnj, bool oui)
        {
            foreach (var c in pnj.GetComponentsInChildren<Collider>(true)) c.enabled = oui;
        }
    }
}
