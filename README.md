# Unity glTFast

[![codecov](https://codecov.unity3d.com/ghe/unity/com.unity.cloud.gltfast.src/graph/badge.svg?token=Y571U2ZD7N)](https://codecov.unity3d.com/ghe/unity/com.unity.cloud.gltfast.src)

<p align="center">
<img src="./Packages/com.unity.cloud.gltfast/Documentation~/Images/unity-gltf-logos.png" alt="Unity and glTF logos side by side" />
</p>

This repository is the starting point for developing [glTFast](Packages/com.unity.cloud.gltfast/README.md). If you just want to use it, head over to the [documentation](https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@latest/) to get started.

## Develop

Start developing *glTFast* by reading the package's [development documentation](Packages/com.unity.cloud.gltfast/Documentation~/development.md).

## Content

See [Repository Structure](Packages/com.unity.cloud.gltfast/Documentation~/sources.md#repository-structure).

## Contribution

See [Contributing](Packages/com.unity.cloud.gltfast/Documentation~/contributing.md) to learn how to contact maintainers and get involved.

## License

Copyright 2023 Unity Technologies and the Unity glTFast authors

Licensed under the Apache License, Version 2.0 (the "License");
you may not use files in this repository except in compliance with the License.
You may obtain a copy of the License at

   <http://www.apache.org/licenses/LICENSE-2.0>

Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS,
WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
See the License for the specific language governing permissions and
limitations under the License.

### MPEG-I Scene Description extensions

This repository is a fork of Unity glTFast by [5G-MAG](https://www.5g-mag.com), for the
[XR Unity Player](https://github.com/5G-MAG/rt-xr-unity-player). It adds support for the MPEG-I Scene Description glTF
extensions (ISO/IEC 23090-14), contributed by InterDigital, MotionSpell and 5G-MAG.

- The files of these extensions (mostly under `Packages/com.unity.cloud.gltfast/Runtime/Scripts/Mpeg` and `Runtime/Scripts/Schema/Mpeg*`) are licensed
  under the [5G-MAG Public License v1.0](https://www.5g-mag.com/license), as stated in their headers.
- The glTFast files changed by the fork keep their Apache License 2.0 header, followed by a `Modified by …` line.
  Changes marked `//// IDCC` are subject to the InterDigital header they refer to.

## Trademarks

*Unity&reg;* is a registered trademark of [Unity Technologies][unity].

*Khronos&reg;* is a registered trademark and [glTF&trade;][gltf] is a trademark of [The Khronos Group Inc][khronos].

[gltf]: https://www.khronos.org/gltf
[khronos]: https://www.khronos.org
[unity]: https://unity.com
