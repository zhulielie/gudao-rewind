# 后悔牌碎纸机 · Gudao Rewind

给 Windows 桌面放一台能反转的碎纸机。把第 38 稿周报拖进去，纸屑落下来。想起明天还要交？按一下 **后悔**，文件就回到原来的文件夹。

[下载 Windows 便携版](https://github.com/zhulielie/gudao-rewind/releases/latest/download/Gudao-Rewind-Windows.zip) · [版本记录与校验值](https://github.com/zhulielie/gudao-rewind/releases)

![九款皮肤的桌面换肤窗口](docs/caps.png)

## 第一次用

1. 解压 ZIP，双击 **后悔牌碎纸机.exe**。用普通用户身份运行，机器会出现在主屏幕右下角。当前版本未签名，也可以从源码自行编译。
2. 拖一个新建的本地文本文档到机身。松手时，文件会从原位置移入本机暂存区，仍占磁盘空间。退出再打开仍能找到它。
3. 按 **后悔** 恢复最新一件。点 **记录** 选择之前的文件，悬停看原路径。原位置有同名文件时不会覆盖。
4. 拖机身移动，右键可改皮肤、点火模式、置顶、大小和音效。

## 换一套皮肤

右键机身，选择 **更换皮肤**。悬停预览，点击选中，按 Esc 取消。重启会记住上次选择。皮肤与点火模式独立保存，换肤不影响暂存文件。网页试玩版从右上角的「换肤」进入。

保留深空蓝、珍珠白、松石绿。新增樱花汽水、午夜霓虹、胡桃木、极地冰川、熊猫团子和重工黄。

## 点火会发生什么

右键机身，打开 **点火模式**。默认保留文件，点火后也能按「后悔」还原。升级会沿用原来的点火模式。每次点火只操作当前显示的一件。

| 模式 | 点击点火后 | 怎样恢复 |
| --- | --- | --- |
| 保留文件（默认） | 文件留在暂存区 | 按后悔或打开记录 |
| 移入回收站 | 确认后先按原名放回原位置，再调用 Windows 回收站 | 右键打开系统回收站，选择还原 |
| 永久删除 | 核对原路径，在弹窗中长按 2 秒，跳过回收站删除暂存的那一份 | 程序无法撤回，提前松手可中止确认 |

永久删除是普通文件删除，不提供介质覆写或安全擦除。回收操作失败时请检查原位置、暂存记录和系统回收站。程序不会自动改用永久删除。

## 文件放在哪儿

- 暂存区位于 `%LOCALAPPDATA%\GudaoRewind\Vault`。每件文件单独存放，`原位置.txt` 保存原路径，`content.bin` 保存原文件。记录和内容均未加密。清理应用数据前请先恢复文件。
- 原目录丢失时可重建目录后按后悔。也可以在记录中打开暂存目录，将对应的 `content.bin` 复制到其他位置，再按照原名和扩展名重命名。
- 当前一次处理一个与暂存区同盘的本地普通文件。文件夹、网络盘、链接、离线占位文件不支持。同步目录中的移动可能同步到其他设备。
- 程序没有上传功能。附带的 HTML 只演示纸张动画，无法管理电脑文件。

## 从源码构建

在 Windows 10 / 11 上使用 64 位 Windows、.NET Framework 4.8、PowerShell、Python 3 和 Microsoft Edge。在仓库根目录运行以下命令。

```powershell
python -m pip install playwright
./build.ps1
```

构建脚本使用无头 Edge 加载仓库中的绘图代码，再调用系统 C# 编译器，将机身、动画、音效和图标打进一个 EXE。输出在 `release`。运行成品无需安装 Python。

默认测试只在 `checks/native/run-*` 新建样本，验证暂存、撤回、拒绝覆盖、取消和单件永久删除。要额外测试系统回收站，请运行 `./checks/native/verify.exe recycle`，它会向系统回收站发送一个名为 `Gudao-Recycle-Test-*.txt` 的临时样本。测试使用模拟确认，不会代替真人操作确认窗口。

## 项目结构与许可

- `desktop/` 包含 WPF 窗口、点火确认、文件存取、系统回收站接口和测试。
- `web/` 包含离线网页玩具、机身和纸屑绘图代码。打开 `web/index.html` 即可预览。
- `tools/native_assets.py` 用网页绘图代码构建桌面资源。

感谢 [Black Hole Bin](https://github.com/ljunnan24-hash/black-hole-bin) 和 [Singularity](https://github.com/zj077/Singularity) 提供的桌面投递与回收站交互思路。本项目独立实现。

代码使用 [MIT 许可](LICENSE)。鼓捣星球的名称和标识用于识别原项目，许可不授予商标权。发布独立改版时请更换品牌标识和名称。

---

**English** · A portable Windows desktop shredder with a reversible local stash. Drop one local file, then undo or choose an optional action. By default, files stay in the stash after you press Fire. Recycling requires confirmation. Permanent deletion requires a two-second hold and cannot be undone by the app. This is not a secure eraser.
