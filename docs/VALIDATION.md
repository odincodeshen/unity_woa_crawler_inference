# Validate Crawler on Windows on Arm

For the control panel, first turn and policy inputs, see the demo guide in [English](DEMO.md) or [繁體中文](DEMO.zh-TW.md).

Open this Unity project with the ARM64 Editor **6000.7.1f1** and Windows ARM64 Mono Player support. Unity restores the package versions in `Packages/packages-lock.json`. The scene uses the bundled pretrained Crawler policy and runs inference locally.

## Interactive check

1. Select **Tools > Crawler > Open Crawler**, then press **Play**. One robot starts walking toward the green cube.
2. Watch the model, worker backend, process architecture, observation and action counts, and joint count. The first 12 bars show the last rotation commands and the last eight show drive strengths. The bars use a display range of âˆ’1 to 1. The panel reads stored actions without changing the controller.
3. Use **P** to pause, right-drag to orbit, scroll to zoom and **V** to restore the camera. The simulation freezes when the robot touches the final target, falls or runs out of time. Press **N** to run a new episode with the same weights.
4. **Validate episode** starts a separate measurement for up to 20 simulated seconds. It stops early if the robot reaches the goal or fails. The walking result is labeled with the measured episode number. A normal goal attempt has a 30-second limit.
5. Stop Play Mode, select **Tools > Crawler > Build ARM64**, and run `Build-Crawler-ARM64/CrawlerTutorial.exe`. Keep the runtime files and notices with the EXE. The generated folder ending in `_BackUpThisFolder_ButDontShipItWithYourGame` is for local backup only.

The default interactive data directory is `%USERPROFILE%\AppData\LocalLow\OdinShen\CrawlerTutorial`. Find session records under `CrawlerEpisodes` and walking checks under `CrawlerReports`. Each check uses a new run ID.

## Inspect a turn

Choose **AI Inspector (I)** to replace the walking check with live values for legs 0–3. Start a five-target course. Press **P** after the first contact and compare the four foot states. Select **Walking check (I)** to restore the verification controls. Changing the panel leaves the simulation and policy unchanged.

- **Ground / Air** reports the lower leg's current ground contact.
- **Upper / Lower** shows the drive limit of each joint as a percentage of its configured maximum. The raw action is mapped from −1…1 to 0…100%. This is a limit, not a force measurement.
- The policy chart still shows all 20 signed action values. For leg 0, rotation slots 0, 1 and 8 and strength slots 12 and 16 use zero-based indexing.

Follow mode filters the body height more strongly than horizontal motion. The camera orbits and aims around the same filtered point. At a new station, it turns along the shortest arc. Press **M** for the overhead view or **V** to reset the camera.

## Compare routes

In **Route setup**, leave the distance at **25** and the bearing at **0°**. Select **Start 5 targets** and press **M** for an overhead view. The green cube moves to the next station on contact. Watch the robot turn at the first corner and compare the **blue body path** with the **dashed green line** between target centers. Press **M** again to follow the robot.

- **Reached** counts contacts with distinct stations. Each leg allows 30 simulated seconds. The fifth contact completes the episode. An upper leg or body touching the ground ends it early.
- **To goal** measures horizontal distance from the body center to the cube. A foot can touch the cube while this number is still positive.
- **Path** adds horizontal body motion at physics steps. **Speed** smooths that motion per simulated second. **Efficiency** divides the sum of straight body displacements per leg by the full body path. The current leg contributes its displacement so far. Turns and detours can reduce the percentage. The green line connects planned goal centers, which can differ from body positions at contact.

Press **N** after the run to repeat the selected course. Use **Edit route** to try **60** and **90°** with **Start single**. The slider accepts 10–60 Unity units with presets at 10, 25, 40 and 60. Bearing runs clockwise from +Z toward +X. In the five-target course, the first goal is one selected distance from the start. Each subsequent goal is 60° farther around that circle, giving equal nominal leg lengths.

Starting a route replaces the current attempt. The custom courses request a walking speed of 9 units per second and keep the same pretrained policy. Initial orientation can vary. **Random** returns to the original randomized goal and speed. **Validate episode** always runs its own seeded walking check.

## Repeat the Player checks

Run these separately in PowerShell at the project root after building. The script writes each run to its own directory under `TestResults\Crawler` and prints the path. The optional `-Capture` flag saves a camera render of the 3D scene only.

```powershell
.\Scripts\Verify-Crawler.ps1 -Mode walking -Capture
.\Scripts\Verify-Crawler.ps1 -Mode route -Capture
.\Scripts\Verify-Crawler.ps1 -Mode viewer
.\Scripts\Verify-Crawler.ps1 -Mode ground
.\Scripts\Verify-Crawler.ps1 -Mode batch
```

