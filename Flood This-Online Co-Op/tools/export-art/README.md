# export-art

Brings the original Unity game's art, music and font into the web port.

```sh
pip install -r tools/export-art/requirements.txt   # Pillow, UnityPy
python tools/export-art/export.py "E:/Unity Projects/SummaryProject"
```

It needs `ffmpeg` on the PATH (for WAV -> MP3).

What it writes, all committed so the game builds without Unity:

| Output                                        | What                                                                                                                                                                  |
| --------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `client/public/art/atlas.png`, `atlas.json`   | Every sprite, shrunk from the originals' 8x pixel art back to real pixels, trimmed, packed into one Pixi spritesheet. Each frame keeps its Unity pivot as its anchor. |
| `client/src/render/art/manifest.generated.ts` | Pixels per world unit for each frame, every sprite placed in the built Main scene, and the animations' frame order and timing.                                        |
| `client/public/art/title.jpg`, `ui/*.png`     | The title poster, and pictures for the HTML screens.                                                                                                                  |
| `client/public/audio/*.mp3`                   | The three music tracks.                                                                                                                                               |
| `client/public/fonts/PixelGame.otf`           | The original's pixel font.                                                                                                                                            |

The level layout comes from the **built** scene (`Build 2.5.zip`) rather than the scene file, because the scene file's nested transforms are easy to misread: the platforms sit under a parent offset by (0.06, -1.01).

Art by Zala Sredensek, music by Psychic Emanation, used with permission for this port.
