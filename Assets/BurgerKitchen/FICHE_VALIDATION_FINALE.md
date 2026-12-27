# Validation finale — Cooking VR (burger) — fiche de défense orale

Tout est testé avec le **XR Interaction Simulator** (pas de casque). Dis-le franchement : « testé au simulateur ».

## AA1 — Fondamentaux (théorie, reliée au projet)
- **C1 Architecture et cycle du moteur.** Unity = boucle de jeu image par image : `Awake` → `OnEnable` → `Start` (une fois), puis à chaque frame : entrées → `Update` → physique (`FixedUpdate`, pas fixe de 0,02 s) → `LateUpdate` → rendu (URP). Systèmes : physique (PhysX), rendu URP, Input System, XR (OpenXR + XRI), NavMesh (clients), UI (Canvas). *Projet :* `Customer` utilise le NavMesh, `Grabbable` la physique, `GameManager` s'abonne aux événements dans `OnEnable`/`OnDisable`.
- **C2 Concepts XR.** *Immersion* : la vue stéréo remplit le champ de vision. *Présence* : la sensation d'être là (échelle 1:1, mains qui suivent). *Suivi du mouvement* : le casque et les manettes envoient position + rotation, 6 degrés de liberté. *Projet :* tête = XR Origin > Camera Offset > Main Camera (Tracked Pose Driver) ; mains = manettes ; avatar qui suit.
- **C3 Physique 2D / 3D.** 2D : `Rigidbody2D`, `Collider2D`, plan X/Y. 3D : `Rigidbody`, `Collider`, trois axes. *Projet 3D :* cuisine en volume, objets saisis et lancés dans l'espace, VR = 3D obligatoire. Composants : Rigidbody (masse, gravité, kinematic), BoxCollider/CapsuleCollider, triggers (`OnTriggerEnter`), `Physics.OverlapBox`.
- **C4 Matériel et chaîne d'interaction.** Casque (écrans + capteurs de tête), manettes (boutons, joystick, suivi), capteurs/caméras. Chaîne : *entrée* (mouvement, grip) → runtime **OpenXR** → Unity (**Input System** : actions) → **XRI** (sélection, saisie) → mon code (`Grabbable`, `Plate`...) → *retour utilisateur* : image rendue dans le casque, son, (vibration non implémentée).
- **C5 Objets, composants, scènes, hiérarchie.** GameObject = conteneur vide ; composants = comportements (Transform, Renderer, Collider, Rigidbody, scripts). Scène `BurgerKitchen` : `Kitchen`, `DiningRoom`, `Environment`, `XR Origin`, `HUD`, `GameManager`, `VR_Sockets`. Prefabs = objets réutilisables (ingrédients, assiette, client) instanciés par `ItemDispenser`/`CustomerSpawner`. Parenté = les enfants suivent leur parent (assiette → ingrédients ; rig → caméra et mains).

## AA2 — Scène, scripts, interactions
- **C1 Scène.** Hiérarchie par zones (cuisine / salle / joueur / interface), noms clairs, prefabs, matériaux.
- **C2 Scripts.** Une responsabilité par script (`Cookable`, `Sliceable`, `Plate`, `Order`...). Cycle de vie respecté.
- **C3 Communication et instanciation.** *Événements C#* (`GameEvents` : message, score, client servi) → le GameManager réagit sans que les scripts se connaissent (couplage faible). `Instantiate`/`Destroy` : ingrédients, clients, tranches.
- **C4 Physique et collisions.** Rigidbody + colliders, `IgnoreCollision` (objet tenu / joueur), triggers (poubelle), `OverlapBox` (zones de cuisson, planche, service).
- **C5 Entrées, événements.** Clavier/souris (`InputShim`), manettes VR, événements XRI (select/activate).
- **C6 Caméra, personnage, animation.** Caméra = tête VR ; `Animator` des clients (Idle/Walk/Eat, paramètres `Speed`, `IsEating`) ; NavMeshAgent.

## AA3 — VR
Voir `README_VR.md` : XR Origin (Floor, échelle 1), entrées spatiales (grip, joysticks), XR Grab Interactable + `VRGrabBridge`, Sockets (assiette, couteau), locomotion + collision du corps, avatar humanoïde.

## AA4 — Diagnostic et correction (C1)
Méthode : **symptôme → hypothèse → localisation de la cause → correction → vérification → pourquoi ça marche.** Outils : `VRDiagnostics` (contrôle auto au lancement + panneau **F1**), Console, Hierarchy/Inspector en Play.

