# Unified Kitchen VR Project (All 4 Branches Integrated)

This project combines all 4 branches from `wissem999/unity_project_kitchen` into a single Unity 6 (URP + XR Interaction Toolkit 3.6.1) project with a universal **Level Select Menu** across every scene.

## Included Scenes & Levels

| # | Level | Branch / Author | Scene Path |
|---|---|---|---|
| 0 | **Main Menu Hub** | Integrated Hub | `Assets/Game/Scenes/XR Menu.unity` |
| 1 | **Fried Chicken Kitchen** | `wissem` | `Assets/Game/Scenes/FriedChicken_VR.unity` |
| 2 | **Sandwich Wrap Kitchen** | `feat/sandwich-mahdi` | `Assets/Game/Scenes/SandwichWrap_VR.unity` |
| 3 | **Pizza Oven Kitchen** | `israa` | `Assets/PizzaKitchen/Scenes/Kitchen_XR.unity` |
| 4 | **Burger Kitchen** | `sara` | `Assets/BurgerKitchen/Scenes/BurgerKitchen.unity` |

Bonus desktop scenes also included: `Assets/PizzaKitchen/Scenes/Kitchen.unity` and `Assets/Game/Scenes/FriedChickenRestaurant.unity`.

## First-Time Setup in Unity

1. Open this folder in **Unity 6 (`6000.6.x`)**.
2. Wait for packages & scripts to compile.
3. On first open, `KitchenIntegrationSetup` runs automatically to:
   - Generate Sara's `BurgerKitchen.unity` (prefabs, materials, customer Animator, NavMesh, and XR setup).
   - Register all 4 levels + Main Menu Hub in **File → Build Profiles / Build Settings**.
   - Open `Assets/Game/Scenes/XR Menu.unity`.
   - *(You can also run this manually anytime via top menu: **Kitchen Integration → Setup & Verify All 4 Levels**.)*
4. Press **Play**!

## How the Universal Level Menu Works

- **Open Menu from ANY scene:**
  - Click the top-right **"LEVELS / MENU (M)"** button on screen (Desktop / XR Simulator), **or**
  - Point & click the floating VR **"LEVELS MENU"** world-space button, **or**
  - Press **`M`** / **`F2`** on the keyboard, **or** press the **Left VR Controller Menu / Secondary button**.
- **Automatic Menu on Level Completion:**
  - Finishing **Level 1 (Fried Chicken)**, **Level 2 (Sandwich Wrap)**, **Level 3 (Pizza Oven)**, or **Level 4 (Burger Kitchen)** automatically displays the **LEVEL COMPLETE** Level Select Menu so players can immediately pick the next level or replay.
