# Cooking VR — AA3 (Configuration VR et scène immersive)

Projet = AA1 + AA2 + AA3 uniquement.

## Installation (une seule fois)
1. Copier le dossier `Assets` du zip dans le projet Unity (6.x, URP). Menu **Burger Kitchen > Construire la cuisine complète** si la scène n'existe pas encore.
2. **Window > Package Management > Package Manager > Unity Registry** : installer **XR Interaction Toolkit 3.x** (accepter le Input System si Unity le demande, puis redémarrer).
3. Dans XR Interaction Toolkit > onglet **Samples** : **Import** « **Starter Assets** » et « **XR Interaction Simulator** ».
4. Ouvrir la scène `BurgerKitchen` (conseil : Ctrl+D pour en garder une copie clavier/souris).
5. Menu **Burger Kitchen > VR > Ajouter la VR (XR Interaction Toolkit) à la scène**.
6. **Play**. Aucun casque nécessaire : le **XR Interaction Simulator** simule casque et manettes.

## Simulateur (sans casque)
- Tab : alterner entre « déplacer la tête/le corps » et « contrôleur ».
- `[` / `]` : sélectionner la manette gauche / droite. Grip/Trigger : boutons du simulateur (voir son panneau).
- Pas de réaction ? Cliquer dans la fenêtre Game, vérifier que l'Input System est actif et que **XRI Default Input Actions** est dans l'Input Action Manager de l'XR Origin.

## Ce qui a été fait (critères AA3)
| Critère | Réalisation |
|---|---|
| C1 Configuration / spatialisation | XR Origin (Camera Offset + Main Camera + Tracked Pose Driver), **Tracking Origin = Floor**, échelle (1,1,1), 1 unité = 1 m, point de départ au sol de la cuisine, une seule caméra MainCamera + un seul AudioListener, XR Interaction Manager, simulateur XR |
| C2 Entrées spatiales | position/rotation des manettes, **grip** = saisir/utiliser, **joystick gauche** = marcher, **joystick droit** = tourner (XRI Default Input Actions) ; boutons des plaques, caisses et bouton rouge « Recommencer » via XR Simple Interactable |
| C3 Saisie / manipulation | **XR Grab Interactable** sur ingrédients, assiette et couteau ; `VRGrabBridge` prévient `Grabbable` (donc assiette, cuisson, service continuent de marcher) ; coupe au couteau par geste (`KnifeCutter`) |
| C4 Ancrage / locomotion | **XR Socket Interactor** (assiettes sur les 3 emplacements de service et le plan de montage, couteau sur son support) ; locomotion continue + rotation (Starter Assets) ; `VRBodyCollision` : pas de traversée des murs/meubles |
| C5 Représentation | `VRAvatar` : humanoïde en primitives (tête, torse, jambes, bras, mains) qui suit casque et manettes |
| AA1.C2 / C4 | voir fiche orale |

## Revenir au mode clavier/souris
Désactiver `XR Origin (XR Rig)` et `XR Interaction Simulator`, réactiver l'objet `Player` (remettre le tag Player). Le HUD VR est en World Space (tableau sur le mur du fond).

## Plan B clavier (simulateur)
- Flèches haut/bas : avancer/reculer (direction du regard) ; flèches gauche/droite : tourner. (`VRKeyboardFallback`, ajouté automatiquement au Play.)
- Couteau tenu + aliment sur la planche : touche **F** = coup de couteau (ou geste de haut en bas).

## Validation finale (AA4 à AA6) — ce qui a été ajouté
- **AA4** : `VRDiagnostics` (contrôle auto + panneau F1), `VRComfort` (vignettage, snap/continu : V et B), journal de problèmes dans `FICHE_VALIDATION_FINALE.md`.
- **AA5** : objectif « 5 clients servis » + écran de victoire (`GameManager.customersToServe`), `RobustnessGuard` (objets perdus).
- **AA6** : analyse critique confort/ergonomie dans `FICHE_VALIDATION_FINALE.md`.
- Ces scripts s'ajoutent tout seuls au Play : aucune manipulation dans l'éditeur.
