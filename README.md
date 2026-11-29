<div align="center">
    <img src="Resources/Icons/ACLauncher-128.png" alt="ACLauncher logo" width="128"/>
</div>

<h1 align="center"> ACLauncher </h1>

ACLauncher 是一个面向 Windows 的《我的世界》Java 版第三方启动器，使用 C# 与 WinUI 3 开发。

它最初为「橙猫生存服务器」的玩家编写，现在作为通用启动器发布：橙猫服是默认配置的一部分，但不是使用前提。也就是说你可以只用它来安装和启动任意版本的 Minecraft，也可以把它当作进入橙猫服的便捷入口。

一些信息：

- 支持的平台：Windows 10 1809 及以上（x64）
- 界面语言：简体中文 · 许可：GPL-3.0-or-later

---

## 设计取向

ACLauncher 不试图覆盖启动器能做的所有事情。它的目标是让「装游戏 → 装模组 → 登录 → 进服」这条路径足够短，并且在这条路径上不出错。

由此产生几个具体的取舍：

- **安装即完整**。安装版本时会一次性补齐核心 JAR、依赖库（含 Natives）、资源索引与全部资源对象，结束前做一次完整性校验；缺失文件会在对话框里逐个列出并报错，而不是等到启动时才发现。
- **清楚的报错**。网络请求、文件校验、令牌状态等环节的错误都会转成中文提示写入日志页，而不是静默失败或抛出原始异常。

## 功能

### 账户

支持三类账户：

- **微软正版**：OAuth 2.0 设备码流程，令牌临近过期时会自动刷新。
- **离线**：输入玩家名即可~
- **外置登录（Yggdrasil）**：内置了 LittleSkin 源，但也可填写任意兼容 authlib-injector 协议的服务器地址。登录后可勾选记住账户与密码，账号下有多个角色时由玩家自行选择。

正版与外置账户的头像读取当前角色当前的皮肤头部。

### 游戏版本

- 支持原版与 Fabric、Quilt、Forge、NeoForge 四种模组加载器的安装。
- 安装后可自定义版本名称，默认沿用原版版本号。
- 版本卡片显示渠道标签与图标：正式版为草方块，快照为命令方块，远古版为圆石；版本文件缺失或损坏时显示红石块并标注「版本异常」。装了加载器或安装了整合包的版本，优先显示版本目录里自带的图标。
- 选择版本页支持按版本名、Minecraft 版本、加载器搜索。

### 版本管理

右键版本卡片进入，分三个标签页：

- **概览**：版本信息、模组与存档数量、占用空间、所需 Java 版本，以及打开版本 / mods / 存档目录、复制路径等操作。
- **管理**：为当前版本加装或更换模组加载器（会新建独立版本目录，不覆盖原版本），并单独设置该版本的隔离策略。
- **模组**：列出 mods 目录中的文件，可打开目录、跳转下载页或删除。未安装加载器时会提示先安装。

### 版本隔离

采用「全局默认策略 + 按版本覆盖」的模型，全局分三档：

| 策略 | 行为 |
| --- | --- |
| 智能（默认） | 装了模组加载器的版本自动隔离，原版共用 |
| 全部隔离 | 每个版本都使用 `versions/<版本>` 作为游戏目录 |
| 关闭 | 所有版本共用 `.minecraft` |

隔离后，世界、服务器列表、配置、截图、资源包、光影与日志都存放在该版本目录内；`libraries` 与 `assets` 始终共享，不会重复占用磁盘。单个版本可在版本管理页覆盖为「隔离」或「不隔离」。

### 下载

- **游戏版本**：从 Mojang 官方或 BMCLAPI 镜像获取完整版本清单，按正式版 / 快照 / 旧版分类。
- **整合包**：内置橙猫服整合包源与 Modrinth 整合包，可「安装并设为当前版本」或「仅下载源文件」。
- **模组 / 资源包 / 光影**：接入 Modrinth 搜索，可按类别、游戏版本、加载器筛选；详情页显示文件的正式版 / 测试版 / 内测版标签、大小与发布日期，并提供中文简介翻译。

### 其他

