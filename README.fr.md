<p align="center"><img src="docs/icone.png" width="104" alt=""></p>
<h1 align="center">Canopée</h1>
<p align="center">Un trainer pour <b>The Forest</b> (Windows, Steam) : 241 mods, une carte en direct, l'inventaire complet,<br>un bestiaire, un catalogue de constructions et plus de 160 lieux où aller.<br><a href="README.md">Read in English</a></p>
<p align="center"><a href="https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest/download/CanopeeSetup.exe"><b>⬇ Télécharger CanopeeSetup.exe</b></a></p>

![Camp](docs/camp.jpg)

## Installer

1. Télécharge [CanopeeSetup.exe](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest/download/CanopeeSetup.exe) et ouvre-le.
2. Clique sur **Installer**. Il trouve le jeu tout seul. Rien d'autre à installer, pas de droits d'administrateur.
3. Lance The Forest comme d'habitude et appuie sur **Inser**.

<p align="center"><img src="docs/installateur.png" width="640" alt="L'installateur"></p>

> Windows peut dire qu'il ne connaît pas l'application, car elle n'est pas signée. Clique sur **Informations complémentaires**, puis **Exécuter quand même**.
> L'empreinte SHA-256 de chaque fichier est sur la [page de la version](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest), et tout le code est ici.
> Ton antivirus peut aussi prendre quelques secondes pour l'examiner la première fois. S'il retire un fichier, l'installateur dit lequel.

- **Mettre à jour :** ouvre le nouveau `CanopeeSetup.exe`. Tes réglages restent.
- **Retirer :** *Paramètres Windows › Applications › Canopée*, ou **Désinstaller** dans Canopée. Le dossier du jeu redevient comme avant.

<details><summary>Sans installer</summary>

- **Utiliser sans installer**, en bas de l'installateur, ouvre tout de suite le lanceur.
- Déjà BepInEx 5 dans le jeu ? Dézippe le `Canopee-BepInEx.zip` de la [dernière version](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest) dans le dossier du jeu.
- `CanopeeSetup.exe /S` installe sans fenêtre (`--jeu "<dossier du jeu>"`, `--sans-raccourci` pour ne rien mettre sur le bureau, `--sans-activer` pour le laisser coupé).

</details>

## Jouer