The route check verifies placement at 10 and 40 units, runs a 60-unit single goal and a five-station course at 25 units per leg, then checks a clean repeat. It requires actual contact events and an unchanged ML-Agents episode count across the five stations. With `-Capture`, the route check saves the overhead scene as `scene.png`.

The script checks ARM64 executable headers, run IDs, fresh JSON, completion markers and exit codes. The ground fixture expects the Player to exit with code 1 and report the body part that contacted the synthetic ground. A successful negative test leaves a FAIL simulation report.

## Route results

On 2026-12-14, the ARM64 Player built from `a44a591` reached the single goal 60 units east of the start in 9.66 simulated seconds. The [five-station trial](evidence/routes.json) completed in 22.59 simulated seconds with 125.08 units of body motion and 92.8% path efficiency. The SDK episode count stayed at 2 throughout that course. These numbers describe one run. The tester accelerated simulation time by a factor of four.

![Overhead view of the blue body path and dashed green target route after five contacts](evidence/routes.png)

Editor Play Mode, ARM64 CPU walking, 27 programmatic viewer checks and the expected ground failure also passed. The separate 40-episode regression recorded 39 goals, one timeout, 40 qualifying walks and zero unexpected resets. The accelerated batch log contains 8 allocation-lifetime warnings. The cause remains unresolved. The route check produced no such warnings.

## Unity 6.7 LTS validation

On 24 December 2026, an isolated source copy was imported with Unity 6000.7.1f1 for Windows Arm64. Editor Play Mode and the native Mono Player both reported CPU inference. The walking run reached its goal. The route check completed the single goal and all five contacts. The viewer passed 29 programmatic checks including the inspector toggle. A deliberate ground contact triggered the expected failure.

Compare the [full walking report](evidence/walking-report-6.7.json) with the [run summary](evidence/lts-6.7.json). The report's `runId` matches `walking.runId` in the summary. Only `episodeReportPath` has been edited to replace the local user directory with `%USERPROFILE%` and normalize path separators.

In a separate accelerated 40-episode run, all 40 qualified as walking, 39 reached the goal and one timed out. There were no ground failures or unexpected resets. Unity logged one allocation lifetime warning (age 10, limit 4). Its cause is unresolved. These checks do not measure viewing comfort or throughput. See the [run identifiers and camera measurements](evidence/lts-6.7.json).

## Earlier validation results (Unity 6.6)

The author tested runtime commit `83f28fe3d9fcade555baa815e6c17b8ac2b9a091` on one Windows on Arm device on 2026-12-14. See [build, dependency and run identifiers](evidence/validation.json). The model, library and notice hashes identify the tested inputs and outputs.

| Test | Observation |
|---|---|
| [Editor Play Mode](evidence/editor.json) | Clean Git source export without a project Library. The Editor test invoked the open-scene menu and started the walking check in Play Mode. Arm64, CPU and SUCCESS. |
| [Standalone Player](evidence/walking.json) | Arm64 process, CPU worker, changing actions, one qualifying walker and goal contact. Editor, EXE and UnityPlayer.dll have ARM64 machine type AA64. |
| [Viewer](evidence/viewer.json) | 27 programmatic checks of state, controls, camera motion, policy data and results. The control test injects a goal event and a physical collision. Its [separate walking check](evidence/viewer-walking.json) uses the model. |
| [Ground fixture](evidence/ground.json) | Physical contact on leg1 produced FAILED, exit 1 and no unexpected reset. |
| [Batch](evidence/batch.json) | 40 consecutive episodes at 5Ã— simulated time. 39 goals, one timeout on episode 13, 40 qualifying walks, zero ground failures and zero unexpected resets. Each result remained frozen for four frames before the test requested the next episode. |

**Inference** requires the selected agent's CPU worker and changing actions from the pretrained policy. The worker lookup depends on ML-Agents 4.2.0 internals. An unavailable worker is reported as Unknown. The standalone walking check requires 32 vector observations, 20 continuous actions, eight configurable joints and nine dynamic bodies with at least 12 position and 12 velocity solver iterations.

**Walking** requires at least three world units of horizontal path and displacement, at least 70% upright samples, at least 20% foot-contact samples and at least 20 samples with changed action values. The measured episode must stay free of failures and unexpected resets. **SUCCESS** records goal contact. A Crawler can pass the motion criteria and still time out before reaching the target.

The accelerated run logged one Unity allocation-lifetime warning (age eight frames, limit four). Its cause is unresolved. The run completed without a recorded reset or ground failure. These results demonstrate behavior on the tested device. They do not establish a success rate across devices or a performance comparison.

The viewer checks call controller methods. Manual mouse interaction and full-window layout review remain open. The JSON files replace local account paths with `%USERPROFILE%`. Raw logs stay outside the project.
