#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Ranch.Tests
{
    // Le cheval broute hors du box (2026-10-28, Benjamin : « qu'il puisse manger de l'herbe où il y en a », moins nourrissant que le foin) :
    // sur un sol d'herbe, affamé, il broute sur place, tête baissée, et regagne `faimRegagneeParSeconde` × `partHerbe` par seconde ; sur du sable, rien.
    // Sols : des dalles nommées « Herbe » et « Sable » (SolSonore les reconnaît à leur nom), pas de terrain.
    public class ChevalBroute : Scenario
    {
        public override string Description => "cheval hors du box : broute sur l'herbe (moins vite qu'au foin), pas sur le sable";
        public override float DureeMax => 30f;

        const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;

        public override IEnumerator Jouer(Banc banc)
        {
            Vector3 herbe = Banc.Arene, sable = Banc.Arene + new Vector3(30f, 0f, 0f);
            banc.Boite("Herbe", herbe - Vector3.up * 0.1f, new Vector3(20f, 0.2f, 20f), new Color(0.3f, 0.6f, 0.25f));
            banc.Boite("Sable", sable - Vector3.up * 0.1f, new Vector3(20f, 0.2f, 20f), new Color(0.85f, 0.75f, 0.5f));
            var objet = banc.Poser("Cheval", herbe + Vector3.up * 0.05f);
            var cheval = objet.GetComponent<Cheval>();
            var champFaim = typeof(Cheval).GetField("faim", Prive);
            float parSeconde = (float)typeof(Cheval).GetField("faimRegagneeParSeconde", Prive).GetValue(cheval);
            float part = (float)typeof(Cheval).GetField("partHerbe", Prive).GetValue(cheval);

            // 1. Sur l'herbe, affamé.
            yield return banc.Attendre(1f);
            champFaim.SetValue(cheval, 40f);
            yield return banc.Attendre(1.5f);   // le temps de décider (un essai par seconde au plus)
            banc.Verifier(cheval.EnTrainDeBrouter, "sur l'herbe, affamé, il broute");
            Vector3 depart = objet.transform.position;
            float faimAvant = cheval.Faim, t0 = banc.Temps;
            yield return banc.Attendre(6f);
            float vitesse = (cheval.Faim - faimAvant) / (banc.Temps - t0);
            banc.Mesurer("faim_par_seconde_herbe", vitesse);
            banc.Mesurer("faim_par_seconde_foin", parSeconde);
            banc.Verifier(Mathf.Abs(vitesse - parSeconde * part) < 0.25f * parSeconde * part,
                $"il regagne {vitesse:F2} points/s en broutant (attendu {parSeconde * part:F2} ; au foin {parSeconde:F2})");
            banc.Verifier(cheval.EnTrainDeManger, "la tête baissée (EnTrainDeManger)");
            float bouge = Vector3.ProjectOnPlane(objet.transform.position - depart, Vector3.up).magnitude;
            banc.Mesurer("deplacement_en_broutant_m", bouge);
            banc.Verifier(bouge < 0.3f, $"il broute sur place ({bouge:F2} m)");

            // 2. Sur le sable, affamé : rien.
            objet.transform.position = sable + Vector3.up * 0.05f;
            champFaim.SetValue(cheval, 40f);
            yield return banc.Attendre(4f);
            banc.Verifier(!cheval.EnTrainDeBrouter, "sur le sable, il ne broute pas");
            banc.Mesurer("faim_sur_sable", cheval.Faim);
        }
    }
}
#endif
