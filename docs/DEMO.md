# Crawler demo on Windows on Arm

[繁體中文](DEMO.zh-TW.md) · [Project overview](../README.md) · [Validation and reports](VALIDATION.md)

Give a four-legged robot a destination and watch it decide how to walk there. You control the course and camera. A pretrained policy chooses the joint commands. Unity simulates the motion and contacts. **The first turn** is the easiest place to see all three working together.

## Run your first course

1. Use a Windows on Arm PC with a licensed **Unity 6000.7.1f1 Arm64 Editor** and **Windows ARM64 Mono Player support**. Download and extract the project or clone the repository. Add the folder containing `Assets`, `Packages` and `ProjectSettings` in Unity Hub. Allow Unity to restore packages.
2. Select **Tools > Crawler > Open Crawler**, press **Play** and click the **Game** view. The robot starts a random single-target episode immediately. An episode is one attempt. You can replace it at any time during normal play.
3. In **Route setup** at the top right, select **Edit route** if the sliders are hidden. Drag **Distance per leg** to **15 units**. The preset buttons skip 15. Below them, drag **Bearing** to the **left end** for **0°**. Leave it alone if it already reads 0°.
4. Select **AI Inspector (I)** at the top left, then **Start 5 targets** at the top right. Check for **Reached 0 / 5**. The route panel collapses automatically.

![The first slider moves from 25 to 15 units, then the second moves from 90° to 0°.](images/route-setup.gif)

The recording starts at 90° to show the adjustment. The default is 0°. The yellow outlines in both recordings are teaching aids added to an automated Arm64 Player capture.

### Watch the first turn

When **Reached** changes to **1 / 5**, press **P** to pause. Find **Ground** and **Air** in the lower-left panel. Press **M** to look down from above, then **P** to resume. The cube moves to the next station. The robot keeps its momentum and turns. A foot can touch the cube before the body reaches its center. That helps explain why the solid blue body trail curves away from the dashed green line between target centers.

![The Inspector shows changing foot contacts, the camera switches overhead at the first turn, and the fifth contact ends the episode.](images/ai-inspector.gif)

This run reached **5 / 5** in **16.23 simulated seconds**. Timing and paths vary. Press **N** after the result to try the same route again. The policy weights stay fixed throughout.

## Choose a route

| Control | What changes |
| --- | --- |
| **Distance per leg** | Sets the nominal distance for each section of the course in Unity units, from 10 to 60. Default 25. Presets are 10, 25, 40 and 60. |
| **Bearing** | Sets the first target's direction from the start, from 0° to 359°. 0° points along world +Z and 90° along +X. Rotating the camera changes the view, leaving these axes fixed. |
| **Start single** | Starts a fresh attempt with one target at the selected distance and bearing. |
| **Start 5 targets** | Places five stations successively around the start, 60° apart. Only the current cube is visible. Contact advances the course without resetting the body. |
| **Random** | Immediately starts a single attempt with randomized position and requested speed and resets the camera. |
| **Hide / Edit route** | Closes or opens the controls. The sliders only apply when you select a Start button. |

Both configured courses request 9 units/s. Actual speed varies as the robot accelerates and turns. To compare two runs, hold bearing at 0° and change the distance from 15 to 25. Watch the blue trail at the first corner in each run.

## Read the left panel

**Pretrained policy** shows the model, process architecture and inference backend. Look for **Crawler.onnx**, **Arm64** and **CPU** in the standalone Player. CPU refers to the model worker. Unity can still use the GPU for graphics. **Inference only** means the demo uses existing weights locally. It requires no training server, Python or PyTorch.

| Display | How to interpret it |
| --- | --- |
| **Episode / Reached** | Attempt number and number of targets touched in that attempt. |
| **To goal / Path** | Horizontal distance to the current cube and cumulative horizontal distance traveled by the body. The first can jump up when the cube moves. |
| **Speed** | Smoothed horizontal speed in units/s. Reads zero during a pause or after the episode ends. |
| **Efficiency** | Sum of straight-line body displacements for completed and current sections divided by the body path length, capped at 100%. A straight path can score highly even before the robot reaches a cube. |
| **Leg / Total** | Simulated seconds for the current section and entire attempt. Each ordinary section allows 30 seconds. Here “Leg” means a route section. |
| **Wins / Failures / timeouts / Resets** | Successful attempts, combined failures and timeouts, and explicitly requested resets this session. Starting a course can increase Resets. Changing targets within it does not. |

### Understand the 32 observations and 20 actions

The camera is for you. The policy gets **32 numbers** from the simulation at each decision. Indices start at zero.

