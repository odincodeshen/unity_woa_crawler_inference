# Crawler Tutorial licenses and attribution

The [MIT License](LICENSE) covers the original tutorial code and documentation by Odin Shen and contributors. This independent educational project uses Unity software and examples under their respective terms.

## Unity ML-Agents examples

The Crawler model, agent, prefabs, scene, scripts, materials, textures and shared example assets in `Assets/ML-Agents/Examples` come from [Unity ML-Agents](https://github.com/Unity-Technologies/ml-agents/tree/4649106d09088a6135397e0f8ed7015ec600834a/Project/Assets/ML-Agents/Examples). Unity Technologies retains the upstream copyright. Retain the following files with these materials.

- [Upstream copyright notice](ThirdParty/UnityMLAgents/LICENSE.md)
- [Apache License 2.0](ThirdParty/UnityMLAgents/Apache-2.0.txt)
- [Upstream third-party notices](ThirdParty/UnityMLAgents/UPSTREAM_THIRD_PARTY_NOTICES.md)
- [Source, model checksum and modifications](ThirdParty/UnityMLAgents/SOURCE.md)

The root MIT license does not relicense the pretrained weights or upstream assets. The build menu copies the root license, this notice and the four files above into the Player directory. Keep them with the build. Unity names and logos belong to their respective owners.

## Unity and installed dependencies

Obtain and license the Unity Editor separately. Unity Editor and Runtime use is subject to [Unity's terms](https://unity.com/legal/terms-of-service). Unity restores packages declared in `Packages/manifest.json` and `Packages/packages-lock.json`, including ML-Agents, Inference Engine and UGUI. These packages keep their own license and notice files. The repository excludes the Editor, installed package caches, license keys and built Players. The viewer requests the installed Segoe UI font from Windows. No font file is included.