- **服务器状态**：主页显示橙猫服的在线人数、延迟、MOTD 与服务器版本。
- **每日一言**：主页副标题取自公开接口，取不到时自动隐藏。
- **在线更新**：启动时后台检查更新，也可在关于页手动检查；下载后校验 SHA-256 再静默安装。
- **网络设置**：可调下载线程数（1–16），原版下载源可在 Mojang 官方与 BMCLAPI 之间切换，源不可用时自动回退。
- **日志**：虚拟化列表，支持一键复制全部日志。未处理异常会写入程序目录的 `crash.log`。
- **主题**：暗色 / 亮色 / 跟随系统。切换后启动器会自动重启以完整应用主题。

## 系统要求

| 项目 | 要求 |
| --- | --- |
| 操作系统 | Windows 10 1809（build 17763）及以上、Windows 11 |
| 架构 | x64 |
| 运行时 | 无需预装。安装包自包含 .NET 8 运行时、Windows App SDK 运行时与 VC++ 运行库 |

## 使用

1. 在 [Releases页](https://github.com/ykchengzi/ACLauncher/releases) 下载并运行安装包 ，按需勾选桌面快捷方式、开始菜单、任务栏固定。
2. 首次启动后，在「账户」页添加账户（微软正版 / 离线 / 外置登录）。
3. 在「下载」页安装游戏版本或整合包。
4. 回到「主页」点击「启动游戏」。若已开启自动加入，启动完成后会直接进入橙猫生存服务器（当然，你可以在设置里选择是否自动加入橙猫服）。

游戏数据默认位于 `%AppData%\.minecraft`，与官方启动器共用。开启版本隔离后，各版本数据分别存放在 `versions/<版本>/` 下。

## 常见问题

**Q：微软登录时授权页显示的是 Prism Launcher？**
这其实是正常的。因为微软的Entra ID的注册需要信用卡，但是很明显我没有，所以就去找了Prism Launcher的仓库（），因此授权页显示该这个启动器。但是，不必担心，您的帐户无任何风险。

**Q：服务器状态一直显示「离线或无法连接」？**
可能是服务器抽风了，或者是网络原因，最坏的可能性就是服务器炸了...

**Q：切换主题后启动器自己关了又开？**
为了刷新所有的控件。

**Q：启动后一直停在「等待游戏窗口出现」？**
那是因为你的版本太久了，旧版通过 ```Process.MainWindowHandle``` 找窗口，而 LWJGL / GLFW 创建的窗口经常让它返回 0。目前，新版解决了这个bug，所以你为啥不升级（）

## 从源码构建

1. 安装 **.NET 8 SDK** 与 **Visual Studio 2022**（勾选「.NET 桌面开发」与「Windows 应用 SDK / WinUI」工作负载）。
2. 在仓库根目录执行：

```bash
dotnet build ACLauncher.csproj -c Release -p:Platform=x64
```

3. 产物位于：

```
bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\ACLauncher.exe
```

4. 生成安装包（需 [Inno Setup 7](https://jrsoftware.org/isinfo.php)）：

```bash
ISCC.exe Installer\ACLauncher-Setup.iss
```

## 技术实现

- **.NET 8 (LTS)** + **WinUI 3 / Windows App SDK 2.0.1**，MVVM 架构，命令使用自定义 `AsyncRelayCommand`。
- **非打包（unpackaged）自包含部署**：`WindowsPackageType=None`、`SelfContained=true`。
- 安装包由 **Inno Setup 7** 生成。
- 网络层统一使用 `SocketsHttpHandler` 并采用 **IPv4 优先建连**。国内环境下 DNS 常优先返回不可达的 IPv6 地址，直接使用默认解析会耗满连接超时；按 IPv4 优先顺序建连可以避免这类长等待。
- 游戏窗口检测通过枚举桌面顶层窗口实现，按「属于游戏进程」或「GLFW 窗口类名」识别，不使用 `Process.MainWindowHandle`——后者对 LWJGL / GLFW 创建的窗口经常返回 0。

### 目录结构

```
ACLauncher/
├── ACLauncher.csproj            # 项目文件（.NET 8 + WinUI 3，非打包自包含）
├── App.xaml / App.xaml.cs       # 应用入口、主题应用与自动重启
├── MainWindow.xaml / .cs        # 主窗口（NavigationView 导航框架）
├── Models/                      # 数据模型（账户、设置、版本 JSON、依赖库、Modrinth 索引）
├── Helpers/                     # JSON、Maven 坐标、系统信息、命令行拆分
├── Services/                    # 业务服务
│   ├── AuthService.cs           # 微软设备码登录、离线登录、账户管理
│   ├── YggdrasilService.cs      # 外置登录（authlib-injector 协议）
│   ├── SkinService.cs           # 角色皮肤头部渲染
│   ├── VersionParserService.cs  # 版本 JSON 解析与规则匹配
│   ├── VersionDownloadService.cs# 原版版本清单与下载
│   ├── LoaderService.cs         # Fabric / Quilt / Forge / NeoForge 安装
│   ├── PackInstallService.cs    # 安装编排与整合包安装
│   ├── ResourceService.cs       # 缺失文件收集与完整性校验
│   ├── VersionIsolationService.cs # 版本隔离策略与目录解析
│   ├── VersionChannelService.cs # 版本渠道识别（正式版 / 快照 / 远古 / 异常）
│   ├── VersionIconService.cs    # 版本图标解析（整合包 / 加载器 / 方块）
│   ├── ModrinthService.cs       # Modrinth 搜索与版本查询
│   ├── GameLaunchService.cs     # 启动核心（ClassPath / 参数 / 进程）
│   ├── GameWindowWatcher.cs     # 游戏窗口检测
│   ├── JavaService.cs           # Java 检测与版本读取
│   ├── JavaRuntimeService.cs    # Mojang 运行时自动下载
│   ├── ServerStatusService.cs   # 服务器状态查询（Server List Ping）
│   ├── DailyQuoteService.cs     # 主页每日一言
│   ├── UpdateService.cs         # 在线更新
│   ├── HttpFactory.cs           # 统一 HttpClient（IPv4 优先建连）
│   └── ...
├── ViewModels/                  # 视图模型（MVVM）
├── Views/                       # 页面（主页 / 账户 / 选择版本 / 下载 / 版本管理 / 网络 / 设置 / 日志 / 关于）
├── Resources/                   # 7za、VC++ 运行库、默认皮肤头像、方块与加载器图标
├── licenses/                    # 第三方许可与声明
├── Installer/                   # Inno Setup 脚本与安装资源
└── tools/LaunchTest/            # 无界面测试 harness
```

## 许可

本项目源代码采用 **GNU General Public License v3.0 或更高版本（GPL-3.0-or-later）** 授权，全文见 [`LICENSE`](LICENSE)。你可以自由使用、修改和再分发，但分发修改后的版本时必须同样开源。

### 不在许可范围内的内容

- **图像素材**：`Resources/Skins/` 下的 Steve / Alex / Ari / Efe / Kai / Makena / Noor / Sunny / Zuri 皮肤头部为 **Mojang Studios 的版权素材**，随包分发仅用于离线账户头像，不随本项目的许可证授予任何权利。
- **方块图标**：`Resources/Blocks/` 下的方块渲染图取自 **Minecraft Wiki**，包含 Mojang Studios 的方块美术素材，同样不随本项目许可证授权；同目录的 Fabric / Quilt / Forge / NeoForge 图标为各自项目的官方 logo，名称与图标归其各自所有者。
- **名称与标识**：「ACLauncher」「橙猫生存服务器」名称及 `Resources/ACLauncher.ico` 图标不作为商标授权；基于本项目代码的分支不得暗示自己由橙猫生存服务器官方发布。
- **第三方组件**：7-Zip、Java Launch Wrapper、Windows App SDK、.NET 等各自遵循其原有许可，详见 [`licenses/THIRD-PARTY-NOTICES.txt`](licenses/THIRD-PARTY-NOTICES.txt)。

### 致谢

- **Minecraft** 是 Mojang Studios 的商标，本项目与其无隶属关系。
- 感谢 **SadEPa** 制作整合包。

## 相关文档

- [更新日志](CHANGELOG.md)

## To Do List <s>（画大饼列表）</s>

- 增加更多的语言支持。
- 支持分析错误日志。
- 支持自定义主页的服务器状态查询的服务器。
- 来自橙猫服的官方整合包支持。
- 跨平台至 Linux （用其他架构尽可能的还原 Winui3）。
- 更自由的的主页。
- 版本选择列表可分类。
- 云母材质。