Avec **Toujours actif, même depuis Steam** (c'est le choix de départ), Canopée se charge à chaque lancement du jeu.
Coupe-le dans Canopée et il ne se charge que si tu cliques sur **Jouer avec Canopée** ; en quittant, le dossier du jeu redevient comme avant.

<p align="center"><img src="docs/lanceur.png" width="640" alt="Le lanceur"></p>

| Touche | Effet |
| --- | --- |
| **Inser** | ouvrir et fermer le menu |
| **X** (maintenir) | roue rapide : pousse la souris vers un favori, relâche |
| **Fin** | tout couper |
| **Tab** / **Maj Tab** | page suivante / précédente |
| n'importe quelle lettre, menu ouvert | chercher un mod, un objet ou un lieu ; **Entrée** lance le premier résultat |
| **clic droit** sur un mod | lui donner une touche (avec Ctrl, Maj, Alt), l'ajouter aux favoris, remettre sa valeur |

Les trois premières se changent dans *Réglages*.

## Le menu

Le cadran de gauche est une coupe de tronc : chaque mod allumé y éclaire un cerne, dans le quartier de sa page.
À droite, tes constantes : glisse une jauge pour la régler, clique sur le cadenas pour la bloquer.

| Page | Contenu |
| --- | --- |
| **Camp** | préréglages en un clic, favoris, voyages rapides |
| **Survie** | invincibilité, faim, soif, froid, souffle, soins, armure, force, sauvegarde n'importe où |
| **Mouvement** | vitesses, sauts, gravité, vol, murs, téléportations, eau, radeaux |
| **Combat** | dégâts, munitions, visée, explosions, feu, bûcheron |
| **Objets** | les 231 objets du jeu à prendre ou à poser, trousses, aimant, grand sac |
| **Chantier** | matériaux gratuits, construction instantanée, réparations, plus de 100 ouvrages au catalogue |
| **Nature** | course du soleil, météo, arbres, herbe |
| **Ennemis** | les calmer, les régler, les chasser ; bestiaire pour les appeler un par un |
| **Faune** | faire venir, apprivoiser, retirer |
| **Vision** | repères, radar, silhouettes, pleine lumière, boussole, champ de vision, 3e personne, caméra libre |
| **Carte** | relief du jeu, joueurs et ennemis en direct, grottes, objets rares, indices d'histoire, tes repères |
| **Groupe** | compagnons de coop : rejoindre, relever, ravitailler |
| **Histoire** | difficulté, type de partie, portes, carte, succès Steam (protégés ou débloqués) |
| **Fantaisie** | grosses têtes, monde à l'envers, regard de feu, télékinésie, feux d'artifice… |
| **Réglages** | couleur, taille, touches, profils, langue |

| | |
| --- | --- |
| ![Carte](docs/carte.jpg) | ![Objets](docs/objets.jpg) |
| ![Nature](docs/nature.jpg) | ![Bestiaire](docs/bestiaire.jpg) |
| ![Chantier](docs/chantier.jpg) | ![Recherche](docs/recherche.jpg) |
| ![Roue rapide](docs/roue.jpg) | ![En jeu](docs/hud.jpg) |

## Bon à savoir

- **Testé en solo.** 230 des 241 mods ont été essayés en solo sur la version Steam. La coop et les actions qui modifient ton
  compte Steam n'ont pas été testées.
- **Coop.** Chez toi ou en hébergeant, tout marche. Invité chez quelqu'un, Canopée suit le réglage « triches » de l'hôte :
  s'il les interdit, tout reste au repos. Ce qui touche au monde (ennemis, météo, constructions) est réservé à l'hôte.
- **VAC.** Certains serveurs dédiés activent Valve Anti-Cheat. Coupe *Toujours actif* avant d'y aller.
- **Succès Steam.** Certains mods peuvent en débloquer sans le vouloir. *Histoire › Protéger mes succès* les bloque.
  *Débloquer tous les succès* modifie ton compte pour de bon ; il demande confirmation.
- **Tes autres mods.** Le lanceur montre ceux déjà présents dans `BepInEx/plugins` du jeu et peut les charger en même temps.
- **Où vont les fichiers.** Programme : `%LOCALAPPDATA%\Programs\Canopee`. Mod et réglages : `%LOCALAPPDATA%\Canopee`.
  Dans le dossier du jeu, seulement `winhttp.dll` et `doorstop_config.ini` ; ce qui s'y trouvait avant est gardé de côté puis remis.

## Construire

```powershell
.\build.ps1
```

Il faut Windows, le SDK .NET et le jeu installé (le mod se compile contre ses propres fichiers). Le résultat arrive dans `dist`.

```
src/Canopee        le mod (BepInEx 5, C#, .NET 3.5 pour Unity 5.6)
  Core/            registre des mods, entrées, téléportation, catalogue, réglages
  Mods/            les mods, page par page
  UI/              moteur de dessin, icônes vectorielles, pages, carte, affichage en jeu
  Dev/             banc d'essai (compilation Dev seulement)
src/Lanceur        lanceur et installateur, un seul programme (WPF, sans dépendance)
lib/               BepInEx 5.4.23.5
```

## Licence

Code sous licence [MIT](LICENSE). Canopée est livré avec [BepInEx](https://github.com/BepInEx/BepInEx) et les bibliothèques citées dans
[LICENCES.txt](LICENCES.txt), chacune sous sa propre licence.
The Forest appartient à Endnight Games ; Canopée n'en contient aucun fichier et n'a aucun lien avec le studio.
