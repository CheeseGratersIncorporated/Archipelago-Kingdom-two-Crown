# Release notes / Notes de version

## English

### 0.4.0

Generate a new game. Plugin and APWorld must both be 0.4.0.

- New `campaign` option: Europe, Shogun, Dead Lands or Norse Lands. Each one only has the mounts, hermits, chests, portals and islands that exist in it. Norse Lands has six islands.
- Removed checks that could never be completed: mounts that are in no campaign.
- Catapult checks count every island together, so 4, 6 and 10 can now be completed. New check: Catapults 8.
- Liberating any island now requires the iron keep. Portals and lighthouses require the castle keep.
- Knight checks above 7 require the Warrior hermit.
- Gem purchases are only in logic once received Gem Packs cover any buying order. Gem Packs always give 3 gems.
- Farmer checks start in smaller steps: 2, 4, 6, 8, 12 and 16 replace 5, 10 and 15.
- New limits for people and treasury milestones. Treasury checks can now go up to 1000 banked coins (`max_treasury_milestone`, default 150).
- New Norse Lands checks for the number of people carrying shields (`shield_checks`).
- Built for game version 2.5.4, which needs a newer BepInEx. See the README.
- Chest checks are sent in solo games. In 0.3.7 they used a call the game only makes for online co-op guests.
- Stone and Iron Technology now control what can be built. In 0.3.7 the host's game ignored them.
- Statues and mounts can be bought with gems before their "Use" item arrives. The item is still needed to use them.
- Gems you were carrying when you lost the crown are returned in the next reign, including gems the Greed were still running off with.
- Changing island no longer counts as destroying a portal. The check is sent when the game itself records the portal as destroyed.
- Coins and gems are no longer given again after reconnecting.
- Received coins and gems go into your own bag. Before, solo games could put them in the unused second monarch's bag.
- Archipelago chat, hints and your items are shown in-game.
- People counts are shown on screen (F7 hides them).
- People checks add up everyone on all your islands instead of using the best single island.
- Resident checks no longer count inactive peasants.
- DeathLink Extreme now ends the reign (it only played a hit sound), and losing your crown is now sent to the other players.
- New checks for trees cut down (`tree_checks`, `max_trees_milestone`).
- New `wall_lock` option (default off): no walls can be built until the "Basic Walls" item arrives.
- New checks for archer towers standing, over all islands (`tower_checks`, `max_towers_milestone`).
- New `boat_locks` option (default off): each island after the first stays locked until its "Island 2 Boat" to "Island 6 Boat" item arrives.
- New Norse Lands checks for the four puzzle artifacts (`artifact_checks`).
- Treasury checks still work after loading a save, changing island or losing the crown. Before, the banked coins read as 0.
- Removed the numpad debug keys and Castle Unlock T7, which did nothing.

### 0.3.7

Generate a new game to use the updated names and logic.

### Mod plugin

- Coin and gem chest checks complete when the chest finishes opening.
- Checks are saved locally per Archipelago seed and slot. Checks already recorded locally or confirmed by the server are not resent after reconnecting.
- Leaving by boat does not count as destroying a portal.
- Resident checks count peasants on the current island only; population milestones use the highest island peak instead of adding peaks across islands.
- Stone and iron technology restrictions are applied after the game's update logic.
- Each mount unlock check is sent by that individual mount's payment hook after it is purchased with gems.

### Archipelago world

- “Single Gold Coin” filler awards one coin.
- “Norselands Island 6 Wolf Unlocks” checks the Blue Wolf purchase on Norselands island 6. Island 5 Liberation is not required for this check.
- IDs for renamed items and locations remain unchanged.

## Français

### 0.4.0

Il faut générer une nouvelle partie. Le plugin et l’APWorld doivent tous deux être en 0.4.0.

