![Origami · Unity 6 / C# / URP](Docs/Origami.svg)

<p align="center">
  <a href="README.md">Русский</a> · <a href="#working-with-ai-agents">AI workflow</a> · <a href="#one-question-6720-battles">Balance study</a> · <a href="#run-the-game">Run the game</a> · <a href="https://github.com/laminariia/Origami/actions/workflows/check.yml">CI</a>
</p>

**A turn-based tactics game on a writing desk.** Fold a paper turtle, draw stars on its shell and bring it into battle. Your drawing stays on the model. Your choice of stickers can change which enemy the turtle can defeat in one turn.

<p align="center">
  <a href="Docs/Dice/Workshop/README.md"><img width="32%" src="Docs/Dice/Workshop/turtle-folded.jpg" alt="A folded turtle with stars drawn on its shell"></a>
  <a href="Docs/Dice/Map/README.md"><img width="32%" src="Docs/Dice/Map/map.jpg" alt="The board on a sunlit desk"></a>
  <a href="Docs/Dice/Interface/README.md"><img width="32%" src="Docs/Dice/Interface/hit.jpg" alt="A paper crane hits two enemies on a notebook battlefield"></a>
</p>

**Playable prototype** · 35 spaces · 8 battles · 5 heroes · [Watch the crane and lion take shape](Docs/Dice/Workshop/Folds.mp4) · [Battle replay](Docs/Dice/Workshop/Bridge.mp4)

## Working with AI agents

I'm [Vladislav Li](https://github.com/laminariia). I worked on the C# rules, save system, automated checks and the transitions between the workshop, board and combat. [@loona69](https://github.com/loona69) contributed the [original workshop](https://github.com/laminariia/Origami/pull/2) and [board and battle design](https://github.com/laminariia/Origami/pull/4). My pull requests cover [scene integration](https://github.com/laminariia/Origami/pull/10), [the first unlock](https://github.com/laminariia/Origami/pull/11) and [the playable chapter](https://github.com/laminariia/Origami/pull/15).

I give **Codex** an initial game state, a set of files it can change and a player action that must work. I review generated changes against tests and gameplay captures. One regression shows why the initial state matters.

### The missing turtle

A player could unlock the turtle, postpone folding it and quit. On restart the blueprint was still in the save. The notification opened it, but the second row in the workshop did nothing.

1. **Reproduce.** The [Play Mode test](Assets/Tests/PlayMode/ChapterPlayTests.cs#L1711-L1745) reloads a copy of the rewarded game and clicks the second row. The [original save fixture](Docs/Dice/Workshop/Deferred-v2.json) preserves the failing state.
2. **Trace.** The notification passed a specific blueprint. The general workshop had separate rules for displaying rows and accepting input.
3. **Fix.** Rendering, mouse input and keyboard navigation now share the same [filtered catalog](Assets/Code/Runtime/FirstPlayable/WorkshopTemplates.cs). The test completes all 15 turtle steps and checks that the player still has exactly two reward coins.

[Before](Docs/Dice/Workshop/before-lake-schemes.jpg) · [After](Docs/Dice/Workshop/lake-schemes.jpg) · [Investigation notes in Russian](Docs/Dice/Workshop/README.md)

<details>
<summary><strong>Agent workflow, skills and MCP tools</strong></summary>

- **Codex and Oh My Codex.** I split work by file ownership and acceptance tests. The [project instructions](AGENTS.md) define boundaries, and the [opening sequence brief](Docs/Dice/Intro/Crew.md) specifies how shots connect and how to verify each handoff.
- **MCP.** I use codebase-memory to trace C# relationships and cross-check them against the target branch. Hindsight records decision context. Shared decisions live in Git and pull requests.
- **Superpowers skills.** I use `systematic-debugging` and `test-driven-development` for regressions and `verification-before-completion` to check the final revision.
- **GPT‑6.3 Astra Ultra.** To prepare this public case study I ran three parallel reviews covering sensitive data in Git history, asset provenance and evidence for the engineering claims. I also reran both simulation batches and compared the results with the checked-in CSV files.

[Tooling and plugins](Docs/STACK.md) · [Task examples](Docs/TEAM.md) · [Opening sequence production notes](Docs/Dice/Intro/Production.md)

</details>

## One question, 6,720 battles

**Should every hero use the same stickers?** The [.NET 8 runner](Tools/Checks/Checks.csproj) compiles the same C# rule files Unity uses. This lets the [simulator](Tools/Checks/PaperTrials.cs) replay matched encounters with controlled dice rolls without launching the editor.

On the Rooftops, each loadout faced the same 80 starting seeds. Only one hero's equipment changed at a time.

| Hero wearing the stickers | Carbon Paper + Red Thread | Seal |
| --- | ---: | ---: |
| Turtle | **71 wins out of 80** | 66 out of 80 |
| Frog | 63 out of 80 | **70 out of 80** |

The advantage flipped with the hero. Both sides used automated tactics, so these results describe this encounter under those tactics. Human win rates remain unknown.

[Method](Docs/Dice/Workshop/StickerBalance.md) · [Tuning data](Docs/Dice/Workshop/paired-1.csv) · [Control data](Docs/Dice/Workshop/paired-9001.csv)

<details>
<summary><strong>Reproduce the experiment without Unity</strong></summary>

With .NET SDK 8, run these commands from the repository root. Each batch covers three encounters, two heroes, seven configurations and 80 starts. Each directory gets 3,360 records in `fights.csv` and 42 summaries in `paired.csv`.

```sh
dotnet run --project Tools/Checks -c Release -- --stickers Logs/tuning3 1 80
dotnet run --project Tools/Checks -c Release -- --stickers Logs/control 9001 80
```

</details>

## Code tour

| Problem | Implementation | Evidence |
| --- | --- | --- |
| Pick a target and spend dice | [Combat rules](Assets/Code/Core/Dice/Battle.cs) and [turn planning](Assets/Code/Core/Dice/Tactics.cs) | [The same turn with different stickers](Tools/Checks/PaperTests.cs#L137) |
| Save rapid changes in order | [Snapshot queue and backup](Assets/Code/Runtime/Dice/ChapterSave.cs) | [16 consecutive writes and a failed write](Assets/Tests/Editor/ChapterTests.cs#L426-L455) |
| Enter the workshop from the board | [Additive scene loading](Assets/Code/Runtime/Dice/ChapterGame.cs#L155-L181) | [Play Mode scenarios](Assets/Tests/PlayMode/ChapterPlayTests.cs) |

[GitHub Actions](.github/workflows/check.yml) checks Unity metadata and runs the .NET suite. [Build 7837f89](https://github.com/laminariia/Origami/actions/runs/51071747548) verified **640 Unity GUIDs** and passed **5,549 rule checks**. [PR #15](https://github.com/laminariia/Origami/pull/15) separately records **59 Edit Mode and 135 Play Mode tests** in Unity.

## Run the game

Install Git LFS, Unity Hub and **Unity 6000.3.30f1**. The game and production notes are in Russian.

```sh
git clone https://github.com/laminariia/Origami.git
cd Origami
git lfs install --local
git config --local core.hooksPath .githooks
git config --local pull.ff only
git lfs pull
```

Open the project in Unity Hub, load [PaperChapter](Assets/Scenes/PaperChapter.unity) and press **Play**. Press **Esc** to skip the opening, then select **Мастерская** (Workshop). Follow the arrows through 17 folds, choose glasses, name your hero and select **Добавить в отряд** (Add to party). Roll the red die, move to the swords and select **В бой** (Battle). The first win unlocks the turtle.

For a quick check outside Unity, run `python Tools/check.py` with Python 3.10+ and `dotnet run --project Tools/Checks -c Release` with .NET SDK 8.

[Team and contribution guide in Russian](README.md#кто-что-меняет) · [Asset sources](Docs/Sunroom/Manifest.md) · [Folding references](Docs/Dice/Workshop/Folds.md)
