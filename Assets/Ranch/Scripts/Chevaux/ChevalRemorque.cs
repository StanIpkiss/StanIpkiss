using UnityEngine;

namespace Ranch
{
    // LE CHEVAL DANS LA REMORQUE (2026-12-02, Benjamin : « je ne peux pas vendre un cheval, il lui faut une remorque ; on peut le faire avec
    // une remorque simple ? ») : la remorque à bétail (Remorque) prend aussi un cheval, une place par cheval.
    //  - le joueur le mène à la longe, vise la remorque : « Faire monter … dans la remorque » ; la longe est détachée (il la garde en main) ;
    //  - dedans, il ne bouge plus (son corps est coupé), il a faim et soif comme ailleurs ; on ne le monte pas ;
    //  - on le vise : « Faire descendre … » : il descend à côté de la remorque, libre (son licol sur le dos : la longe se rattache) ;
    //  - l'acheteur de chevaux le voit dans la remorque garée près de lui : il se vend sans descendre.
    // Sauvegarde : un cheval laissé dans la remorque revient au chargement debout à côté d'elle (l'état « dans la remorque » n'est pas sauvé).
    public partial class Cheval
    {
        public Remorque Remorque { get; private set; }
        public bool DansRemorque => Remorque;

        public void MonterDans(Remorque remorque, Transform place)
        {
            if (Longe) Longe.Detacher();
            Pilote = false;
            PiloteAvance = false;
            vitesse = 0f;
            Remorque = remorque;
            if (corps) corps.enabled = false;
            transform.SetParent(place, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void DescendreA(Vector3 position, Quaternion rotation)
        {
            Remorque = null;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            if (corps) corps.enabled = true;
            PoserAuSol();
        }

        // Pour la sauvegarde : où il sera remis (à côté de la remorque, au sol).
        Vector3 PlaceHorsRemorque => Remorque ? Remorque.PlaceDescenteCheval(this) : transform.position;
    }
}
