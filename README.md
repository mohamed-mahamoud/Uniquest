# Demon Rain

Demon Rain est un jeu Unity avec des combats au tour par tour. Cette page décrit le passage d'un combat à l'autre et la condition de fin du jeu.

## Environnement

- Unity **6000.3.1f1**
- Scène de démarrage : `Assets/Scenes/MainMenu/MainMenu.unity`

## Build Windows

Un build Windows existe déjà dans le dossier `Build`.

### Lancer le build existant

Lancer `Build/Demon_rain.exe`. Conserver le dossier `Build` complet à côté de l'exécutable : il contient notamment `Demon_rain_Data`, `UnityPlayer.dll` et les fichiers nécessaires au lancement. Copier seulement le fichier `.exe` ne suffit pas.

### Générer ou mettre à jour le build

1. Ouvrir le projet avec Unity **6000.3.1f1**.
2. Ouvrir **File > Build Profiles** et sélectionner la cible **Windows**.
3. Vérifier que les scènes du projet sont incluses et activées dans le profil.
4. Choisir le dossier de sortie `Build`, puis lancer **Build**.
5. Après une modification du jeu, générer un nouveau build pour que l'exécutable contienne les changements.

## Déroulement d'un combat

1. Le joueur touche un ennemi dans le donjon. Le script `EnemyEncounter` place dans `CombatContext` l'identifiant de l'ennemi, la scène de retour et la position du joueur, puis charge la scène de combat.
2. `FightSceneController` récupère l'équipe sélectionnée et crée l'ennemi depuis `Assets/Resources/Data/enemies.json`.
3. `FightManager` exécute le combat et signale son résultat.
4. Après un combat ordinaire, un clic ou une touche ramène le joueur dans la scène d'où il venait.

### Équipe persistante et combats successifs

`CharacterManager` persiste entre les changements de scène. Il ne doit pas conserver dans son équipe une référence vers un personnage UI détruit avec une scène. Les références détruites sont nettoyées avant de lire l'équipe ou de recruter un personnage, et un objet UI avec un `RectTransform` n'est pas réutilisé comme personnage.

Cette précaution permet au `FightSceneController` de récupérer un héros valide lors des combats suivants.

Les personnages définis dans `Assets/Resources/Data/characters.json` sont recrutés automatiquement lorsque le niveau le plus élevé du roster atteint leur `joinLevel`. Chaque victoire donne son XP complet à tous les personnages recrutés ; ceux qui rejoignent grâce au niveau atteint après cette victoire reçoivent également cette récompense.

## Fin du jeu

Le boss final est **Vhaldrak**, identifié par l'ID `4` et déclaré avec `"isBoss": true` dans `Assets/Resources/Data/enemies.json`.

Quand le combat contre cet ennemi se termine par une victoire :

- l'écran de résultat affiche les félicitations et indique que le jeu est terminé ;
- les récompenses du combat restent affichées ;
- un clic ou une touche envoie le joueur au menu principal (`Scenes/MainMenu/MainMenu`).

Une victoire contre un autre ennemi, même si celui-ci est aussi déclaré comme boss, conserve le comportement habituel et ramène à la carte.

Si l'identifiant du boss final change dans `enemies.json`, mettre à jour `FinalBossId` dans `FightSceneController.cs`. Si son nom change, mettre également à jour le texte de fin affiché par ce contrôleur.

## Fichiers principaux

- [FightSceneController.cs](./Assets/Script_logic_temp/Fight/FightSceneController.cs) — prépare les combats, affiche les résultats et gère la fin du jeu.
- [FightManager.cs](./Assets/Script_logic_temp/Fight/FightManager.cs) — gère les tours et détermine l'issue du combat.
- [CombatContext.cs](./Assets/Script_logic_temp/Fight/CombatContext.cs) — transmet les informations entre la carte et le combat.
- [CharacterManager.cs](./Assets/Script_logic_temp/Entity/CharacterManager.cs) — conserve l'équipe et le recrutement.
- [EnemyEncounter.cs](./Assets/Scenes/game/Script/EnemyEncounter.cs) — déclenche les combats dans le donjon.
- [EnemyFactory.cs](./Assets/Script_logic_temp/Data/EnemyFactory.cs) — crée les ennemis depuis leurs données.
- [enemies.json](./Assets/Resources/Data/enemies.json) — données des ennemis, dont Vhaldrak.

## Vérification manuelle

1. Lancer le jeu depuis le menu principal et entrer dans le donjon.
2. Gagner un combat contre un ennemi ordinaire : le retour doit se faire sur la carte.
3. Enchaîner plusieurs combats pour vérifier que l'équipe et l'affichage du héros restent disponibles.
4. Vaincre Vhaldrak, y compris ses phases : l'écran doit annoncer la fin du jeu.
5. Cliquer ou appuyer sur une touche : le menu principal doit s'ouvrir.
