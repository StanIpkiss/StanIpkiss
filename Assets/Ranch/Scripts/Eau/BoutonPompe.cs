using UnityEngine;

namespace Ranch
{
    // Les boutons de la pompe sur la voiture citerne : Marche (vert) la lance, Arrêt (rouge) la coupe.
    // Elle pompe selon où est le tuyau : depuis la source, ou vers la citerne d'un abreuvoir.
    // Le bouton de l'état en cours s'allume.
    public class BoutonPompe : MonoBehaviour, IInteractif
    {
        [SerializeField] Citerne citerne;
        [Tooltip("Coché : le bouton Marche. Décoché : le bouton Arrêt.")]
        [SerializeField] bool marche;
        [SerializeField] Color couleurEteint = new Color(0.25f, 0.25f, 0.25f);
        [SerializeField] Color couleurAllume = Color.green;

        Renderer rendu;
        MaterialPropertyBlock proprietes;

        void Awake()
        {
            rendu = GetComponent<Renderer>();
            proprietes = new MaterialPropertyBlock();
        }

        void Update()
        {
            if (!rendu) return;
            bool allume = citerne.PompeEnMarche == marche;
            rendu.GetPropertyBlock(proprietes);
            proprietes.SetColor("_BaseColor", allume ? couleurAllume : couleurEteint);
            rendu.SetPropertyBlock(proprietes);
        }

        public string Decrire(Mains mains, out bool peutAgir)
        {
            // Les niveaux se lisent sur les jauges (voiture, abreuvoir) : pas de chiffres ici.
            if (marche)
            {
                peutAgir = !citerne.PompeEnMarche && citerne.PeutPomper;
                // Tuyau dans la citerne d'un abreuvoir : la pompe la remplit.
                var abreuvoir = citerne.AbreuvoirBranche;
                if (abreuvoir)
                {
                    if (abreuvoir.CiternePleine) return "La citerne de l'abreuvoir est pleine";
                    if (citerne.EstVide) return "La voiture citerne est vide";
                    return citerne.PompeEnMarche
                        ? "La pompe tourne : la citerne de l'abreuvoir se remplit…"
                        : "Marche : remplir la citerne de l'abreuvoir";
                }
                if (citerne.EstPleine) return "Citerne pleine";
                if (citerne.PompeEnMarche)
                    return citerne.Tuyau && citerne.Tuyau.DansSource
                        ? "La pompe tourne : la citerne se remplit…"
                        : "La pompe tourne à vide : mets le tuyau dans la source";
                return citerne.Tuyau && citerne.Tuyau.DansSource
                    ? "Marche : pomper l'eau"
                    : "Marche : pomper l'eau — le tuyau n'est pas dans la source";
            }
            peutAgir = citerne.PompeEnMarche;
            return citerne.PompeEnMarche ? "Arrêt : couper la pompe" : "Pompe arrêtée";
        }

        public void Interagir(Mains mains) => citerne.Pompe(marche);
    }
}
