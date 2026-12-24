# Run a Unity Crawler simulation on Windows on Arm

Use this sample to verify that a native Windows ARM64 Unity Player can run a physics-based robot with local CPU inference. A pretrained Unity ML-Agents policy controls the Crawler’s eight joints. No training setup is required.

![A Crawler turns toward five green targets. The overhead view compares its blue trail with the dashed green route.](docs/images/crawler-demo.gif)

*Two views of one ARM64 run, shown at 1.6× speed. The robot reached all five targets without a reset.*

## Try the five-target course

1. On Windows on Arm, install and license Unity **6000.7.1f1** with the **ARM64 Editor** and **Windows ARM64 Mono Player support**.
2. Clone or download this repository. In Unity Hub, select **Projects > Add > Add project from disk** and choose the folder containing `Assets`, `Packages`, and `ProjectSettings`.
3. Open the project, wait for packages to load, then select **Tools > Crawler > Open Crawler** and press **Play**.
4. To match the demo, set **Distance per leg** to **15** and **Bearing** to **0°**. Select **Start 5 targets**. Press **M** to switch between follow and overhead views.

Press **I** to see foot contacts and joint drive limits in **AI Inspector**. Pause with **P** to inspect a turn. Press **I** again to return to the walking check.

## Verify native ARM64 inference

Stop Play Mode and select **Tools > Crawler > Build ARM64**. Run `Build-Crawler-ARM64/CrawlerTutorial.exe` and look for **Arm64** and **CPU** in the policy panel. Select **Validate episode** for a separate walking check.

See the [validation guide](docs/VALIDATION.md) for automated checks and recorded results.

## License

The [MIT License](LICENSE) covers the original tutorial code and documentation. See [third-party notices](THIRD_PARTY_NOTICES.md) for the pretrained model, Unity assets, and dependencies.