- Nouvelle option `campaign` : Europe, Shogun, Dead Lands ou Norse Lands. Chaque campagne n’a que ses propres montures, ermites, coffres, portails et îles.
- Suppression des checks impossibles : montures absentes des campagnes.
- Les checks de catapultes additionnent toutes les îles, donc 4, 6 et 10 sont maintenant possibles. Nouveau check : 8 catapultes.
- Libérer une île exige le donjon de fer. Les portails et les phares exigent le donjon.
- Les Gem Packs donnent toujours 3 gemmes, et la logique en tient compte pour les achats en gemmes.
- Les checks de fermiers commencent par de plus petits paliers : 2, 4, 6, 8, 12 et 16 remplacent 5, 10 et 15.
- Nouvelle option `wall_lock` (désactivée par défaut) : aucun mur ne peut être construit avant la réception de l’objet « Basic Walls ».
- Nouveaux checks pour les tours d’archers debout, sur toutes les îles (`tower_checks`, `max_towers_milestone`).
- Nouvelle option `boat_locks` (désactivée par défaut) : chaque île après la première reste verrouillée jusqu’à la réception de son objet « Island 2 Boat » à « Island 6 Boat ».
- Nouveaux checks de Norse Lands pour les quatre artefacts à énigme (`artifact_checks`).
- Nouvelles limites pour les paliers d’habitants et de trésorerie. Les checks de trésorerie peuvent maintenant aller jusqu’à 1000 pièces en banque (`max_treasury_milestone`, 150 par défaut).
- Les gemmes transportées au moment de perdre la couronne sont rendues au règne suivant, y compris celles que les Greed étaient en train d’emporter.
- Changer d’île ne compte plus comme une destruction de portail. Le check est envoyé quand le jeu enregistre lui-même la destruction.
- Les pièces et les gemmes ne sont plus redonnées après une reconnexion.
- Les pièces et les gemmes reçues vont dans ta propre bourse. Avant, en solo, elles pouvaient aller dans celle du second monarque inutilisé.
- Le chat Archipelago, les indices et tes objets s’affichent en jeu.
- Le nombre de personnes s’affiche à l’écran (F7 pour le masquer).
- Les checks de personnes additionnent toutes tes îles au lieu de prendre la meilleure île.
- Les checks d’habitants ne comptent plus les paysans inactifs.
- DeathLink Extreme termine maintenant le règne (il ne jouait qu’un son), et la perte de ta couronne est maintenant envoyée aux autres joueurs.
- Nouveaux checks pour les arbres abattus (`tree_checks`, `max_trees_milestone`).
- Les checks de trésorerie marchent encore après un chargement, un changement d’île ou la perte de la couronne. Avant, les pièces en banque étaient lues comme 0.
- Suppression des touches de débogage du pavé numérique et de Castle Unlock T7.
- Nouveaux checks de Norse Lands pour le nombre de personnes portant un bouclier (`shield_checks`).
- Compilé pour la version 2.5.4 du jeu, qui demande un BepInEx plus récent. Voir le README.
- Les checks de coffres sont envoyés en solo. La 0.3.7 utilisait un appel réservé aux invités en coop en ligne.
- Les technologies de pierre et de fer contrôlent vraiment les constructions. La 0.3.7 n’avait pas d’effet chez l’hôte.

### 0.3.7

Il faut générer une nouvelle partie pour prendre en compte les noms et la logique mis à jour.

### Plugin du mod

- Les checks des coffres de pièces et de gemmes sont validés quand l’ouverture du coffre est terminée.
- Les checks sont sauvegardés localement par graine et slot Archipelago. Ceux déjà enregistrés localement ou confirmés par le serveur ne sont pas renvoyés après reconnexion.
- Un départ en bateau ne compte pas comme une destruction de portail.
- Les checks d’habitants comptent les paysans de l’île actuelle uniquement ; les seuils utilisent le pic le plus élevé d’une île au lieu d’additionner les pics de plusieurs îles.
- Les restrictions des technologies de pierre et de fer sont appliquées après la logique de mise à jour du jeu.
- Le check de chaque monture est envoyé par le hook de paiement de cette monture, après son achat avec des gemmes.

### Monde Archipelago

- Le filler « Single Gold Coin » donne une pièce.
- « Norselands Island 6 Wolf Unlocks » vérifie l’achat du Blue Wolf sur l’île 6 de Norselands. La libération de l’île 5 n’est pas requise pour ce check.
- Les identifiants des objets et localisations renommés restent inchangés.
