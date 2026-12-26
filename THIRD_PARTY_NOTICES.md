# Crawler Tutorial licenses and attribution

The [MIT License](LICENSE) covers the original tutorial code and documentation by Odin Shen and contributors. This includes the viewer, route controls, validation tools and original guide text. The following materials retain their own terms.

## Unity ML-Agents examples

The Crawler model, agent, prefabs, scene, scripts, materials, textures and shared example assets in `Assets/ML-Agents/Examples` come from [Unity ML-Agents](https://github.com/Unity-Technologies/ml-agents/tree/4649106d09088a6135397e0f8ed7015ec600834a/Project/Assets/ML-Agents/Examples). Unity Technologies retains the upstream copyright. Retain the following files with these materials.

- [Upstream copyright notice](ThirdParty/UnityMLAgents/LICENSE.md)
- [Apache License 2.0](ThirdParty/UnityMLAgents/Apache-2.0.txt)
- [Upstream third-party notices](ThirdParty/UnityMLAgents/UPSTREAM_THIRD_PARTY_NOTICES.md)
- [Source, model checksum and modifications](ThirdParty/UnityMLAgents/SOURCE.md)

The [tutorial scene](Assets/CrawlerDemo/CrawlerTutorial.unity) adapts the upstream Crawler scene under Apache 2.0. The example files, pretrained weights and [PPO configuration](ThirdParty/UnityMLAgents/Crawler.ppo.yaml) remain under the upstream license. [The file inventory](ThirdParty/UnityMLAgents/asset-manifest.json) identifies included, modified and omitted example files.

The GIFs in `docs/images` and the screenshot in `docs/evidence` show this project running. They depict Unity ML-Agents example assets. The accompanying measurements come from local simulation runs. The MIT license grants no separate rights to third-party artwork, models, fonts or trademarks depicted in the captures.

For source redistribution, keep the license and notices with the corresponding files. **Tools > Crawler > Build ARM64** also copies the root license, this notice and the four files above into the Player directory. The four upstream files have the prefix `Unity-ML-Agents-` in that folder. Keep them with the build and review the terms for the Runtime and included packages before distributing a Player separately.

## Unity and installed dependencies

This repository distributes project sources and documentation. Each user obtains Unity separately. Before shipping a built Player, check the [Unity Editor Software Terms](https://unity.com/legal/editor-terms-of-service/software), including tier eligibility in section 1.1 and the Runtime distribution rules in section 2.2. Non-entertainment uses can fall under the Industry Customer definition. Section 2.2.1 addresses express authorization for Industry Runtime distribution.

Obtain and license the Unity Editor separately. Unity Editor and Runtime use is subject to [Unity's terms](https://unity.com/legal/terms-of-service). Unity restores packages declared in `Packages/manifest.json` and `Packages/packages-lock.json`, including ML-Agents, Inference Engine and UGUI. These packages keep their own license and notice files. The repository excludes the Editor, installed package caches, license keys and built Players. The viewer requests the installed Segoe UI font from Windows. No font file is included.

The installed `LICENSE.md` files for this project identify ML-Agents 4.2.0 as Apache 2.0, Inference Engine 2.6.1 as subject to the Unity Terms of Service, and uGUI 2.7.0 as subject to the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). For the complete dependency list, consult [the package lock](Packages/packages-lock.json) and each restored package's license and notices.

## Trademarks

Unity Technologies and its affiliates have no affiliation with this independent sample and do not sponsor it. Unity and the Unity logo are trademarks or registered trademarks of Unity Technologies or its affiliates in the United States and other countries. Logo assets in the upstream example remain part of that example. See [Unity's trademark guidelines](https://unity.com/legal/branding-trademarks). Other marks belong to their respective owners.
