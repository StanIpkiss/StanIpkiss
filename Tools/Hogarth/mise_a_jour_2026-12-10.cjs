// Mise à jour du site (Beckwood) du 2026-12-10 : tableau « Tous les prix » (terrains compris) dans « 2 · Acheter » + raccourci sur
// Beckwood, et les notes périmées corrigées (renommée par paquets, plafond retiré, licence de grossiste et coopérative supprimées,
// quantités par palier, heure fixe, livraison à la porte, missions gardées en pause, salaire, graines…). Chiffres lus dans
// ReglagesRanch.asset, CartePrincipale (terrains à vendre) et les prefabs (bêtes, coffres).
// Usage : node mise_a_jour_2026-12-10.cjs [--ecrire]   (sans --ecrire : montre seulement ce qui changerait)
const fs = require('fs');
const env = Object.fromEntries(fs.readFileSync('D:/HogarthDreams/hub/worker/.env', 'utf8').split(/\r?\n/)
  .filter(l => l.includes('=') && !l.trim().startsWith('#')).map(l => { const i = l.indexOf('='); return [l.slice(0, i).trim(), l.slice(i + 1).trim()]; }));
const { createClient } = require('D:/HogarthDreams/hub/node_modules/@supabase/supabase-js');
const sb = createClient(env.SUPABASE_URL, env.SUPABASE_SERVICE_ROLE_KEY);
const ECRIRE = process.argv.includes('--ecrire');
const BECKWOOD = 'musiques-pour-le-projet-beckwood-bsx9';
const ACHETER = '2-acheter-lm1g';
const SAUVEGARDE = 'c:/Users/benja/DontTouchMyRanch/Sauvegardes/Hogarth-Beckwood';

const itemId = () => Math.random().toString(36).slice(2, 10);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const html = (blocs) => blocs.map(([tag, t]) => tag === 'ul' ? `<ul>${t.map(l => `<li>${esc(l)}</li>`).join('')}</ul>` : `<${tag}>${esc(t)}</${tag}>`).join('');
const txt = (blocs) => blocs.map(([tag, t]) => tag === 'ul' ? t.map(l => '• ' + l).join('\n') : t).join('\n');
const contenu = (titre, lignes) => { const b = [['h3', titre], ...(lignes && lignes.length ? [['ul', lignes]] : [])]; return { text: txt(b), html: html(b) }; };
const phrase = (t) => ({ text: t, html: `<p>${esc(t)}</p>` });
const note = (titre, lignes, color, x, y, w, col) => ({ id: itemId(), type: 'note', x, y, w, color, ...contenu(titre, lignes), ...(col ? { col } : {}) });
const noteBlocs = (blocs, color, x, y, w) => ({ id: itemId(), type: 'note', x, y, w, color, text: txt(blocs), html: html(blocs) });

// ───────────────────────── 1. Les corrections, note par note ─────────────────────────
// modifier : { tableau, note, titre, lignes, couleur?, x?, y? } ; phrase : { tableau, note, texte } ; retirer : { tableau, note } ;
// ajouter : { tableau, item } ; renommer : { tableau, nom }
const C = [];
const modifier = (tableau, note_, titre, lignes, extra = {}) => C.push({ op: 'modifier', tableau, note: note_, titre, lignes, ...extra });
const changerPhrase = (tableau, note_, texte) => C.push({ op: 'phrase', tableau, note: note_, texte });
const retirer = (tableau, note_) => C.push({ op: 'retirer', tableau, note: note_ });
const ajouter = (tableau, item) => C.push({ op: 'ajouter', tableau, item });
const deplacer = (tableau, note_, x, y) => C.push({ op: 'deplacer', tableau, note: note_, x, y });
const renommer = (tableau, nom) => C.push({ op: 'renommer', tableau, nom });

