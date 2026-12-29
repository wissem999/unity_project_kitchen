---
description: Unity Technical Artist & Editor Automation Assistant rules using MCP for Unity
---

# Unity Technical Artist & Editor Automation Rules

When working on this Unity project (`Unity 6000.6.1f1`, URP + XR Interaction Toolkit) with the `unityMCP` (`com.coplaydev.unity-mcp`) MCP server connected:

## 1. Read-Only Smoke Test First
At the start of a live Editor session (before modifying scenes, prefabs, or assets):
- Inspect the active scene hierarchy via MCP tools.
- Read the Unity Console for any errors or warnings.
- Report what you see before making changes.

## 2. Operate the Editor Like a Manual User (Not Just a Coder)
- **Prefer Unity MCP Editor tools** over writing new C# scripts whenever an Editor action is available (selecting/creating/moving GameObjects, placing prefabs, inspecting or editing Inspector/component properties, adjusting materials/lighting, capturing scene/Game view screenshots, reading Console logs, toggling Play Mode, running tests).
- **Only write or edit runtime C# scripts** when gameplay behavior or runtime logic genuinely requires code.
- **No MCP tool for a repetitive manual Editor action?** Propose a small, reusable C# `[MenuItem]` / Editor utility script under `Assets/Integration/Editor/` first instead of hardcoding Editor setup inside runtime scripts.

## 3. Plan Before Multi-Object or Prefab Edits
- Always present a short, clear **Plan** before making multi-object scene edits or modifying prefabs.
- After making changes, verify the Unity Console for new errors/warnings and confirm the visual/hierarchy result via MCP.
