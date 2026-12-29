# Unified Kitchen VR Project — `integration2` (4 Kitchens, 1 Cohesive VR Game)

This branch (`integration2`) unifies all 4 team kitchens into **one cohesive Unity 6 VR game** (URP + OpenXR + XR Interaction Toolkit `3.6.1`):
- **Same Restaurant Kitchen Decor** (`CuteMagic_Room`), lighting, Prep Table, Serve Counter, Trash Bin, and HUD (`GameUIPro`) across **all 4 levels**.
- **Same Humanoid Customer Avatars** (`CustomerPro` + `CharacterRigPro`) walking in, ordering each kitchen's dish, celebrating, and leaving across **all 4 levels**.
- **Full 20/20 VR Validation Suite** active in **all 4 levels**:
  - **XR Grab (`XRGrabInteractable`)** on all food items & tools
  - **Real XRI Sockets (`XRSocketInteractor`)** on cooking stations, assembly plates, oven, grill, cutting board, bucket, and customer serve zones
  - **Teleportation (`TeleportationArea` + `TeleportationProvider`)** + continuous movement
  - **VR Comfort (`UnifiedVRComfortPro`)**: Dynamic Tunneling Vignette (`V`), Snap/Smooth Turn (`B`), Seated/Standing posture (`H`), also toggleable directly inside the VR Menu
  - **OpenXR Haptic Feedback (`UnifiedVRHapticsPro`)**: tactile impulses on hover, grab, socket snap, cooking, slicing, serving, errors, and VR menu clicks
  - **Robustness Guard (`UnifiedVRRobustnessPro`)**: automatically returns dropped/out-of-bounds items to the counter
  - **Live Diagnostics (`UnifiedVRDiagnosticsPro`)**: press **`F1`** anytime for live FPS, XR tracking, comfort, haptics, and XRI socket stats
- **Complete AA4/AA5/AA6 Written Defense:** see [Docs/FICHE_VALIDATION_FINALE.md](Docs/FICHE_VALIDATION_FINALE.md) and [Docs/ARCHITECTURE_AND_PROJECT_STRUCTURE.md](Docs/ARCHITECTURE_AND_PROJECT_STRUCTURE.md).

## Unified Scenes (All in `Assets/Game/Scenes/`)

| # | Level | Author | Scene Path | Cooking Mechanics |
|---|---|---|---|---|
| 0 | **Main Menu Hub** | Integrated | `Assets/Game/Scenes/XR Menu.unity` | 3D VR Level-Select + Comfort/Haptics bar |
| 1 | **Fried Chicken Kitchen** | Wissem | `Assets/Game/Scenes/FriedChicken_VR.unity` | Flour → Egg → Breadcrumbs → Deep Fryer → Bucket |
| 2 | **Sandwich Wrap Kitchen** | Mahdi | `Assets/Game/Scenes/SandwichWrap_VR.unity` | Pan-cook Meat → Chop Meat & Veggies → Assemble Wrap |
| 3 | **Pizza Oven Kitchen** | Israa | `Assets/Game/Scenes/PizzaOven_VR.unity` | Dough → Tomato Sauce → Cheese on Plate → Bake in Oven (4s) |
| 4 | **Burger Kitchen** | Sara | `Assets/Game/Scenes/BurgerKitchen_VR.unity` | Grill Patty (3.5s) → Slice Tomato (Knife/`F`) → Stack 5-layer Cheeseburger |

## First-Time Setup in Unity (`6000.6.1f1`)

1. Pull and switch to `integration2`:
   ```powershell
   Set-Location "C:\aprojects\unity\integrated_kitchen"
   git fetch origin
   git checkout -B integration2 origin/integration2
   ```
2. Open the project in **Unity `6000.6.1f1`** and wait for compilation.
3. On first open, `KitchenIntegrationSetup` automatically runs **`UnifiedKitchenSceneBuilder`** to generate `PizzaOven_VR.unity` and `BurgerKitchen_VR.unity` from the master restaurant template, upgrade `FriedChicken_VR.unity` and `SandwichWrap_VR.unity` with real `XRSocketInteractor` + Teleportation, and configure Build Settings.
   - You can also run anytime from the top menu:
     - **`Kitchen Integration → 1. Build & Unify All 4 Kitchens`**
     - **`Kitchen Integration → 2. Verify All 4 Kitchens (20/20 Rubric Audit)`**
4. Press **Play** in `Assets/Game/Scenes/XR Menu.unity`!

## Controls Quick Reference (VR Headset + XR Simulator)

- **`M` / `F2` / Left VR Menu Button** — Open / Close Universal Level Select & Comfort Menu
- **`1`–`4`** (while menu open) — Jump directly to Level 1–4 (`0` = Main Hub)
- **`F`** — Simulator shortcut for slicing tomato on Burger Board / baking Raw Pizza in Oven
- **`V`** — Toggle Tunneling Comfort Vignette ON/OFF
- **`B`** — Toggle Snap Turn / Smooth Turn
- **`H`** — Toggle Standing / Seated ergonomic height
- **`F1`** — Toggle Live VR Diagnostics & Rubric Health Overlay