// 2 · Acheter > Terrains et bâtiments
modifier('terrains-et-ba-timents-6038', 'jwx2ntt5', 'Terrains des Fox', ['De 3 400 $ à 40 600 $, selon ton statut', 'Acheté : une petite maison avec lit et PC']);
modifier('terrains-et-ba-timents-6038', '23u37iw4', 'Écurie', ['4 box et un poste de lavage', '4 000 $']);
modifier('terrains-et-ba-timents-6038', 'kipc0joz', 'Carrière', ['2 500 $ chez l\'éleveur, ou publique sur la carte', 'Les séances de dressage s\'y font']);
// 2 · Acheter > Nourriture et matériel
modifier('nourriture-et-mate-riel-d8xp', '27j4me7n', 'Foin', ['200 de foin moyen pour 10 $', 'Au PC, clic sur une grange pour le verser']);
modifier('nourriture-et-mate-riel-d8xp', 'qr33awfr', 'Graines', ['Sacs de 5, 10, 20 kg : 10, 18, 30 $']);
modifier('nourriture-et-mate-riel-d8xp', 'aenohnb7', 'Matériel agricole', ['Pâturages : abreuvoirs et grand râtelier', 'Poulaillers : abreuvoirs et mangeoires, de 150 à 350 $']);
// 3 · Élever > Poules et œufs
modifier('poules-et-ufs-awio', 'mdz6szl4', 'Vendre les œufs', ['Reed Feed les rachète à tout moment', '6 $ l\'œuf, plus avec ta renommée']);
// 4 · Vendre > Livrer les œufs
modifier('livrer-les-ufs-x6qn', 'owztlzyw', 'Les clients', ['La voisine et les familles du quartier', 'Commerces, restaurants et hôtels de la ville']);
modifier('livrer-les-ufs-x6qn', '2bl2krln', 'Accepter', ['Un objectif et un repère sur la boussole', 'Une caisse à la porte du client']);
modifier('livrer-les-ufs-x6qn', 'w8vjsbr5', 'Livrée à l\'heure', ['Payée', 'Compte pour le paquet de renommée']);
modifier('livrer-les-ufs-x6qn', 'r3g3pil2', 'Gardée par les Hill', ['En pause depuis le 2026-12-10', 'Les Hill seront retravaillés'], { couleur: 'yellow' });
retirer('livrer-les-ufs-x6qn', '1l008qw8');   // « Passer sans être vu » : la 2e caisse derrière le bâtiment est retirée
ajouter('livrer-les-ufs-x6qn', note('L\'objectif à l\'écran', ['Œufs sur toi / œufs demandés', 'Livrer avant une heure fixe'], 'green', 0, 400, 300));
// 4 · Vendre > Vendre ses bêtes
modifier('vendre-ses-be-tes-yll8', '5ssjer8d', 'Le bilan', ['À l\'heure : compte pour le paquet de renommée', 'En retard : −2, bêtes vendues payées quand même']);
modifier('vendre-ses-be-tes-yll8', 'l8532ywh', 'Dès le premier pâturage', ['Avec le permis de vente alimentaire', 'Les acheteurs t\'écrivent au téléphone']);
ajouter('vendre-ses-be-tes-yll8', note('Combien de bêtes', ['Selon ton troupeau : 1★ un tiers, 2★ deux tiers, 3★ tout', 'Objectif : bêtes qui conviennent / demandées'], 'green', 720, 400, 300));
// 4 · Vendre > Commandes au téléphone
modifier('commandes-au-te-le-phone-oor4', 'f9xkabgv', 'Une carte par offre', ['Client, étoiles, quantité, prix, heure de livraison', 'Refuser ou accepter']);
modifier('commandes-au-te-le-phone-oor4', 'gl5rbj34', 'Trois offres par palier', ['Une 1★, une 2★, une 3★ par palier coché', 'Pas acceptée à temps : elle s\'en va']);
ajouter('commandes-au-te-le-phone-oor4', note('Un onglet par palier', ['Recevoir ou couper ses missions', 'Pas encore atteint : un cadenas'], 'green', 360, 400, 300));
// 5 · Automatiser > Embaucher
modifier('embaucher-tp9x', 'u3wvgw2y', 'Son salaire', ['25 $ par jour', 'Renommée haute : −20 %']);
// Le social > Respect et renommée
modifier('respect-et-renomme-e-igus', '6s3n4hv8', 'Ce qui la fait bouger', ['Paquet de missions réussies +2, mission ratée −2', 'Délit dénoncé, PNJ K.O., racket intimidé : +1']);
modifier('respect-et-renomme-e-igus', 'ci0r5m8z', 'Plafond retiré', ['Retiré le 2026-12-10', 'Tes biens ne bloquent plus ta renommée'], { couleur: 'pink' });
// Grandir
changerPhrase('grandir-h5lq', 'xs3y17ro', 'Les clients qui s\'ouvrent avec ta renommée.');
// Grandir > La renommée
modifier('la-renomme-e-2fu7', 'dsg0apt1', 'Ce qui la monte', ['Paquet de missions réussies : +2', 'Commerce acheté, bagarre gagnée +1']);
modifier('la-renomme-e-2fu7', '63ouscd9', 'Ce qui la baisse', ['Mission ratée : −2']);
// Grandir > Plafond et clients → Les nouveaux clients
renommer('plafond-et-clients-57qo', 'Les nouveaux clients');
changerPhrase('plafond-et-clients-57qo', 'lcz0e5mp', 'Les clients qui s\'ouvrent avec ta renommée.');
modifier('plafond-et-clients-57qo', 'b940g50f', 'Le plafond, retiré', ['Retiré le 2026-12-10', 'Acheter ne donne pas de renommée'], { couleur: 'pink' });
retirer('plafond-et-clients-57qo', 'g3xgycl4');
retirer('plafond-et-clients-57qo', '3ut7wu1y');
deplacer('plafond-et-clients-57qo', 'um9frpam', 360, 0);
deplacer('plafond-et-clients-57qo', '6ok24yjb', 720, 0);
deplacer('plafond-et-clients-57qo', 'xhrxzyug', 0, 200);
modifier('plafond-et-clients-57qo', 'sqstgyiq', 'Les bêtes : un pâturage', ['Commandes de bêtes au 1er pâturage acheté', 'Et le permis de vente alimentaire'], { x: 360, y: 200 });
// Grandir > Le bureau du comté
modifier('le-bureau-du-comte-3n4h', 'gih97e9q', 'Ruth Calloway', ['Devant le bureau du shérif, aux heures des marchands']);
modifier('le-bureau-du-comte-3n4h', '4wron2e0', 'Vente alimentaire', ['800 $, renommée 20', 'Motel, fast-food, Grand Hotel et toutes les bêtes']);
modifier('le-bureau-du-comte-3n4h', '48u3lh20', 'Permis pour les chevaux', ['1 500 $, renommée 40', 'Les commandes de chevaux dressés']);
// Grandir > Acheter des terrains
modifier('acheter-des-terrains-dwcp', 'f16cshia', 'Grange et poulaillers', ['Grange 150 $ ; poulaillers 170, 340, 510 $', 'Posés depuis le PC']);
ajouter('acheter-des-terrains-dwcp', note('Prix des terrains', ['De 3 400 $ à 40 600 $ selon la surface', 'La liste : 2 · Acheter > Tous les prix'], 'green', 720, 400, 300));
// Grandir > Les paliers de renommée
const PALIERS = 'les-paliers-de-renommee-87y8';
C.push({ op: 'blocs', tableau: PALIERS, note: 'y893f9fz', blocs: [['h1', 'LA RENOMMÉE'], ['h2', 'De personne au boss de Beckwood'], ['p', 'Les chiffres sont ceux du jeu aujourd\'hui (2026-12-10).']] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'm0uw0298', blocs: [['h2', 'Comment on la gagne'], ['ul', ['Missions réussies, par paquets : +2', 'Paquet : 3 missions à Inconnu, puis 6, 9, 12, 15', 'Mission ratée : −2', 'Bagarre gagnée : +1', 'Délit dénoncé par un témoin : +1']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'hgdtbdp9', couleur: 'pink', blocs: [['h2', 'Le plafond : retiré'], ['p', 'Retiré le 2026-12-10.'], ['ul', ['Tes biens ne bloquent plus ta renommée', 'Acheter ne donne pas de renommée']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'yi1daiud', blocs: [['h2', 'Où on la voit'], ['ul', ['La barre de renommée : elle s\'affiche quand elle bouge', 'L\'appli Réputation du téléphone']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 't9f7uwxc', blocs: [['h3', 'Ce qui s\'ouvre'], ['h3', 'Dès 0'], ['ul', ['Œufs : Mme Parker, les habitants, l\'épicerie, la boulangerie']], ['h3', 'À 5'], ['ul', ['Œufs : le café']], ['h3', 'À 10'], ['ul', ['Œufs : le Stockman Diner, la supérette, la pizzeria, le saloon']], ['h3', 'À 15'], ['ul', ['Œufs : le Mint Bar']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'mj139rs1', blocs: [['h3', 'Pour y arriver'], ['ul', ['Le début du jeu']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'jbtjjbzh', blocs: [['h3', 'Pour y arriver'], ['ul', ['Réussir des missions : +2 tous les 3']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'q6jiqhsa', blocs: [['h3', 'Ce qui s\'ouvre'], ['h3', 'À 20'], ['ul', ['Le permis de vente alimentaire (bureau du comté, 800 $)', 'Avec lui, les bêtes (dès un pâturage acheté) : l\'abattoir, le parc d\'engraissement, le ranch des Reed, le ranch du fleuve']], ['h3', 'À 25, avec le permis alimentaire'], ['ul', ['Œufs : le motel, le fast-food, le Grand Hotel']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'tm750bg4', blocs: [['h3', 'Pour y arriver'], ['ul', ['Réussir des missions : +2 tous les 6']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'ofuku2gl', blocs: [['h3', 'Ce qui s\'ouvre'], ['h3', 'À 40'], ['ul', ['Le permis pour les chevaux (bureau du comté, 1 500 $)', 'Bêtes : la boucherie Miller']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'k5xcglil', blocs: [['h3', 'Pour y arriver'], ['ul', ['Réussir des missions : +2 tous les 9']]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'tj1oeba8', blocs: [['h3', 'Pour y arriver'], ['ul', ['Réussir des missions : +2 tous les 12']]] });
// la taille des missions et le prix, dans « Missions proposées » de chaque palier
const MISSIONS = [['xmvqmpef', ['1★, 2★ et 3★', 'Œufs : 6 / 9 / 12', 'Prix de vente × 1']], ['q8nvto9r', ['1★, 2★ et 3★', 'Œufs : 9 / 15 / 21', 'Prix de vente × 1,2']],
  ['j7dcwe0m', ['2★ et 3★ seulement', 'Œufs : 24 / 33', 'Prix de vente × 1,4']], ['e8p3sje8', ['2★ et 3★ seulement', 'Œufs : 36 / 48', 'Prix de vente × 1,65']],
  ['fk4ckbij', ['2★ et 3★ seulement', 'Œufs : 54 / 72', 'Prix de vente × 1,95', 'Paquet de renommée : 15 missions']]];
for (const [id, l] of MISSIONS) C.push({ op: 'blocs', tableau: PALIERS, note: id, blocs: [['h3', 'Missions proposées'], ['ul', l]] });
C.push({ op: 'blocs', tableau: PALIERS, note: 'e3fpr6vk', blocs: [['h3', 'Couleurs'], ['ul', ['Vert : dans le jeu', 'Jaune : encore à décider (ce que débloquent 60 et 80)', 'Rose : ce qui se ferme ou est retiré']]] });

// ───────────────────────── 2. « Les missions par étoiles » refait (les règles d'aujourd'hui) ─────────────────────────
const ETOILES = 'les-missions-par-e-toiles-dgm9';
const titre = (t, y) => ({ id: itemId(), type: 'note', x: 0, y, w: 1300, color: 'none', ...phrase(t) });
const etoiles = [
  titre('LES RÈGLES (pareilles pour tous les clients)', 0),
  note('Temps pour livrer : œufs', ['1★ : 6 h + trajet ×4', '2★ : 4 h + trajet ×2,5', '3★ : 3 h + trajet ×1,6', 'Client à 500 m : ≈ 8 min / 5 min 10 / 3 min 35'], 'green', 0, 90, 310),
  note('Temps pour livrer : bêtes', ['1★ : 10 h + trajet ×6', '2★ : 8 h + trajet ×4', '3★ : 6 h + trajet ×3', 'Client à 500 m : ≈ 12 min 30 / 9 min / 6 min 50'], 'green', 340, 90, 310),
  note('Le temps', ['1 h du jeu = 37,5 s', 'Trajet : la route à 40 km/h', 'L\'heure de livraison est fixée dès l\'offre'], 'green', 680, 90, 310),
  note('Le prix', ['Étoiles : 1★ ×0,75 · 2★ ×1 · 3★ ×1,35', 'Distance : +30 % par km (bêtes +15 %)', 'Palier : ×1 à ×1,95', 'L\'œuf en 3★ : 7 à 9,50 $ selon le client'], 'green', 1020, 90, 310),
  note('Renommée', ['Un paquet de missions réussies : +2', 'Paquet : 3, 6, 9, 12, 15 missions selon le palier', 'Mission ratée : −2', 'À 40 : plus de missions 1★'], 'green', 0, 330, 310),
  note('Combien de bêtes', ['Selon ton troupeau', '1★ un tiers, 2★ deux tiers, 3★ tout', 'Plus selon le palier'], 'green', 340, 330, 310),
  note('Gardée par les Hill', ['En pause depuis le 2026-12-10', 'Les Hill seront retravaillés'], 'yellow', 680, 330, 310),
  titre('LES ŒUFS : CE QUE DEMANDE CHAQUE PALIER (œufs 1★ / 2★ / 3★)', 560),
  note('Inconnu (0 à 19)', ['6 / 9 / 12', 'Prix × 1'], 'green', 0, 650, 310),
  note('Un nom (20 à 39)', ['9 / 15 / 21', 'Prix × 1,2'], 'green', 340, 650, 310),
  note('Quelqu\'un (40 à 59)', ['2★ 24 / 3★ 33, plus de 1★', 'Prix × 1,4'], 'green', 680, 650, 310),
  note('Une figure (60 à 79)', ['2★ 36 / 3★ 48', 'Prix × 1,65'], 'green', 1020, 650, 310),
  note('Le boss (80 à 100)', ['2★ 54 / 3★ 72', 'Prix × 1,95'], 'green', 0, 850, 310),
  titre('LES CLIENTS DES ŒUFS (la renommée qu\'il faut)', 1060),
  note('Dès 0', ['Mme Parker, les habitants', 'L\'épicerie, la boulangerie'], 'green', 0, 1150, 310),
  note('Dès 5 et 10', ['5 : le café', '10 : Stockman Diner, supérette, pizzeria, saloon'], 'green', 340, 1150, 310),
  note('Dès 15', ['Le Mint Bar'], 'green', 680, 1150, 310),
  note('Dès 25, avec le permis', ['Le motel, le fast-food, le Grand Hotel'], 'green', 1020, 1150, 310),
  titre('LES BÊTES (ce qui est demandé · paie par bête, × le palier) · toutes avec le permis alimentaire', 1360),
  note('L\'abattoir (renommée 0)', ['★ : bête de 4 mois et plus · 650 $', '★★ : 450 kg et plus · 750 $', '★★★ : 500 kg et plus · 800 $'], 'green', 0, 1450, 410),
  note('Le parc d\'engraissement (0)', ['★ : veau de 6 à 10 mois · 600 $', '★★ : santé 60 · 650 $', '★★★ : santé 80 · 750 $', 'Pas encore sur la carte'], 'green', 440, 1450, 410),
  note('Le ranch des Reed (0)', ['★ : vache de 12 mois et plus · 1 100 $', '★★ : taureau de 18 mois et plus · 2 200 $', '★★★ : jeune vache 12-24 mois, qualité 60 · 1 900 $'], 'green', 880, 1450, 410),
  note('Le ranch du fleuve (20)', ['★ : vache de 24 mois et plus · 1 300 $', '★★ : jeune vache 12-24 mois, qualité 50 · 1 700 $', '★★★ : taureau de 24 mois et plus, santé 80, qualité 70 · 4 000 $'], 'green', 0, 1710, 410),
  note('La boucherie Miller (40)', ['★ : pas de 1★', '★★ : 18-24 mois, 500 kg, santé 80, qualité 70 · 1 500 $', '★★★ : 20-22 mois, 560 kg, santé 90, qualité 90 · 2 100 $'], 'green', 440, 1710, 410),
  note('Les permis', ['Vente alimentaire : 800 $ (renommée 20)', 'Pour les chevaux : 1 500 $ (renommée 40)'], 'green', 880, 1710, 410),
];
C.push({ op: 'remplacerTout', tableau: ETOILES, items: etoiles });

// ───────────────────────── 3. Le nouveau tableau « Tous les prix » ─────────────────────────
const prix = [noteBlocs([['h1', 'TOUS LES PRIX'], ['h2', 'Tout ce qui s\'achète dans le jeu'], ['p', 'Les prix du jeu au 2026-12-10, en $.']], 'none', 0, -300, 1860)];
const COLONNES = [
  ['Les bêtes', [
    ['Marché aux bêtes', ['Veau femelle : 300 $', 'Veau mâle : 500 $', 'Vache adulte : 1 100 $', 'Taureau adulte : 1 500 $', 'Poule adulte : 40 $']],
    ['Éleveur de chevaux', ['Mustang : 1 500 $', 'Quarter Horse : 2 500 $', 'Paint Horse : 2 800 $', 'Appaloosa : 3 000 $', 'Shire : 3 500 $']],
  ]],
  ['Les terrains (agence des Fox)', [
    ['Petits terrains', ['Terrain E · 60 × 56 m : 3 400 $', 'Terrain G · 70 × 55 m : 3 800 $', 'Terrain D · 70 × 56 m : 3 900 $', 'Terrain F · 70 × 56 m : 3 900 $', 'Terrain C · 72 × 56 m : 4 000 $', 'Terrain B · 85 × 58 m : 4 900 $']],
    ['Grands ranchs', ['Ranch du col · 80 × 77 m : 6 200 $', 'Ranch de l\'ouest · 85 × 165 m : 14 000 $', 'Ranch de la prairie · 135 × 130 m : 17 600 $', 'Grand ranch · 290 × 140 m : 40 600 $']],
    ['Selon les Fox', ['1 $ le m², arrondi à la centaine', 'Allié −40 %, apprécié −25 %', 'Mal vu +50 %, ennemi +100 %', 'La petite maison (lit + PC) est offerte']],
  ]],
  ['Sur ton terrain', [
    ['Pâturages', ['Niveau 1 · 3 bêtes : 300 $', 'Niveau 2 · 8 bêtes : 1 200 $', 'Niveau 3 · 12 bêtes : 2 000 $', 'Niveau 4 · 18 bêtes : 2 600 $']],
    ['Poulaillers', ['Petit · 2 poules : 170 $', 'Moyen · 4 poules : 340 $', 'Grand · 6 poules : 510 $']],
    ['Bâtiments', ['Grange compacte : 150 $', 'Carrière : 2 500 $', 'Écurie : 4 000 $']],
    ['Revendre', ['Au PC, la moitié du prix d\'achat']],
  ]],
  ['Le matériel', [
    ['Quincaillerie', ['Seau : 10 $ · Panier : 10 $', 'Bonbonne : 35 $', 'Brouette : 50 $ · moyenne : 150 $', 'Coffre petit 40 $, moyen 100 $, grand 80 $']],
    ['Pour les pâturages', ['Abreuvoir simple : 300 $', 'Abreuvoir double : 550 $', 'Abreuvoir relié à la source : 3 000 $', 'Grand râtelier : 250 $']],
    ['Pour les poulaillers', ['Mangeoires : 150 / 250 / 350 $', 'Abreuvoirs : 150 / 250 / 350 $', 'Graines 5 / 10 / 20 kg : 10 / 18 / 30 $']],
    ['Foin (Reed Feed)', ['200 de foin moyen : 10 $']],
    ['Sellerie', ['Selle : 800 $ · Lasso : 120 $', 'Tuyau d\'arrosage : 60 $', 'Licol : 40 $ · Longe : 30 $', 'Brosse : 15 $']],
    ['Vêtements', ['Lunettes : 15 à 20 $', 'Chapeaux : 40 à 50 $', 'Chaussures : 50 à 60 $', 'Pantalons : 60 à 70 $', 'Hauts : 70 à 80 $']],
  ]],
  ['Véhicules, permis, ville', [
    ['Beckwood Trucks', ['Van à bêtes : 1 000 $', 'Quad avec remorque : 3 500 $', 'Voiture citerne : 10 000 $']],
    ['Bureau du comté', ['Permis de vente alimentaire : 800 $ (renommée 20)', 'Permis pour les chevaux : 1 500 $ (renommée 40)']],
    ['Commerces (agence des Fox)', ['Épicerie : 2 000 $ · Bar : 2 500 $', 'Garage : 3 000 $', 'Boutique de vêtements : 4 000 $', 'Le local compris ; selon le respect des Fox']],
    ['Salariés', ['25 $ par jour', 'Renommée haute : −20 %']],
  ]],
];
COLONNES.forEach(([nom, notes], i) => {
  const col = { id: itemId(), type: 'column', x: i * 380, y: 0, w: 310, text: nom, html: esc(nom), items: [] };
  prix.push(col);
  for (const [t, l] of notes) { const n = note(t, l, 'green', 0, 0, 290, col.id); col.items.push(n.id); prix.push(n); }
});
prix.push(noteBlocs([['h3', 'Couleurs'], ['ul', ['Vert : dans le jeu']]], 'none', 1900, -300, 220));

// ───────────────────────── Application ─────────────────────────
(async () => {
  const { data: tous, error } = await sb.from('packs').select('*');
  if (error) throw error;
  const parId = Object.fromEntries(tous.map(p => [p.id, p]));
  // l'arbre de Beckwood, sauvegardé en entier avant d'écrire
  const arbre = [], vus = new Set();
  const parcourir = id => { const p = parId[id]; if (!p || vus.has(id)) return; vus.add(id); arbre.push(p); for (const it of (p.extra?.board?.items || []).filter(i => i.type === 'board')) parcourir(it.board); };
  parcourir(BECKWOOD);
  if (tous.some(p => p.name === 'Tous les prix' && !p.extra?.trash)) throw new Error('Un tableau « Tous les prix » existe déjà : rien n\'est écrit (pas de doublon).');

  const touches = new Map();
  const pack = id => { if (!parId[id]) throw new Error('Tableau introuvable : ' + id); if (!touches.has(id)) touches.set(id, JSON.parse(JSON.stringify(parId[id]))); return touches.get(id); };
  const trouver = (p, id) => { const it = p.extra.board.items.find(i => i.id === id); if (!it) throw new Error(`Note ${id} introuvable dans ${p.id}`); return it; };
  for (const c of C) {
    const p = pack(c.tableau);
    if (c.op === 'modifier') { const it = trouver(p, c.note); console.log(`~ ${c.tableau} : « ${it.text.split('\n')[0]} » → « ${c.titre} »`); Object.assign(it, contenu(c.titre, c.lignes)); if (c.couleur) it.color = c.couleur; if (c.x !== undefined) { it.x = c.x; it.y = c.y; } }
    else if (c.op === 'blocs') { const it = trouver(p, c.note); console.log(`~ ${c.tableau} : « ${it.text.split('\n')[0]} »`); it.text = txt(c.blocs); it.html = html(c.blocs); if (c.couleur) it.color = c.couleur; }
    else if (c.op === 'phrase') { const it = trouver(p, c.note); console.log(`~ ${c.tableau} : phrase « ${c.texte} »`); Object.assign(it, phrase(c.texte)); }
    else if (c.op === 'retirer') { const it = trouver(p, c.note); console.log(`- ${c.tableau} : « ${it.text.split('\n')[0]} »`); p.extra.board.items = p.extra.board.items.filter(i => i.id !== c.note); }
    else if (c.op === 'deplacer') { const it = trouver(p, c.note); it.x = c.x; it.y = c.y; }
    else if (c.op === 'ajouter') { console.log(`+ ${c.tableau} : « ${c.item.text.split('\n')[0]} »`); p.extra.board.items.push(c.item); }
    else if (c.op === 'renommer') { console.log(`~ ${c.tableau} : nom « ${p.name} » → « ${c.nom} »`); p.name = c.nom; }
    else if (c.op === 'remplacerTout') { console.log(`= ${c.tableau} : refait (${c.items.length} éléments)`); p.extra.board.items = c.items; }
  }
  // la carte du nouveau tableau dans « 2 · Acheter » et le raccourci sur Beckwood
  const idPrix = 'tous-les-prix-' + Math.random().toString(36).slice(2, 6);
  const acheter = pack(ACHETER);
  acheter.extra.board.items.push({ id: itemId(), type: 'board', x: 300, y: 340, w: 200, board: idPrix, icon: '💰' },
    { id: itemId(), type: 'note', x: 280, y: 510, w: 240, color: 'none', ...phrase('Tout ce qui s\'achète, avec son prix, terrains compris.') });
  pack(BECKWOOD).extra.board.items.push({ id: itemId(), type: 'board', x: 1400, y: 90, w: 200, board: idPrix, icon: '💰' });
  console.log(`+ nouveau tableau « Tous les prix » (${prix.length} éléments) dans 2 · Acheter, raccourci sur Beckwood`);
  console.log(`${touches.size} tableaux modifiés`);
  if (!ECRIRE) { console.log('(essai à blanc : rien n\'est écrit ; relancer avec --ecrire)'); return; }

  fs.mkdirSync(SAUVEGARDE, { recursive: true });
  const fichier = `${SAUVEGARDE}/avant_mise_a_jour_2026-12-10_${new Date().toISOString().replace(/[:.]/g, '-')}.json`;
  fs.writeFileSync(fichier, JSON.stringify(arbre, null, 1));
  console.log('Sauvegarde :', fichier);
  const { error: e1 } = await sb.from('packs').insert({ id: idPrix, name: 'Tous les prix', style: 'low poly, flat colors, une couleur unie par face, aucune texture',
    palette: '', poly_budget: '1500', prefix: 'SM_TousLesPrix', platforms: 'Fab', analysis: {}, listing: {}, sort_order: Date.now(),
    extra: { space: 'board', board: { items: prix, parent: ACHETER } } });
  if (e1) throw e1;
  for (const [id, p] of touches) {
    const { error: e } = await sb.from('packs').update({ name: p.name, extra: p.extra }).eq('id', id);
    if (e) throw e;
  }
  console.log('Écrit. Nouveau tableau :', idPrix);
})().catch(e => { console.error('ERREUR', e.message || e); process.exit(1); });