| Symptôme | Hypothèse | Cause trouvée | Correction | Vérification |
|---|---|---|---|---|
| « Il n'y a pas de manette » | Le rig VR n'est pas dans la scène | Menu VR jamais lancé : scène encore en mode clavier | Lancer *Burger Kitchen > VR > Ajouter la VR* | XR Origin visible dans la Hierarchy, mains visibles au Play |
| La vue tourne mais on ne se déplace pas | Mauvaise touche ou locomotion bloquée | Dans le simulateur, WASD déplace la *tête*, pas le rig ; joystick = Shift + WASD | Plan B `VRKeyboardFallback` (flèches) ; test sans `VRBodyCollision` | On avance, F1 : la position du rig change |
| HUD illisible/invisible en VR | Canvas « Screen Space » inadapté au casque | Pas de « écran » en VR : le canvas colle à la caméra | Canvas passé en **World Space** sur le mur | Texte lisible à 2-3 m |
| Objet saisi qui pousse le joueur | Collision main/corps | Collider de l'objet tenu contre le joueur | `Physics.IgnoreCollision` pendant la saisie | Plus de poussée, collision rétablie au lâcher |
| Ingrédient qui reste « saisi » sur l'assiette | Deux systèmes de saisie en conflit | L'assiette fige l'ingrédient pendant que XRI l'a encore sélectionné | `VRGrabBridge` désactive l'interactable quand `Grabbable` est désactivé ; un Socket compte comme « posé », pas « tenu » | Ingrédient empilé, `IsHeld` faux (F1) |
| Objet jeté qui disparaît sous le sol | Pas de limite du monde | Aucun garde-fou | `RobustnessGuard` : retour au plan de travail | Lancer un objet hors de la pièce → il revient |
| Inconfort en marche continue | Conflit vue/oreille interne | Mouvement visuel sans mouvement du corps | Vignettage dynamique + rotation par crans + vitesse limitée (2 m/s) | Touches V (vignette) / B (snap) pour comparer |

*Pourquoi les corrections marchent :* chaque correction supprime la cause (mauvais mode de rendu, collision, état en double...) et non le symptôme ; vérifiée dans le panneau F1 ou en rejouant le scénario.
*Comparer plusieurs solutions :* confort → téléportation (zéro inconfort, moins immersif) vs marche continue + vignette (plus naturel, un peu plus risqué) vs snap turn (confortable, moins fluide) → choix : marche continue + vignette + snap.

## AA5 — Application complète
- **C1 Complétude.** Parcours du début à la fin : démarrage → clients arrivent avec une commande → prendre/couper/cuire/assembler → servir → score → **objectif : 5 clients servis** → écran « BRAVO » → bouton rouge pour rejouer. (Objectif réglable : `GameManager.customersToServe`.)
- **C2 Articulation des mécaniques.** Les systèmes dépendent les uns des autres : ingrédient saisi (XRI) → cuisson (zone) → assiette (socket/empilement) → service (zone) → score (événements) → fin de partie. La locomotion mène aux postes de travail ; le HUD affiche l'état.
- **C3 Cohérence.** Une idée simple : « tu es cuisinier, sers 5 burgers conformes aux commandes ». Environnement, interactions et score vont dans le même sens.
- **C4 Robustesse.** `RobustnessGuard` (objets perdus), `VRDiagnostics` (config), garde-fous des scripts (null checks), redémarrage propre (`Restart()` détruit et recrée).
- **C5 Maîtrise.** Tu dois pouvoir expliquer : `Grabbable` ↔ `VRGrabBridge`, pourquoi les événements, pourquoi les sockets, pourquoi le rig se déplace et pas la caméra.

## AA6 — Évaluation critique de l'expérience (C1)
Critères : **confort, ergonomie, efficacité, immersion.**
- **Interaction : grip pour saisir.** Naturel (on « serre » l'objet), peu fatigant. *Alternative :* gâchette (plus précise, moins naturelle).
- **Locomotion : marche continue + vignette + snap turn.** *Efficacité* : on rejoint vite les postes. *Confort* : vignette et snap réduisent le mal des simulateurs. *Limite :* certaines personnes sensibles préfèrent la téléportation.
- **Hauteurs :** plans de travail à ~0,9 m, planche à hauteur de coude : bras au repos, peu de fatigue.
- **HUD en World Space** (mur du fond) : lisible, mais oblige à lever la tête ; amélioration : tableau mobile sur le poignet.
- **Coupe au couteau par geste** : très immersif (efficacité moyenne, le geste doit être franc) ; solution de secours F au simulateur.
- **Limites honnêtes :** testé au simulateur, pas avec un casque réel ; pas de retour haptique ; avatar minimal en primitives ; pas de mode assis ; pas de test avec plusieurs personnes.
- **Améliorations :** vibrations à la saisie/coupe, mode assis (réglage de hauteur), suivi des mains (XR Hands), sons spatialisés (cuisson), tutoriel guidé, tests utilisateurs (questionnaire de confort type SSQ).

## Démo conseillée (2 minutes)
1. Play → touche **F1** (diagnostic, FPS) → montrer le contrôle auto dans la Console.
2. Prendre un ingrédient (grip) → le poser sur la planche → couper (F) → cuire → assembler → servir.
3. Montrer **V** (vignette) et **B** (snap/continu) pour AA4/AA6.
4. Finir la partie : écran BRAVO → bouton rouge.
