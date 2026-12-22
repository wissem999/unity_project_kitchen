# Guide d'évaluation – Suivi 2 (Projet Pizza)

Thème : une cuisine, un chef qui construit une pizza, la fait cuire et la sert à des clients.

## AA1.C3 – Physique 2D/3D
**Attendu (niveau A)** : distinguer précisément 2D/3D et justifier la physique 3D.
- **Où** : le chef a un `Rigidbody` (contraintes de rotation) + `CapsuleCollider` ; les ingrédients tombent (gravité) et s'empilent ; le plan de travail et le sol ont des `BoxCollider` ; `OvenZone` est un `BoxCollider` **trigger** (`OnTriggerEnter/Exit`) ; `Physics.Raycast` pour saisir un ingrédient et cliquer la porte, intersection rayon/plan pour le glisser ; `OnCollisionEnter` : un ingrédient tombé au sol est détruit après 3 s.
- **2D vs 3D** : 2D = `Rigidbody2D`, `Collider2D`, `Physics2D`, plan X/Y. 3D = `Rigidbody`, `Collider`, `Physics`, axes X/Y/Z.
- **Justification 3D** : cuisine en volume, profondeur, caméra à la première personne, colliders de maillage, empilement des ingrédients, déplacement dans l'espace.

## AA2.C1 – Construction et organisation de la scène
- Hiérarchie : `_Managers` (GameManager, CustomerSystem), `_World` (Kitchen : sol, murs, comptoirs, four, NavMesh), `_Player` (Chef + caméra), `_UI` (Canvas), `_Lighting` (lumière, Global Volume).
- Assets rangés : `Assets/Scripts`, `Assets/Materials`, `Assets/Prefabs`, `Assets/Scenes`.
- Composants pertinents : NavMeshSurface sur le sol, lumière ponctuelle du four, prefab Customer.

## AA2.C2 – Scripting et comportement des objets
- Une responsabilité par script (RecipeManager = recette, OvenController = cuisson, CustomerManager = file de clients, GameSession = pause…).
- Cycle de vie : `Awake` (singleton, init) → `OnEnable/Start` (références en cache) → `Update` (entrées) → `OnDisable/OnDestroy` (nettoyage).
- Communication par **événements C#** (`OnPizzaAssembled`, `OnPizzaReady`, `OnPauseChanged`) : peu de dépendances.
- Coroutines : cuisson, réinitialisation de la commande.

## AA2.C5 – Entrées, événements et interactions
| Entrée | Effet |
|---|---|
| 1 / 2 / 3 | fait apparaître pâte / sauce / fromage |
| Clic-glisser | déplace et dépose l'ingrédient |
| Clic sur la porte | ouvre / ferme le four |
| F | lance la cuisson |
| C | change de vue |
| Échap | pause |

**Chaîne d'événements** : ingrédient posé → `AddStep` → `OnPizzaAssembled` → four ouvert + F → cuisson → `MarkBaked` → `OnPizzaReady` → client servi → `ResetOrder`.

## AA2.C6 – Caméra, personnage et animation
- Caméra 1re personne enfant du chef + `ChefHeadBob` (balancement selon la vitesse du Rigidbody).
- `CameraSwitcher` (C) : vue de dessus, le corps du chef devient visible, balancement coupé.
- Four : porte animée (Slerp), lumière vacillante pendant la cuisson.
- Clients : `NavMeshAgent` (marche), Animator (Idle/Walk/Happy/Angry) ou animation procédurale, barre de patience.

## Cycle de vie (tableau)
| Méthode | Usage dans le projet |
|---|---|
| Awake | GameSession : singleton, reset du temps |
| Start | OvenController : cache RecipeManager |
| Update | lecture des touches, clic porte |
| OnTriggerEnter/Exit | chef à portée du four |
| OnCollisionEnter | ingrédient au sol |
| OnDestroy | GameSession : remise de timeScale |

## Questions probables à l'oral
1. Pourquoi la physique 3D et pas 2D ? → voir C3.
2. Différence entre collider normal et trigger ? → le trigger détecte sans bloquer (OvenZone).
3. Pourquoi des événements plutôt que des références directes ? → découplage.
4. À quoi sert `Time.timeScale = 0` ? → pause de la physique et des animations.
5. Comment le client trouve son chemin ? → NavMesh + NavMeshAgent.

**Conseil** : testez tout dans Unity et soyez capable d'expliquer chaque script avec vos mots.
