# Watercolor Whistler

**Windows 10 / 11 · 浅色与暗色 · 2.1**

把 Windows Codename Whistler 时期的 Watercolor 配色带到现代 Windows。两套主题沿用蓝紫光晕和右侧暖光，桌面图标采用经典四色旗与显像管显示器。常规主题使用系统自带的 Aero 样式，无需主题补丁。

![浅色和暗色壁纸、桌面图标、指针及可选的开始按钮](docs/preview.png)

## 下载与安装

| 文件 | 用途 |
| --- | --- |
| [Watercolor-Win10-11.zip](dist/Watercolor-Win10-11.zip?raw=1) | 主包，内含两套主题、备用安装文件和中文说明 |
| [Whistler-Start.zip](dist/Whistler-Start.zip?raw=1) | 可选的复古开始按钮，含未签名程序、C# 源码和三态按钮素材 |
| [SHA256SUMS.txt](dist/SHA256SUMS.txt) | 两个发行文件的 SHA-256 校验值 |

1. 在“设置 → 个性化 → 主题”中保存正在使用的桌面搭配。
2. 解压主包，双击 `Whistler-Light.deskthemepack` 或 `Whistler-Dark.deskthemepack`。两套均可导入，之后在“主题”中切换。推荐 Windows 10 1903 及以上版本或 Windows 11。
3. 如需复古按钮，应用上面的主题后再解压可选包，运行 `WhistlerStart.exe`。右键通知区的小显示器可选择四色旗或带 Start 文字的样式，双击图标退出。

常规主题只引用本套资源，保留原有任务栏和开始菜单。每套包含 5 个桌面图标和 17 种指针。Windows 的桌面图标与指针偏好可能会阻止自动切换。另附的经典对比度配色会启用辅助功能模式，可能改变网页及应用的配色，日常使用可直接选常规版。

按钮增强仅面向主屏幕。它核对主题标识和素材，在系统按钮上绘制允许鼠标穿透的外观层。识别失败时保留系统按钮，换到其他主题时隐藏并在持续不匹配后退出。程序不会设置开机启动、替换系统文件或写入注册表。

[常规主题说明](docs/theme-guide.txt) · [增强程序说明](docs/start-guide.txt) · [实测范围与适配报告](docs/display-compatibility.md)

## 2.1 的缩放改进

补齐 225% 下的 72 像素指针，以及其他缩放档位的静态指针和图标尺寸。加入 175% 下的 56 像素动画指针。2.1 沿用 2.0 的主题标识，升级后重新应用新包即可。

在 Windows 11 测试环境中，28 种分辨率与 13 档缩放组成 364 组布局输入。已用 Windows 接口加载和绘制图标、指针与动画帧。开始按钮使用隔离测试窗口和模拟任务栏验证。尚未在真实 Windows 10 / 11 任务栏上逐档切换验收。

## 从源码构建

在 Windows 上安装 Python 3.10 或更新版本。构建脚本使用 Python 标准库、系统的 .NET Framework 编译器和 Windows 自带的 MakeCAB、Expand。无需下载第三方依赖。

```powershell
py -3 build.py --check
py -3 build.py
```

第一条命令验证已发布的 ZIP 和缩放表现。第二条命令在临时目录内编译、打包和测试，全部通过后更新 `dist/` 及 `docs/` 中的预览与 CSV。构建不会应用桌面主题。窗口测试仅在没有真实资源管理器桌面的隔离会话中运行，普通桌面会跳过这部分。

| 目录 | 内容 |
| --- | --- |
| `src/theme/` | 图标、指针、预览和按钮图集生成器 |
| `src/start/` | 按钮增强、主题识别及 DPI 布局 |
| `assets/` | 两张无方格壁纸、原版 800 × 600 壁纸 |
| `tools/` | 主题配置、CAB 打包和发行文件检查 |
| `tests/` | 布局矩阵、资源加载、主题切换及窗口测试 |

## 来源

本项目为非官方桌面主题适配。原始 XP 风格包内部标注 Watercolor Style 4.0，作者 Chris O. aka Binary。原始开始按钮位图与旧壁纸来自该风格包。Windows 名称、标志和原始素材的权利归相应权利人所有。详见[素材说明](NOTICE.md)。
