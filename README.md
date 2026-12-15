# BALANCEBOUND

BALANCEBOUND is a local two-player Unity game played on a seesaw. Both players share the same moving surface, so a jump or landing on one side can change the footing on the other. Eleven arenas vary the terrain and hazards.

## Start a match

Open `Assets/_BalanceBound/Scenes/MainMenu.unity` in Unity and press **Play**. Choose **Classic** or **Competitive**, set the difficulty and round count, then pick an arena. Assign each player's input device and ready both players to start.

Game logic lives in `Assets/_BalanceBound/Scripts`. The tests in `Assets/_BalanceBound/Tests` cover seesaw physics, device input and match flow.
