# Burger Kitchen – Étape 1 (placeholders)

## Installation (2 min)
1. Copier le dossier `Assets/BurgerKitchen` dans le dossier `Assets` de ton projet Unity.
2. `Window > Package Manager` : installer **AI Navigation** (obligatoire pour les clients).
3. Menu **Burger Kitchen > Construire la cuisine complète** → génère matériaux, prefabs, scène `BurgerKitchen.unity` (ajoutée aux Build Settings) et bake le NavMesh.
4. Play.

> Si le menu n'apparaît pas : regarde la Console (erreur de compilation éventuelle, à m'envoyer).
> Si le NavMesh n'a pas été bake : `GameObject > AI > NavMesh Surface` sur un objet vide, puis **Bake**.

## Mise à jour AA2 (animation + événements)
- **Menu Burger Kitchen > Ajouter l'animation des clients (Animator)** : crée l'Animator Controller (Idle / Walk / Eat),
  les 3 clips et l'ajoute au prefab Customer. Pas besoin de reconstruire la scène.
- `Customer` pilote l'Animator : `Speed` (vitesse du NavMeshAgent) et `IsEating`.
- `GameEvents` : événements C# (message, score). Les scripts les déclenchent ; `GameManager` s'y abonne
  (OnEnable / OnDisable) => communication découplée. Le chrono est désactivé par défaut (`useTimer`).

## Contrôles
ZQSD / WASD / flèches : marcher · Souris : regarder · Clic : prendre / poser · Clic droit : lancer ·
E : utiliser (caisses, boutons, couteau) · R : recommencer · Échap : libérer la souris

## Recette du hamburger
1. **E** sur les caisses : Pain (bas puis haut en alternance), Viande, Tomates, Piments, Pommes de terre.
2. **Plaque** : allumer le bouton (E), poser le steak dans la poêle → cru → cuit (≈10 s) → brûlé (≈22 s).
3. **Planche** : poser tomate / piment / pomme de terre dessus, prendre le couteau, **E** x3 pour découper
   (tomate → 4 rondelles, piment → 5 rondelles, pomme de terre → portion de frites crues).
4. **Friteuse** : allumer, poser les frites crues (≈8 s → dorées).
5. **Assiette** : poser dans l'ordre pain du bas → steak cuit → tomate / piment → pain du haut ; les frites se placent sur le côté.
6. Poser l'assiette sur un **pad vert** du comptoir devant un client qui attend. Score + bonus de rapidité.
7. Poubelle : tout objet lâché dedans est détruit.

## Où sont les notions du cours
| Notion | Où |
|---|---|
| Physique | `Rigidbody` sur tous les objets, lancer (`AddForce`), `Grabbable` (kinematic quand tenu) |
| Collisions | `BoxCollider`, `Zone.Find` (`Physics.OverlapBox`), `OnTriggerEnter/Stay` dans `TrashBin`, `Physics.IgnoreCollision` |
| Transformations | `Grabbable.Update` (Lerp/Slerp), `Knife` (animation), `Sliceable.Squash`, `StationSwitch` (rotation du bouton), `WorldBillboard` |
| Recherche / manipulation de GameObjects | `transform.Find("HoldPoint")`, `GameObject.FindWithTag("Player")`, `FindObjectsByType` (GameManager), `GetComponentInParent` |
| Instanciation / destruction | `ItemDispenser`, `Sliceable.Slice`, `CustomerSpawner`, `TrashBin`, `ServeSpot` |
| Entrées utilisateur | `InputShim` (nouvel Input System ou ancien, auto) |
| AI Navigation | `Customer` (NavMeshAgent), `CustomerSpawner` (NavMesh.SamplePosition), NavMeshSurface bakée |
| Interface utilisateur | `HUDController` (Canvas Screen Space) + bulles de commande (Canvas World Space) |

Tout le code est dans le namespace `BurgerKitchen` pour éviter les conflits avec les scripts de tes coéquipiers
(`GameManager`, `Plate`, `Customer`... existent peut-être chez eux).
