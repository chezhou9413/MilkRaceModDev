# 缪诺 · Muno Race

支持 RimWorld 1.7。仓库中的 [MunoRace](MunoRace) 是模组根目录，包含版本声明和加载配置。下表中的路径均相对于模组根目录。

| 需要修改的内容 | 位置 |
| --- | --- |
| 版本、依赖和加载顺序 | [About/About.xml](MunoRace/About/About.xml) 和 [LoadFolders.xml](MunoRace/LoadFolders.xml) |
| C# 工程和源码 | [Source/MunoRaceLib.slnx](MunoRace/Source/MunoRaceLib.slnx) 和 [Source/MunoRaceLib](MunoRace/Source/MunoRaceLib) |
| 服装、建筑、物品、穿梭机和武器 | [1.7/Defs/ThingDefs](MunoRace/1.7/Defs/ThingDefs) 下的对应分类 |
| 其他定义和通用补丁 | [1.7/Defs](MunoRace/1.7/Defs) 和 [1.7/Patches](MunoRace/1.7/Patches) |
| Combat Extended 补丁 | [1.7/CE/Patches](MunoRace/1.7/CE/Patches)，启用 CE 时加载 |
| 贴图、音效和翻译 | [1.7/Textures](MunoRace/1.7/Textures)、[1.7/Sounds](MunoRace/1.7/Sounds) 和 [1.7/Languages](MunoRace/1.7/Languages) |
| 着色器源码和导出清单 | [Tools/Shaders](MunoRace/Tools/Shaders) 和 [1.7/Data/RimUnity/catalog.json](MunoRace/1.7/Data/RimUnity/catalog.json) |
| 玩法和配置说明 | [Docs](MunoRace/Docs) |

## 编译

在仓库根目录运行以下命令。仅修改 C# 时，使用 .NET 10 SDK 编译解决方案。

```powershell
dotnet build MunoRace/Source/MunoRaceLib.slnx -c Release
```

修改着色器后，使用完整构建脚本重新生成辐射特效并编译程序集。

```powershell
pwsh -File MunoRace/Tools/BuildMod.ps1 -Configuration Release
```

两种方式均将程序集输出到 `MunoRace/1.7/Assemblies/MunoRaceLib.dll`。本地依赖路径见 [MunoRaceLib.csproj](MunoRace/Source/MunoRaceLib/MunoRaceLib.csproj)。
