# Run a Unity Crawler simulation on Windows on Arm

Use this sample to verify that a native Windows ARM64 Unity Player can run a physics-based robot with local CPU inference. A pretrained Unity ML-Agents policy controls the Crawler’s eight joints. No training setup is required.

**Demo guide** · [English](docs/DEMO.md) · [繁體中文](docs/DEMO.zh-TW.md)

![A Crawler turns toward five green targets. The overhead view compares its blue trail with the dashed green route.](docs/images/crawler-demo.gif)

*Two views of one ARM64 run, shown at 1.6× speed. The robot reached all five targets without a reset.*

## Try the five-target course

1. On Windows on Arm, install and license Unity **6000.7.1f1** with the **ARM64 Editor** and **Windows ARM64 Mono Player support**.
2. Clone or download this repository. In Unity Hub, select **Projects > Add > Add project from disk** and choose the folder containing `Assets`, `Packages`, and `ProjectSettings`.
3. Open the project, wait for packages to load, then select **Tools > Crawler > Open Crawler** and press **Play**.
4. In **Route setup**, select **Edit route** if the sliders are hidden. Drag **Distance per leg** to **15**. Leave **Bearing** at **0°** or drag the second slider all the way left. Select **Start 5 targets**. Press **M** to switch between follow and overhead views.

Press **I** to see foot contacts and joint drive limits in **AI Inspector**. Pause with **P** to inspect a turn. Press **I** again to return to the walking check.

## Verify native ARM64 inference

Stop Play Mode and select **Tools > Crawler > Build ARM64**. Run `Build-Crawler-ARM64/CrawlerTutorial.exe` and look for **Arm64** and **CPU** in the policy panel. Select **Validate episode** for a separate walking check.

See the [validation guide](docs/VALIDATION.md) for automated checks and recorded results.

## Sources and license

The [Unity ML-Agents Crawler example](https://github.com/Unity-Technologies/ml-agents/tree/4649106d09088a6135397e0f8ed7015ec600834a/Project/Assets/ML-Agents/Examples/Crawler) supplies the pretrained model, agent and example assets under [Apache 2.0](ThirdParty/UnityMLAgents/Apache-2.0.txt). The tutorial adapts the scene and adds route controls, camera views, an inspector and verification tools. See [source and changes](ThirdParty/UnityMLAgents/SOURCE.md) for the model checksum and file inventory.

The [MIT License](LICENSE) covers original tutorial code and documentation. Keep the [third-party notices](THIRD_PARTY_NOTICES.md) with the project. Unity Technologies and its affiliates have no affiliation with this sample and do not sponsor it. Unity is a trademark or registered trademark of Unity Technologies or its affiliates in the United States and other countries.
