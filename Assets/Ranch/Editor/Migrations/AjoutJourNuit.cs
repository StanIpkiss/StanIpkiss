using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration : le jour et la nuit, le lit, l'écran du bilan et l'heure (provisoire) dans les scènes générées,
    // sans les reconstruire. Ce qui existe déjà n'est pas touché ; un écran du bilan d'une version précédente
    // est remplacé (l'ancien est caché et renommé « (ancienne version) »).
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Ajouter le jour et la nuit aux scènes")]
        public static void AjouterJourNuitAuxScenes() =>
            ModifierScenesGenerees("jour et nuit (réglages : section « Journée » de ReglagesRanch ; soleil, lune et ciel sur l'objet Soleil)", _ =>
            {
                var ajouts = new List<string>();
                var temps = Object.FindAnyObjectByType<Temps>();
                var joueur = Object.FindAnyObjectByType<Joueur>();
                if (!temps || !joueur)
                {
                    Debug.LogWarning("Ranch : pas d'horloge ou pas de joueur dans cette scène, jour et nuit non ajoutés.");
                    return ajouts;
                }
                if (!Object.FindAnyObjectByType<CycleJourNuit>() && ConstruireJourNuit(ChargerOuCreerReglages(), temps))
                {
                    VoirLeCiel(joueur.GetComponentInChildren<Camera>(true));
                    ajouts.Add("jour/nuit");
                }
                var ancienMenu = Object.FindAnyObjectByType<MenuBilanJournee>(FindObjectsInactive.Include);
                var reglagesMenu = ancienMenu ? new SerializedObject(ancienMenu) : null;
                // Un écran d'une version précédente (sans « Continuer » ou sans le temps passé) : remplacé par l'actuel.
                var canvas = CanvasInterface();
                if (canvas && reglagesMenu != null && (!reglagesMenu.FindProperty("boutonContinuer").objectReferenceValue
                                                       || !reglagesMenu.FindProperty("texteJours").objectReferenceValue))
                {
                    var ancienPanneau = reglagesMenu.FindProperty("panneau").objectReferenceValue as GameObject;
                    if (ancienPanneau) MettreDeCote(ancienPanneau);
                    ConstruireEcranBilan(canvas, ancienMenu);
                    ajouts.Add("écran du bilan remplacé");
                }
                if (!ancienMenu)
                {
                    var menuBilan = ConstruireMenuBilan(ChargerOuCreerReglages());
                    if (menuBilan)
                    {
                        foreach (var lit in Object.FindObjectsByType<Lit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                            BrancherLit(lit, temps, menuBilan);
                        ajouts.Add("écran du bilan de la journée");
                    }
                }
                if (!Object.FindAnyObjectByType<Lit>())
                {
                    var poste = Object.FindAnyObjectByType<PosteDeGestion>();
                    if (poste) ConstruireLit(temps, poste.transform.root, LitDansMaison, Quaternion.identity);
                    else ConstruireLit(temps, null, joueur.transform.position + joueur.transform.right * 3f, joueur.transform.rotation);
                    ajouts.Add(poste ? "lit dans la maison" : "lit à côté du joueur");
                }
                if (!Object.FindAnyObjectByType<AffichageHeure>(FindObjectsInactive.Include) && ConstruireAffichageHeure(temps))
                    ajouts.Add("heure en bas à gauche");
                return ajouts;
            });
    }
}
