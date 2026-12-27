# BDSE project rules

Game: Bus Driving Simulator Europe. Offline Android game.
Engine: Unity 6, URP, C#. Minimum phone: Snapdragon 778G, 6 GB RAM.
Targets: 30 FPS, under 2 GB memory, 200-300 batches.
Full specification: docs/BDSE.md.

## Process
- Work on one chunk only. Read INDEX.md first.
- Do not write learning docs or tutorials. Go straight to code.
- Give a short plan in chat, then implement.
- Stop after each chunk and wait for my confirmation.
- Record bugs and wrong assumptions in mistakes.md.

## Git
- Repository: git@github.com:mahin273/BDSE.git, default branch main.
- Never commit or push directly to main. Never force push.
- Start each piece of work from an up-to-date main on its own branch:
  feat/N-short-name, fix/short-name or chore/short-name.
- After every meaningful piece of work (a working feature, fix or setup
  step): commit, push the branch and open a PR with gh pr create.
  Do not wait to be asked. Push more commits to the same PR if needed.
- The PR says what changed, how to test it, and whether it was tested
  on a phone.
- I review and merge. Do not merge PRs.
- Never commit Library/, Temp/, builds, signing keys or passwords.

## Code
- All game files live under Assets/_BDSE/.
- One class per file. Use ScriptableObjects for bus and route data.
- No allocations in Update or FixedUpdate. Pool traffic and passengers.
- Physics in FixedUpdate, input read in Update.
- Do not add packages or paid assets without asking.

## Safety
- Do not delete or move assets, scenes or .meta files without asking.
- Tell me to commit before changing a scene or prefab.
- After changes, check the Unity Console and fix errors.
- Say what you could not test on a real phone.
