# Cabinet buttons and game controllers

VR Table Manager reads the controls you have already configured in Visual Pinball X. There is no separate VPX button map to maintain.

## VPX cabinet buttons

The manager reads the effective VPX controls for the selected play mode:

| VPX control | Manager action |
|---|---|
| Left flipper | Previous table |
| Right flipper | Next table |
| Left magna-save | Previous letter |
| Right magna-save | Next letter |
| Start, Launch Ball or Lockbar | Play the selected table |
| Credit 1 | Change filter |
| Extra Ball | Pick a random table |
| Exit Game | Leave the current screen |
| Align VR View | Recenter |

The controls come from the same VPX settings used for play. VPX 10.8.1 and later use the `[Input] Mapping.*` entries; older versions use `[Player]` key and joystick entries. If a cabinet button already works in VPX, its VPX mapping should work in the manager too.

## Game controllers

Xbox, PlayStation and other game controllers are supported independently of VPX's mappings:

| Controller button | Manager action |
|---|---|
| A / Cross / Start | Play |
| B / Circle | Change filter |
| X / Square | Toggle favourite |
| Y / Triangle | Pick a random table |
| Back / Share | Leave the current screen |
| Left shoulder or D-pad left | Previous table |
| Right shoulder or D-pad right | Next table |
| D-pad up | Previous letter |
| D-pad down | Next letter |

## Couch Mode

Press **COUCH MODE** on My Tables, or F11, to open the full-screen table picker. Use a controller, cabinet buttons, keyboard or mouse to move through the lists and start a table.

## If a button doesn't work

1. Check that the button is mapped in VPX for the selected play mode.
2. Confirm that the button works when VPX itself is running.
3. Close and reopen VR Table Manager so it reads the current VPX controls.
4. If it still doesn't work, check the manager's launch log in **Setup → Maintenance**.
