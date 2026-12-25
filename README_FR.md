# Kingdom Two Crowns — Archipelago

Ce projet poursuit le [mod Archipelago original de Catalyss](https://github.com/Catalyss/Archipelago-Kingdom2Crown), créé pour une ancienne version de Kingdom Two Crowns. Cette version a été mise à jour pour Kingdom Two Crowns 2.5.4 avec l’aide de l’IA (ChatGPT/Codex). Chacun peut reprendre, forker et adapter le projet ; merci de conserver les mentions des composants tiers et de respecter les licences de ses dépendances.

Intégration Archipelago pour **Kingdom Two Crowns**.

## Compatibilité visée

- Kingdom Two Crowns **2.5.4** (Unity 6000.3), Windows x64
- Archipelago **0.6.8** (version minimale requise par cet APWorld)
- Plugin du mod **0.4.0**
- APWorld **0.4.0**
- BepInEx **6.0.0-be.793 avec le correctif Kingdom Two Crowns**, Unity IL2CPP, Windows x64

Le plugin a été compilé avec les fichiers du jeu 2.5.4. Il n’a pas encore été testé en partie.

BepInEx 6.0.0-be.753 ne peut pas lancer de mods avec la version 2.5.4 du jeu : il s’arrête avec `Unsupported metadata version found! We support 23-31, got 39`. `PatchAK2C.zip` a la même limite : ne l’utilise pas avec cette version.

## Notes de version

Consulte les [notes de version](RELEASE_NOTES-EN-FR.md).

## Contenu du dépôt

- `BepInEx/plugins/ArchipelagoRandomizer/` — plugin du mod et DLL dont il dépend.
- `K2CArchipelagoRandomizer.zip` — DLL du plugin du mod et dépendances nécessaires à l’exécution.
- `PatchAK2C.zip` — fichiers BepInEx pour la version 2.4.3 du jeu uniquement. Inutile avec la 2.5.4.
- `kingdomtwocrowns.apworld` — monde Archipelago à installer pour générer une partie en local.
- `worlds/kingdomtwocrowns/` — sources de l’APWorld.
- `src/Mod/` — sources du plugin BepInEx.

## Installer BepInEx

Utilise [BepInEx 6.0.0-be.793 KTC Fix](https://github.com/abevol/KTC-ModDevLibs/releases/tag/bepinex-be.793-ktc.1), une version communautaire de l’auteur du mod Royal Regalia. Ce n’est pas une version officielle de BepInEx.

1. Ferme le jeu. Si un ancien BepInEx est installé, supprime `BepInEx/core` et `BepInEx/interop` du dossier du jeu.
2. Décompresse le zip dans le dossier contenant `KingdomTwoCrowns.exe`, en remplaçant les fichiers existants.
3. Lance le jeu une fois et patiente. Le premier lancement crée les fichiers de `BepInEx/interop` et peut prendre plusieurs minutes.

## Installer le mod

1. Installe BepInEx comme indiqué ci-dessus.
2. Copie le dossier `BepInEx/plugins/ArchipelagoRandomizer` de ce dépôt dans le dossier `BepInEx/plugins` du jeu.
3. Pour générer une partie Archipelago en local, installe `kingdomtwocrowns.apworld` dans l’Archipelago Launcher avec **Install APWorld**. Tu peux aussi double-cliquer sur le fichier `.apworld`. Consulte le [guide de configuration Archipelago](https://archipelago.gg/tutorial/Archipelago/setup_en#playing-with-custom-worlds). Le fichier `.apworld` sert au générateur ; les DLL du mod doivent être dans le jeu.
4. Lance le jeu, saisis l’adresse et le port du serveur, le nom du slot et le mot de passe éventuel dans le panneau de connexion, puis charge la graine générée. Le mode DeathLink se choisit dans le YAML généré.

## À l’écran

- Le chat Archipelago, les indices et tes objets s’affichent en bas à droite pendant 15 secondes. Ouvre le menu pause pour revoir les derniers.
- En haut à gauche s’affichent le nombre de personnes de chaque type sur toutes les îles réunies, ainsi que tes catapultes, et le prochain nombre qui envoie un check. Une île quittée garde le nombre qu’elle avait à ton départ, jusqu’à ton retour. Les pièces en banque ne comptent que pour l’île actuelle. Appuie sur F7 pour le masquer, ou change la touche avec `CountsKey` dans `BepInEx/config/APKingdom2Crown.cfg`.
- L’option `tree_checks` ajoute des checks pour les arbres abattus, comptés au total sur toutes les îles et tous les règnes. `max_trees_milestone` (100 par défaut) fixe le plus grand nombre demandé.

## DeathLink

Choisis un mode dans le YAML : **Désactivé**, **DeathLink** (perdre toutes les pièces transportées quand un joueur lié meurt), **DeathLink Hard** (la couronne tombe, mais tu peux la ramasser) ou **DeathLink Extreme** (tu perds la couronne pour de bon et le règne se termine). Si DeathLink est activé, perdre la couronne pour de bon est aussi signalé à Archipelago, sauf si un DeathLink reçu en est la cause. Un DeathLink reçu pendant la pause s’applique à la reprise. Le panneau de connexion ne remplace pas le choix du YAML.

BepInEx crée les fichiers d’interop IL2CPP du jeu lors du premier lancement. Ne copie pas les dossiers `interop`, les journaux, le cache ou les fichiers de configuration personnels d’une autre installation.

## Compiler les sources

Installe le SDK .NET 6 et BepInEx comme indiqué ci-dessus, puis lance le jeu une fois afin que BepInEx génère `BepInEx/interop`. Compile ensuite le projet :

```powershell
dotnet build src/Mod/APKingdom2Crown.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Kingdom Two Crowns"
```

`GameDir` peut désigner un autre emplacement du jeu. Le projet utilise les assemblages interop générés et les fichiers core de BepInEx présents dans cette installation.

## Journaux et dépannage

Après le lancement, consulte `BepInEx/LogOutput.log`. Pour signaler un problème, joins ce journal et indique la version du jeu, de BepInEx et du serveur Archipelago. N’envoie pas de sauvegarde ni de mot de passe.

## Composants tiers

BepInEx est un projet séparé distribué sous licence LGPL-2.1. `PatchAK2C.zip` redistribue les fichiers BepInEx `core` et le patcher de gestionnaire de configuration provenant du modpack de test ; installe d’abord BepInEx comme indiqué ci-dessus. Les DLL de dépendances incluses conservent leurs licences respectives ; voir [THIRD_PARTY.md](THIRD_PARTY.md).