| Input slots | Measurement |
| --- | --- |
| 0 | Magnitude of the difference between desired and average velocity |
| 1–6 | Average velocity of the nine body parts, then desired velocity, both expressed relative to the goal direction |
| 7–13 | Four rotation components relating body forward to goal direction, then three components of target position in the goal frame |
| 14–15 | Downward ray distance divided by 10 (1 on a miss), then body ground contact |
| 16–31 | Contact and normalized drive limit for each of eight segments, upper then lower for legs 0–3 |

The chart shows the latest **20 signed actions**, displayed from −1 to +1. The first 12 green bars request rotations and the last eight blue bars set drive limits for **eight joints**. For leg number *i* from 0 to 3, the upper joint gets rotation slots *2i* and *2i + 1*, the lower joint gets *8 + i*, and their drive limits come from *12 + i* and *16 + i*. For leg 0, look at **0, 1, 8, 12 and 16**.

Press **I** to switch between **AI Inspector** and **Walking check**. The top button names the panel you can switch to. In the Inspector, **Foot** reports lower-leg contact. **Upper** and **Lower** show the drive limits as percentages of maximum. A signed strength of 0 maps to 50%. These percentages cannot tell you the force at the foot.

The joint drives move the legs toward their requested angles. When a foot pushes back against the floor, friction can push the robot forward. At the first contact, the route controller moves the cube. The next observations reflect the new direction and the body's motion. The same policy chooses new commands and the cycle repeats.

## Control time and the camera

| Control | Effect |
| --- | --- |
| **P** or **Pause / Resume** | Freeze or continue an ordinary episode. You can still inspect the view. |
| **Stop episode** | Finish the attempt as **STOPPED**. Use **N** to start again. |
| **N** | After an attempt ends, **Repeat route** repeats the last configured course. **Next episode** draws a new random goal in random mode. |
| **M** or **Overview / Follow** | Switch between overhead and smoothed follow views. Overview collapses route setup. |
| **Left / Right / Higher / Lower** or right-drag | Orbit around the robot. Drag over the 3D scene, away from the controls. |
| **Zoom + / Zoom −** or mouse wheel | Adjust camera distance. Orbit or zoom returns to follow mode. |
| **V** or **Reset view** | Restore the default follow angle and distance. |
| **Esc** | Quit the standalone Player. In the Editor, stop Play Mode with the toolbar. |

## Interpret the result

**RUNNING** and **PAUSED** describe an active attempt. The scene freezes at the result. **SUCCESS** means all requested cubes were touched. **FAILED** can indicate a body or upper-leg floor contact or an unexpected reset. Read the reason under the controls. **TIMEOUT** means a section exceeded its time budget. Selecting a new route can mark the previous attempt **STOPPED**.

**Validate episode (up to 20 s)** starts a separate, seeded walking check and replaces the current attempt. Press **I** if you need to restore **Walking check** first. During **VALIDATING**, episode controls are locked. Wait for **PASS** or **FAIL** and match the displayed episode number to the check. A passing check can end as **MEASURED** without reaching the cube.

The check verifies Arm64 CPU inference, changing commands, motion, posture, foot contact and episode continuity. It requires at least 3 units of horizontal travel and displacement, 70% upright samples, 20% of samples with a foot down, and 20 action changes. See [validation details](VALIDATION.md) for the automated tests and limitations.

## Build and troubleshoot

Stop Play Mode, select **Tools > Crawler > Build ARM64**, and launch `Build-Crawler-ARM64/CrawlerTutorial.exe` with the adjacent runtime files and notices in place. Verify the architecture and backend again in the Player. The Editor's architecture alone cannot establish the Player's architecture.

- **Empty scene or no robot** — Open [CrawlerTutorial.unity](../Assets/CrawlerDemo/CrawlerTutorial.unity) via the Crawler menu. Wait for package import and resolve any Console errors.
- **No response to shortcuts** — Click the Game view and check whether validation is active. **N** works after an episode ends.
- **Missing sliders or check button** — Select **Edit route** for the sliders or **Walking check (I)** for validation.
- **Unexpected result** — Under `%USERPROFILE%\AppData\LocalLow\OdinShen\CrawlerTutorial`, inspect `CrawlerEpisodes\<session>\episodes.json` for outcomes or `CrawlerReports\<run>\crawler-report.json` for the walking check.

## Explore the source

Follow the [agent](../Assets/ML-Agents/Examples/Crawler/Scripts/CrawlerAgent.cs), [joint drives](../Assets/ML-Agents/Examples/SharedAssets/Scripts/JointDriveController.cs), [episode controller](../Assets/CrawlerDemo/CrawlerEpisodeController.cs) and [verification code](../Assets/CrawlerDemo/CrawlerVerification.cs). The [model and example provenance](../ThirdParty/UnityMLAgents/SOURCE.md) and [license and trademark notices](../THIRD_PARTY_NOTICES.md) identify the upstream work and tutorial changes.
