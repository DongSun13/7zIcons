# 7zIcons

给已安装的 7-Zip 换一套图标：**压缩包文件类型图标 + 程序图标 + 工具栏图标**。
单文件 exe，双击即用，一键应用、一键还原，不需要管理员权限。附带 Linux 版（对话框界面）。

![主界面](docs/ui-preview.png)

## 效果预览

替换前后（左边是 7-Zip 自带的原图标，右边是本主题）：

![替换前后](docs/preview-before-after.png)

30 种压缩包后缀的文件类型图标：

![文件类型图标](docs/preview-icons.png)

文件管理器工具栏，7 个按钮的大小两套位图：

![工具栏](docs/preview-toolbar.png)

## 功能

- 文件类型图标：30 种压缩包后缀（7z zip rar tar gz bz2 xz zst lzma z iso cab jar war apfs squashfs split wim vhd ntfs hfs fat dmg deb rpm arj cpio lzh xar）
- 程序图标：7zFM.exe / 7zG.exe，自动生成 16/24/32/48/64/80/128/256 多尺寸
- 工具栏图标：文件管理器 7 个按钮，大小两套位图（48×36 / 24×24）
- 全可逆：文件类型图标走 HKCU 注册表覆盖，程序图标与工具栏写 exe 资源，点“还原原版”就回到出厂外观
- 自动定位 7-Zip：先读注册表里 7-Zip 记录的安装路径，再试 Program Files 等标准目录，也可手动指定
- 同一个 exe 支持命令行，方便脚本化：--apply / --restore / --refresh / --status

## 目录结构

    7zIcons\
    ├─ windows\
    │  ├─ src\        Program.cs · AssemblyInfo.cs · build-exe.ps1
    │  ├─ assets\     FileIcons(30 ico) · ToolBar(14 bmp) · ProgramIcons · Restore
    │  └─ release\    7zIcons.exe · 7zIcons-v1.0.0-win64.zip
    ├─ linux\
    │  ├─ src\        7zIcons-gui.sh · install.sh · uninstall.sh · refresh.sh · mapping.tsv
    │  ├─ assets\     icons\（240 个 PNG，8 种尺寸）· 7zIcons-gui.desktop
    │  └─ release\    MoreModern7Zip-Linux.tar.gz
    ├─ docs\          界面截图
    └─ README.md      本文件

## Windows 用法

1. 双击 windows\release\7zIcons.exe
2. 确认“7-Zip 安装位置”（自动探测，不对就点浏览）
3. 三个勾选框保持选中，点 **应用主题**
4. 资源管理器里图标没变 → 点 **刷新图标**（会重启资源管理器），或注销一次
5. 想全部撤回 → 点 **还原原版**

命令行（同一个 exe，适合批处理）：

    windows\release\7zIcons.exe --status
    windows\release\7zIcons.exe --apply
    windows\release\7zIcons.exe --restore
    windows\release\7zIcons.exe --refresh
    windows\release\7zIcons.exe --apply --path "E:\Apps\7-Zip"

退出码：0 成功 / 1 参数错误 / 2 找不到 7-Zip / 3 执行异常。
数据都在 %LOCALAPPDATA%\7zIcons\：解出的素材、改动前的图标快照、cli.log。
先点一次“还原原版”，再删掉这个目录，就等于彻底卸载本工具。

## Linux 用法（CachyOS / Arch 等）

    tar -xzf linux/release/MoreModern7Zip-Linux.tar.gz
    cd MoreModern7Zip-Linux
    chmod +x *.sh
    ./7zIcons-gui.sh

菜单四项：安装图标 / 卸载并恢复 / 刷新图标缓存 / 关于。也可以直接命令行：

    ./7zIcons-gui.sh install
    ./7zIcons-gui.sh uninstall
    ./7zIcons-gui.sh refresh

不需要 sudo，只写 ~/.local/share/icons/hicolor（所有图标主题都会回退到这里），不动系统目录。
Linux 没有“程序图标”这一层：桌面环境按 MIME 类型取图标，所以这套只处理文件关联图标。

## 它是怎么实现的

| 层次 | 做法 |
|---|---|
| 文件类型图标 | 给 18 个 7-Zip.* ProgID 写 HKCU\Software\Classes\7-Zip.扩展名\DefaultIcon，指向 exe 解出的 .ico。不动 7z.dll，所以能精确回滚 |
| 程序图标 | BeginUpdateResource / UpdateResource 重写 7zFM.exe、7zG.exe 的 RT_GROUP_ICON #1 |
| 工具栏图标 | 重写 7zFM.exe 的 RT_BITMAP #100–#106（48×36）与 #150–#156（24×24），顺序 add / extract / test / copy / move / delete / info |

两个实现细节（自己改素材会遇到）：

1. BMP 写进 PE 资源前要剥掉 14 字节 BITMAPFILEHEADER（资源需要的是 DIB）
2. #100 系列是 48×36、#150 系列是 24×24，写反了工具栏会退化成纯文字

## 自己编译（Windows）

不需要 Visual Studio，用系统自带的 C# 编译器：

    powershell -ExecutionPolicy Bypass -File .\windows\src\build-exe.ps1

脚本会把 windows\assets\ 下 62 个素材以 /resource 形式嵌进 exe，产物写到 windows\release\7zIcons.exe。
推 tag 时 GitHub Actions 也会自动构建（见 .github/workflows/build.yml）。

## 常见问题

**应用完图标没变？** 点“刷新图标”。仍不变就注销一次（图标缓存被系统锁住时，重启资源管理器也不够）。

**某些后缀显示白纸 / “选取应用”？** 该后缀的默认程序被别的软件占着（含已卸载残留，如 Bandizip）。Windows 的 UserChoice 有哈希保护，程序改不了。手动一次：右键文件 → 打开方式 → 选择其他应用 → 7-Zip File Manager → 勾“始终使用此应用”。

**.iso / .cab / .wim 没变？** 你的 7-Zip 没注册这些类型。7-Zip → 工具 → 选项 → 系统 → 勾选后，再按上一条确认。

**升级 7-Zip 后回退了？** 重新点“应用主题”。升级会覆盖 exe 资源，注册表部分不受影响。

**会不会弄坏 7-Zip？** 只替换图标和位图资源，不改代码。可用 7z.exe a test.7z 文件 加 7z.exe t test.7z 自检；出问题点“还原原版”。

**频繁重启资源管理器有问题吗？** 连续 taskkill 有时会让外壳不重建桌面宿主（桌面空白）。优先注销一次。

**Linux 上图标没变？** 执行 kbuildsycoca6 --noincremental（KDE），或在 系统设置 → 外观 → 图标 切换一次主题。查 MIME 真名用 xdg-mime query filetype 某文件，补进 src\mapping.tsv 后重跑 install.sh。

**想换别的图标？** 替换 windows\assets\FileIcons 里的 .ico（按 扩展名.ico 命名）或 assets\ToolBar 下那 14 个 bmp（尺寸必须分别是 48×36 / 24×24），重新编译；Linux 端对应的 PNG 放 linux\assets\icons。
