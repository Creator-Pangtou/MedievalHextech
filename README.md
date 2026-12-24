# 海克斯大乱斗：中古尖塔拓展包

为中古尖塔的五位角色添加专属海克斯符文。[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3854671530)

当前版本为 v0.3.4，详见[更新日志](CHANGELOG.md)。当前源码包含卢登的回声与新版学者智慧系统的集成。运行时需要中古尖塔、BaseLib 和海克斯大乱斗。

## 编译

将同账号的 StS2Mod-beta 和 MedievalHextech 仓库放在同一父目录。先按主模组 README 编译 Debug 版本，再在本项目目录用 PowerShell 执行以下命令。

```powershell
dotnet build MedievalHextech.csproj -c Debug -p:DeployMod=false
```

要求 .NET 9 SDK 和 Godot 4.5.1 .NET 版。游戏路径可按主模组 README 的示例写入本项目的 local.props。主项目路径不同的情况下，另设 Sts2ModDll 指向主模组编译出的 StS2Mod.dll。游戏程序集和本机配置不入库。

配置 GodotPath 后，使用以下命令仅打包并保留本机游戏目录。

```powershell
dotnet build MedievalHextech.csproj -c Debug -p:PackageOnly=true -p:DeployMod=false
```

## 维护位置

- MedievalHextechCode/Characters 按角色和品级组织符文，Runes 提供共用逻辑，Interop 处理模组间的兼容。
- MedievalHextech/localization 存放文本。docs 存放符文设计资料。
- tools/Test-RuneRegression.ps1 使用同级 refs 下的游戏版本快照、Steam 订阅的 BaseLib 和两个项目的 Debug 构建。分别以独立 PowerShell 进程传入 -version 111 或 -version 115 执行。
