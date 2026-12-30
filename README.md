# DualSkylineSaver

一套用于 Windows 10/11 多屏与单屏的像素风动态桌面壁纸与连通锁屏屏保（`.NET 9` 零依赖单文件）。

## 效果预览

| 动态桌面（落日都市） | 动态锁屏（星港基地） |
| :---: | :---: |
| ![动态桌面预览](docs/preview-desktop.png) | ![动态锁屏预览](docs/preview-lock.png) |

## 编译打包

环境要求：Windows x64、[.NET 9 SDK](https://dotnet.microsoft.com/)（无需外网拉取任何 NuGet 依赖）。

```powershell
dotnet publish -c Release -o publish
```

编译后在 `publish/` 下生成：
- `DualSkylineSaver.exe`：后台动态桌面与命令行入口
- `DualSkylineSaver.scr`：Windows 屏幕保护程序

## 快速使用

```powershell
# 1. 启动后台动态桌面壁纸（无托盘图标，默认内置 Ctrl + Alt + L 快捷锁屏）
.\publish\DualSkylineSaver.exe --wallpaper

# 2. 手动触发动态锁屏（唤醒时自动进入 Windows 登录锁屏）
.\Launch-DualSkylineSaver.ps1

# 3. 打开屏保设置界面（可切换主题、时钟位置、12/24小时制与动画速度）
.\publish\DualSkylineSaver.exe /c

# 4. 导出任意分辨率静态壁纸截图
.\publish\DualSkylineSaver.exe --snapshot out.png --theme sunset --time 8.5 --width 4320 --height 3840 --no-clock
```

### 设为系统屏保与开机自启
- **系统屏保**：右键 `publish\DualSkylineSaver.scr` 选择「安装」，或在 Windows「更改屏幕保护程序」中勾选「在恢复时显示登录屏幕」。
- **开机自启**：将 `DualSkylineSaver.exe --wallpaper` 添加到 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 或启动文件夹即可。
