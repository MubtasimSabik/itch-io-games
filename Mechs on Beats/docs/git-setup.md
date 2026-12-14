# Git setup (one time, on the dev machine)

Run in a terminal (Git Bash or PowerShell) inside the project folder.

```
git init -b main
git lfs install
git config core.autocrlf false
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/<VERSION>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
git add .
git commit -m "chore: initial Unity 6 URP project, folder layout, CC0 animation libraries, 2D art"
git remote add origin https://github.com/<you>/neon-rhythm-brawl.git
git push -u origin main
```

Replace `<VERSION>` with the editor folder name from Unity Hub (Installs → ⚙ → Show in Explorer).
Wait until Unity has finished importing (no spinner bottom-right) before `git add`, so every new file has its `.meta`.
