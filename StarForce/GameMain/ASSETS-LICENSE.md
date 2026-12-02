# Third-party assets — attribution

The art, audio, font and data assets under `GameMain/` originate from the
[StarForce](https://github.com/EllanJiang/StarForce) demo project
(companion demo for [GameFramework](https://github.com/EllanJiang/GameFramework)),
distributed under the **MIT License**:

> MIT License
>
> Copyright (c) 2013-2021 Jiang Yin
>
> Permission is hereby granted, free of charge, to any person obtaining a copy
> of this software and associated documentation files (the "Software"), to deal
> in the Software without restriction, including without limitation the rights
> to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
> copies of the Software, and to permit persons to whom the Software is
> furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.

## Conversions applied

Godot 4 cannot import the original Unity source formats, so the following
one-way conversions were applied (milestone M0, see `docs/DEMO-PARITY.md`):

| Original | Converted to | Tool |
|---|---|---|
| `Meshes/*.FBX` (Kaydara FBX 7.4) | `Meshes/*.glb` | Blender (headless, `export_scene.gltf`) |
| `Textures/*.tif` (LZW, 21 files) | `Textures/*.png` | ImageMagick `magick` |
| `Textures/tile_nebula_green_dff.tif` (1024x2048) | `.jpg` (quality 88) | ImageMagick — source PNG was 9.7 MB |
| `DataTables/*.txt` (UTF-16LE) | UTF-8 | `iconv` |
| `Sounds/*.wav`, `Music/*.mp3`, `UI/UISounds/*.wav`, `Fonts/MainFont.ttf` | unchanged | — |

Unity `.prefab` / `.mat` / `.unity` files are **not** converted — the entity, UI and
scene assets are rebuilt natively as Godot `.tscn` / `.tres` in milestones M3–M5.
