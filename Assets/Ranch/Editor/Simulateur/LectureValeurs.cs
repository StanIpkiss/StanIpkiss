using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur.Simulation
{
    // Recopie dans ValeursJeu les valeurs réelles du jeu : l'asset ReglagesRanch, les prefabs (contenances, temps de
    // remplissage, réglages de la poule et du bœuf) et les fiches de nourriture. Ce qui manque garde la valeur du code
    // et est signalé dans « manques ».
    public static class LectureValeurs
    {
        public static ValeursJeu Lire(List<string> manques)
        {
            var v = new ValeursJeu();
            var r = Charger<ReglagesRanch>("t:ReglagesRanch");
            if (!r)
            {
                manques.Add("ReglagesRanch introuvable : valeurs du code pour tout ce qui en vient");
                return v;
            }

            // Journée, argent, employés.
            v.minutesParJour = r.minutesParJour;
            v.heureDepart = r.heureDepart;
            v.heureReveil = r.heureReveil;
            v.heureDebutTravail = r.heureDebutTravail;
            v.heureFinTravail = r.heureFinTravail;
            v.argentDepart = r.argentDepart;
            v.salaireEmploye = r.salaireEmploye;
            v.stocksMaxSoigneur = r.stocksMaxSoigneur;
            v.poulaillersMaxRamasseur = r.poulaillersMaxRamasseur;
            v.seuilEauEmploye = r.seuilAbreuvoirEmploye;
            v.seuilRatelierEmploye = r.seuilRatelierEmploye;
            v.seuilMangeoireEmploye = r.seuilMangeoireEmploye;
            v.grainesParSecondeEmploye = r.grainesParSecondeEmploye;
            v.secondesParOeufEmploye = r.secondesParOeufEmploye;

            // Prix.
            v.prixBonbonne = r.prixBonbonne;
            v.prixCiterne = r.prixCiterne;
            v.prixAbreuvoirSimple = r.prixAbreuvoirSimple;
            v.prixAbreuvoirDouble = r.prixAbreuvoirDouble;
            v.prixBrouetteMoyenne = r.prixBrouetteMoyenne;
            v.prixQuad = r.prixQuad;
            v.prixGrandRatelier = r.prixGrandRatelier;
            v.prixPanier = r.prixPanier;
            v.prixOeuf = r.prixOeuf;
            v.prixStockFoin = r.prixStockFoin;
            v.foinParAchat = r.foinParAchat;
            v.prixAbreuvoirsPoules = (int[])r.prixAbreuvoirsPoules.Clone();
            v.prixMangeoires = (int[])r.prixMangeoires.Clone();
            v.eauAbreuvoirsPoules = Contenances(r.abreuvoirsPoules, a => a.Capacite, v.eauAbreuvoirsPoules, "abreuvoirs de poulailler", manques);
            v.grainesMangeoires = Contenances(r.mangeoires, m => m.Contenance, v.grainesMangeoires, "mangeoires", manques);
            if (r.sacsGraines.Length > 0)
            {
                v.kgSacs = new float[r.sacsGraines.Length];
                for (int i = 0; i < r.sacsGraines.Length; i++) v.kgSacs[i] = r.sacsGraines[i] ? r.sacsGraines[i].Contenance : 0f;
                v.prixSacs = (int[])r.prixSacsGraines.Clone();
            }
            else manques.Add("sacs de graines (réglages) : 5, 10 et 20 kg du code");
            v.terrainsMax = r.terrainsMaxNiveau1;
            v.prixTerrains = new int[r.niveauxTerrain.Length];
            v.betesTerrains = new int[r.niveauxTerrain.Length];
            for (int i = 0; i < r.niveauxTerrain.Length; i++)
            {
                v.prixTerrains[i] = r.niveauxTerrain[i].prix;
                v.betesTerrains[i] = r.niveauxTerrain[i].maxBetes;
            }

            // Bœuf, herbe, foin, vente, qualité.
            v.multiplicateurPrisePoids = r.multiplicateurPrisePoids;
            v.perteSante = r.perteSante;
            v.secondesPerteUne = r.secondesPerteUneJaugeVide;
            v.secondesPerteDeux = r.secondesPerteDeuxJaugesVides;
            v.gainSante = r.gainSanteParMinute;
            v.seuilBienNourri = r.seuilBienNourri;
            v.soifDepart = r.soifDepart;
            v.faimDepart = r.faimDepart;
            v.santeDepart = r.santeDepart;
            v.multiplicateurCroissanceVeau = r.multiplicateurCroissanceVeau;
            v.secondesParMois = r.secondesParMois;
            v.seuilSoif = r.seuilSoif;
            v.seuilFaim = r.seuilFaim;
            v.soifRegagneeParSeconde = r.soifRegagneeParSeconde;
            v.faimRegagneeParSeconde = r.faimRegagneeParSeconde;
            v.eauParPointDeSoifBovin = r.eauParPointDeSoif;
            v.stockGrangeDepart = r.stockDepart;
            v.repousseSeulementSansBetes = r.repousseSeulementSansBetes;
            v.herbeMax = r.herbeMax;
            v.herbeDepart = r.herbeDepart;
            v.minutesEpuisementHerbe = r.minutesEpuisementHerbe;
            v.minutesRepousseHerbe = r.minutesRepousseHerbe;
            v.betesReference = r.betesReference;
            v.paliers = new PalierBoucher[r.paliersBoucher.Length];
            for (int i = 0; i < r.paliersBoucher.Length; i++)
            {
                var pal = r.paliersBoucher[i];
                v.paliers[i] = new PalierBoucher(pal.nom, pal.santeMin, pal.poidsMin, pal.ageMois.x, pal.ageMois.y, (int)pal.qualiteMin, pal.multiplicateur);
            }
            v.qualiteExcellent = r.qualiteElevageExcellent;
            v.qualiteBon = r.qualiteElevageBon;
            v.qualiteMoyen = r.qualiteElevageMoyen;

            // Nourritures.
            v.herbe = LireAliment(r, "Herbe", v.herbe, manques);
            v.foinFaible = LireAliment(r, "FoinFaible", v.foinFaible, manques);
            v.foinMoyen = LireAliment(r, "FoinMoyen", v.foinMoyen, manques);
            v.foinEleve = LireAliment(r, "FoinEleve", v.foinEleve, manques);
            v.graines = LireAliment(r, "Graines", v.graines, manques);

            // Prefabs : eau.
            var seau = Prefab<Seau>("Seau", manques);
            v.contenanceSeau = Champ(seau, "contenance", v.contenanceSeau);
            v.tempsRemplissageSeau = Champ(seau, "tempsRemplissage", v.tempsRemplissageSeau);
            var bonbonne = Prefab<Bonbonne>("Bonbonne", manques);
            v.contenanceBonbonne = Champ(bonbonne, "contenance", v.contenanceBonbonne);
            v.tempsRemplissageBonbonne = Champ(bonbonne, "tempsRemplissage", v.tempsRemplissageBonbonne);
            var abreuvoir = Prefab<Abreuvoir>("AbreuvoirSimple", manques);
            v.eauAbreuvoirSimple = Champ(abreuvoir, "contenance", v.eauAbreuvoirSimple);
            v.tempsRemplissageAbreuvoir = Champ(abreuvoir, "tempsRemplissage", v.tempsRemplissageAbreuvoir);
            v.debitVersement = Champ(abreuvoir ? abreuvoir.GetComponent<Versement>() : null, "debitMax", v.debitVersement);
            v.eauAbreuvoirDouble = Champ(Prefab<Abreuvoir>("AbreuvoirDouble", manques), "contenance", v.eauAbreuvoirDouble);
            var citerne = Prefab<Citerne>("VoitureCiterne", manques);
            v.contenanceCiterne = Champ(citerne, "contenance", v.contenanceCiterne);
            v.tempsRemplissageCiterne = Champ(citerne, "tempsRemplissage", v.tempsRemplissageCiterne);
            v.tempsVidageCiterne = Champ(citerne, "tempsVidage", v.tempsVidageCiterne);

            // Prefabs : foin.
            var ratelier = Prefab<Ratelier>("Ratelier", manques);
            if (ratelier)
            {
                v.ratelierPetit = ratelier.ContenancePetit;
                v.ratelierGrand = ratelier.ContenanceGrand;
            }
            var brouette = Prefab<Brouette>("Brouette", manques);
            if (brouette)
            {
                v.brouetteSimple = brouette.ContenanceSimple;
                v.brouetteMoyenne = brouette.ContenanceMoyenne;
            }
            var quad = Prefab<QuadFoin>("Quad", manques);
            v.quad = Champ(quad, "contenance", v.quad);
            v.tempsRemplissageQuad = Champ(quad, "tempsRemplissage", v.tempsRemplissageQuad);
            v.tempsVidageQuad = Champ(quad, "tempsVidage", v.tempsVidageQuad);
            var grange = Prefab<Grange>("Grange", manques);
            v.grange = Champ(grange, "contenance", v.grange);
            v.tempsRemplissageGrange = Champ(grange, "tempsRemplissage", v.tempsRemplissageGrange);

            // Prefabs : poulaillers, panier, mangeoire.
            string[] poulaillers = { "PoulaillerPetit", "PoulaillerMoyen", "PoulaillerGrand" };
            for (int i = 0; i < poulaillers.Length; i++)
            {
                var poulailler = Prefab<Poulailler>(poulaillers[i], manques);
                if (!poulailler) continue;
                var objet = new SerializedObject(poulailler);
                var nids = objet.FindProperty("nids");
                if (nids != null && nids.isArray) v.nidsPoulaillers[i] = nids.arraySize;
                int max = (int)Champ(poulailler, "maxPoules", 0f);
                v.maxPoulesPoulaillers[i] = max > 0 ? max : v.nidsPoulaillers[i];
                v.oeufsParNid = (int)Champ(poulailler, "oeufsParNid", v.oeufsParNid);
            }
            var panier = Prefab<Panier>("Panier", manques);
            if (panier) v.contenancePanier = panier.Contenance;
            var mangeoire = Prefab<RemplissageMangeoire>("Mangeoire", manques);
            v.debitVerserGraines = Champ(mangeoire, "debitMax", v.debitVerserGraines);

            // Prefab : la poule.
            var poule = Prefab<Poule>("Poule", manques);
            if (poule)
            {
                v.poidsPoule = Champ(poule, "poidsMaxAdulte", v.poidsPoule);
                v.kgParMinutePoule = Champ(poule, "kgParMinute", v.kgParMinutePoule);
                v.secondesFaimPoule = Champ(poule, "secondesFaimPleineAVide", v.secondesFaimPoule);
                v.seuilFaimPoule = Champ(poule, "seuilFaim", v.seuilFaimPoule);
                v.secondesPourManger = Champ(poule, "secondesPourManger", v.secondesPourManger);
                v.secondesSoifPoule = Champ(poule, "secondesSoifPleineAVide", v.secondesSoifPoule);
                v.seuilSoifPoule = Champ(poule, "seuilSoif", v.seuilSoifPoule);
                v.secondesPourBoire = Champ(poule, "secondesPourBoire", v.secondesPourBoire);
                v.eauParPointDeSoifPoule = Champ(poule, "eauParPointDeSoif", v.eauParPointDeSoifPoule);
                v.seuilBienNourriPoule = Champ(poule, "seuilBienNourri", v.seuilBienNourriPoule);
                v.perteSantePoule = Champ(poule, "perteSante", v.perteSantePoule);
                v.secondesPerteUnePoule = Champ(poule, "secondesPerteUneJaugeVide", v.secondesPerteUnePoule);
                v.secondesPerteDeuxPoule = Champ(poule, "secondesPerteDeuxJaugesVides", v.secondesPerteDeuxPoule);
                v.gainSantePoule = Champ(poule, "gainSanteParMinute", v.gainSantePoule);
                v.minutesEntrePontes = Champ(poule, "minutesEntrePontes", v.minutesEntrePontes);
            }

            // Prefabs : la vache (réglages de la bête) et le taureau (poids max et appétit, par rapport à la vache).
            var vache = Prefab<Bovin>("Vache", manques);
            var taureau = Prefab<Bovin>("Taureau", manques);
            v.secondesSoifBovin = Champ(vache, "secondesSoifPleineAVide", v.secondesSoifBovin);
            v.secondesFaimBovin = Champ(vache, "secondesFaimPleineAVide", v.secondesFaimBovin);
            v.poidsDepart = Champ(vache, "poidsAdulteDepart", v.poidsDepart);
            v.poidsNaissance = Champ(vache, "poidsNaissance", v.poidsNaissance);
            v.minutesCroissance = Champ(vache, "minutesCroissance", v.minutesCroissance);
            v.minutesGestation = Champ(vache, "minutesGestation", v.minutesGestation);
            v.minutesReposApresNaissance = Champ(vache, "minutesRepos", v.minutesReposApresNaissance);
            v.kgFoinParMinute = Champ(vache, "kgFoinParMinute", v.kgFoinParMinute);
            v.poidsMaxVache = Champ(vache, "poidsMax", v.poidsMaxVache);
            v.poidsMaxTaureau = Champ(taureau, "poidsMax", v.poidsMaxTaureau);
            var veau = Prefab<Veau>("Veau", manques);
            v.prixVeauFemelle = (int)Champ(veau, "prixAchatFemelle", v.prixVeauFemelle);
            v.prixVeauMale = (int)Champ(veau, "prixAchatMale", v.prixVeauMale);
            v.prixVacheAdulte = (int)Champ(vache, "prixAchatAdulte", v.prixVacheAdulte);
            v.prixTaureauAdulte = (int)Champ(taureau, "prixAchatAdulte", v.prixTaureauAdulte);
            v.abattoirKgVache = Champ(vache, "prixKgAbattoir", v.abattoirKgVache);
            v.abattoirKgTaureau = Champ(taureau, "prixKgAbattoir", v.abattoirKgTaureau);
            v.boucherKgVache = Champ(vache, "prixKgBoucher", v.boucherKgVache);
            v.boucherKgTaureau = Champ(taureau, "prixKgBoucher", v.boucherKgTaureau);
            v.faimVache = 1f;
            v.faimTaureau = Champ(vache, "secondesFaimPleineAVide", v.secondesFaimBovin)
                            / Mathf.Max(1f, Champ(taureau, "secondesFaimPleineAVide", v.secondesFaimBovin));
            return v;
        }

        static T Charger<T>(string filtre) where T : Object
        {
            foreach (var guid in AssetDatabase.FindAssets(filtre))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset) return asset;
            }
            return null;
        }

        // Le composant T du prefab qui porte exactement ce nom, dans Assets/Ranch/Prefabs (n'importe quel sous-dossier).
        static T Prefab<T>(string nom, List<string> manques) where T : Component
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:Prefab {nom}", new[] { "Assets/Ranch/Prefabs" }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(chemin) != nom) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                var composant = prefab ? prefab.GetComponentInChildren<T>(true) : null;
                if (composant) return composant;
            }
            manques.Add($"prefab {nom} ({typeof(T).Name}) : valeurs du code");
            return null;
        }

        // Un champ sérialisé (même privé) d'un composant ; « defaut » s'il n'existe pas.
        static float Champ(Object objet, string chemin, float defaut)
        {
            if (!objet) return defaut;
            var propriete = new SerializedObject(objet).FindProperty(chemin);
            if (propriete == null) return defaut;
            return propriete.propertyType switch
            {
                SerializedPropertyType.Float => propriete.floatValue,
                SerializedPropertyType.Integer => propriete.intValue,
                _ => defaut,
            };
        }

        static float[] Contenances<T>(T[] objets, System.Func<T, float> contenance, float[] defaut, string quoi, List<string> manques) where T : Object
        {
            if (objets == null || objets.Length == 0)
            {
                manques.Add($"{quoi} (réglages) : valeurs du code");
                return defaut;
            }
            var resultat = new float[objets.Length];
            for (int i = 0; i < objets.Length; i++) resultat[i] = objets[i] ? contenance(objets[i]) : (i < defaut.Length ? defaut[i] : 0f);
            return resultat;
        }

        static Aliment LireAliment(ReglagesRanch r, string nom, Aliment defaut, List<string> manques)
        {
            var n = AssetDatabase.LoadAssetAtPath<Nourriture>($"Assets/Ranch/Nourritures/{nom}.asset");
            if (!n)
            {
                manques.Add($"nourriture {nom} : valeurs du code");
                return defaut;
            }
            return new Aliment(n.Nom, n.valeurNutritive, n.gainPoids, r.NoteNourriture(n))
            {
                effet = (EffetAliment)(int)n.effetSante,
                santeParMinute = n.santeParMinute,
                minutesAvantEffetNegatif = n.minutesAvantEffetNegatif,
            };
        }
    }
}
