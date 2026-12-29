# Architecture & Project Organization — Unified Kitchen VR (`integration2`)

## 1. Clean Asset Folder Structure

```text
unity_project_kitchen/
├── AGENTS.md                                  # Antigravity MCP operating rules
├── README_INTEGRATION.md                      # Quickstart guide for the 4 unified kitchens
├── Docs/
│   ├── FICHE_VALIDATION_FINALE.md             # Full AA1–AA6 oral defense & rubric validation
│   └── ARCHITECTURE_AND_PROJECT_STRUCTURE.md  # This architecture reference
├── Packages/
│   └── manifest.json                          # Unity 6 URP + XRI 3.6.1 + OpenXR + MCP for Unity
└── Assets/
    ├── Integration/                           # UNIFIED FRAMEWORK (Shared across all 4 kitchens)
    │   ├── Editor/
    │   │   ├── KitchenIntegrationSetup.cs     # Auto-setup on first Unity open
    │   │   ├── UnifiedKitchenSceneBuilder.cs  # Clones master kitchen + avatars for Pizza & Burger + wires XRI sockets
    │   │   └── UnifiedProjectVerifier.cs      # Automated 20/20 rubric audit across all 4 scenes
    │   └── Scripts/
    │       ├── Core/
    │       │   ├── KitchenLevelMenuManager.cs # Universal VR + Desktop Level Select & Comfort Menu
    │       │   └── UnifiedKitchenMode.cs      # KitchenDishMode & DishItemKind shared enums
    │       ├── VR/
    │       │   ├── UnifiedVRComfortPro.cs     # Dynamic Tunneling Vignette + Snap/Smooth Turn + Seated/Standing + Teleport
    │       │   ├── UnifiedVRHapticsPro.cs     # OpenXR haptic impulses on grab, socket, cook, slice, serve, menu
    │       │   ├── UnifiedVRRobustnessPro.cs  # Auto-recovery for dropped/out-of-bounds items
    │       │   ├── UnifiedVRDiagnosticsPro.cs # Live F1 VR diagnostics overlay + auto scene health audit
    │       │   └── UnifiedXRSocketBridge.cs   # Official XRSocketInteractor bridge & haptic snap feedback
    │       └── Dishes/
    │           ├── UnifiedDishItemPro.cs      # XR-grabbable dish/ingredient base component
    │           ├── UnifiedDispenserPro.cs     # Auto-refilling ingredient dispensers
    │           ├── UnifiedPizzaStationPro.cs  # Level 3 (Israa): XRI Socket Pizza Assembly Plate
    │           ├── UnifiedPizzaOvenPro.cs     # Level 3 (Israa): XRI Socket Pizza Oven + Bake light/button
    │           ├── UnifiedBurgerGrillPro.cs   # Level 4 (Sara): XRI Socket Burger Grill
    │           ├── UnifiedBurgerCuttingBoardPro.cs # Level 4 (Sara): XRI Socket Board + VR Knife slicing
    │           └── UnifiedBurgerPlatePro.cs   # Level 4 (Sara): XRI Socket 5-layer Burger Plate
    ├── Game/                                  # UNIFIED SCENES & SHARED RESTAURANT CORE
    │   ├── Scenes/
    │   │   ├── XR Menu.unity                  # 0. Main VR Level-Select Hub
    │   │   ├── FriedChicken_VR.unity          # 1. Level 1 — Fried Chicken (Wissem)
    │   │   ├── SandwichWrap_VR.unity          # 2. Level 2 — Sandwich Wrap (Mahdi)
    │   │   ├── PizzaOven_VR.unity             # 3. Level 3 — Pizza Oven (Israa — Unified Restaurant + Avatars)
    │   │   └── BurgerKitchen_VR.unity         # 4. Level 4 — Burger Kitchen (Sara — Unified Restaurant + Avatars)
    │   ├── Scripts/
    │   │   ├── GameManager/GameManagerPro.cs  # Unified 4-mode game loop, score, orders, win events
    │   │   ├── Customers/CustomerPro.cs       # Unified animated humanoid customer avatar AI + speech bubble
    │   │   ├── UI/GameUIPro.cs                # Unified dynamic HUD adapting to all 4 recipes
    │   │   ├── Cooking/                       # Fried Chicken stations & TrashBinPro
    │   │   ├── Sandwich/                      # Mahdi's Sandwich Wrap scripts (PanCooking, WrapAssembly, XRFoodItem...)
    │   │   ├── VR/                            # Core XR sockets, grab bridge, camera height, teleport
    │   │   ├── Audio/                         # AudioPro SFX manager
    │   │   └── Legacy/                        # Archived desktop prototype scripts
    │   └── Editor/                            # Restaurant, VR, and Sandwich setup/test utilities
    ├── CuteMagic_Room/                        # Shared 3D restaurant kitchen decor & props
    ├── Food/                                  # Sandwich Wrap 3D models & prefabs
    ├── PizzaKitchen/                          # Israa's Pizza URP materials & original reference scene
    ├── BurgerKitchen/                         # Sara's Burger scripts, reference scene & original docs
    ├── Survivalist/                           # Humanoid customer avatar meshes & animations
    └── Samples/                               # Official XRI 3.6.1 & XR Hands 1.10.0 Starter Assets
```

## 2. Unified Restaurant Architecture Pattern

```text
                ┌───────────────────────────────────────┐
                │       KitchenLevelMenuManager         │
                │  (VR 3D Hub + Level Switch + Comfort) │
                └──────────────────┬────────────────────┘
                                   │ loads (same restaurant & avatars)
       ┌───────────────────────────┼──────────────────────────────┐
       ▼                           ▼                              ▼
 [FriedChicken_VR]         [SandwichWrap_VR]       [PizzaOven_VR / BurgerKitchen_VR]
  (Wissem - Lvl 1)          (Mahdi - Lvl 2)         (Israa Lvl 3 / Sara Lvl 4)
       │                           │                              │
       └───────────────────────────┼──────────────────────────────┘
                                   ▼
   ┌────────────────────────────────────────────────────────────────────┐
   │  SHARED RESTAURANT CORE (Identical across all 4 VR Kitchens)       │
   │  • Decor: CuteMagic_Room Kitchen + Prep Table + Serve Counter      │
   │  • Avatars: CustomerPro + CharacterRigPro (2 humanoid customers)   │
   │  • Flow: GameManagerPro (KitchenDishMode) + GameUIPro + AudioPro   │
   │  • VR 20/20 Suite: UnifiedVRComfortPro + UnifiedVRHapticsPro +     │
   │    UnifiedVRRobustnessPro + UnifiedVRDiagnosticsPro + XRI Sockets  │
   └────────────────────────────────────────────────────────────────────┘
```
