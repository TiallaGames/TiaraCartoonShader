# GenshinCharacterShaderZhihuVer
The implementation of URP Genshin Like Character Shader used in my Zhihu Article.

https://zhuanlan.zhihu.com/p/360229590

TODO : shader and toolset upgrade.

## Alpha-cut materials

Use the alpha channel of `_BaseMap` to mask hair cards, lace, or leaves. Enable
`_EnableAlphaClipping` and tune `_Cutoff` on the material. Pixels with alpha
below the cutoff are discarded before bloom and emission change the output alpha.
When driving the material from a script, also update the local
`ENABLE_ALPHA_CLIPPING` keyword. Keep a material with the enabled variant in
your build if you need to switch it on at runtime.

The forward, outline, depth-only and shadow caster passes use the same mask.
Only the outline expands the mesh. Existing materials that relied on expanded
depth or shadows may have a narrower silhouette after this fix.

## Reproducing the coverage test

1. In a disposable Unity URP project, copy the root shader into `Assets`.
2. Copy both files from `Tests~/Editor` into `Assets/Editor`. The tilde keeps
   test assets out of normal imports.
3. Run **Tools → Tiara → Test alpha coverage** with graphics enabled. Look for
   `TIARA 8/8 coverage checks passed` in the console.

The probe reads back depth coverage from a quad with opposite blue and alpha
channels. With clipping off, both halves must write depth. With clipping on,
only the opaque right half should write depth. The test checks all four passes
separately with outline width set to zero. It does not test shadow bias or
the final composited appearance.

Tested with Unity 6000.5.3f1, URP 17.5.0 and Direct3D 11.
