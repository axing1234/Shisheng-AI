# 拾声 AI · Shisheng AI

用 TinyASR 在本地把音视频转成可校对的字幕。支持批量文件、公开视频链接、时间码编辑、文稿改写和按需下载语言模型。

**[下载 Windows 和 macOS 版本](https://github.com/axing1234/Shisheng-AI/releases/latest)** · [HTML 图文教程（下载后打开）](https://github.com/axing1234/Shisheng-AI/releases/download/v1.0.0/Shisheng-AI-1.0.0-Guide.html) · [在线阅读](docs/GUIDE.md) · [开发者网站](https://a-xing.top)

**[下载 Android 版](https://github.com/axing1234/Shisheng-AI/releases/tag/android-v1.0.0)** · [安卓 HTML 教程](https://github.com/axing1234/Shisheng-AI/releases/download/android-v1.0.0/Shisheng-Android-Guide.html) · [源码和编译说明](android/README.md)

安卓版适用于 Android 8.0 及以上、搭载 64 位 ARM 系统的手机。支持从相册分享、录音识别、字幕校对和 AI 二改。首版尚未经过真机验证。

![Windows 视频识别工作台](docs/home.png)

## 从视频到可用字幕

1. 选择本地音视频或粘贴有权处理的公开视频链接。转写使用第一条音轨。
2. 在字幕校对页修改起止时间和文字，再选 SRT、VTT 或 TXT。设置中可开启自动导出。
3. 需要润色时，把校对稿交给 AI 二改，也可以单独粘贴文本或导入字幕。

普通话、英语可自动判断。其他语言请在设置里选定模型。语音识别在本机完成，链接下载、更新和模型下载需要网络。仅主动发起 AI 改写时才将原稿和指令提交给所选接口。

## 平台

- Windows x64 使用 .NET Framework 4.8 和 WPF，完整便携包内含中英文模型。
- macOS 提供 Apple Silicon 和 Intel 通用启动包，首次启动联网准备对应运行环境。界面在本机浏览器运行。当前为实验版，尚未完成 Mac 真机验证。
- 两端均未进行商业代码签名。请从本仓库下载，核对发布文件校验值。

## 源码与构建

Windows 在源码目录运行 PowerShell 脚本 build.ps1。运行时可将同版本完整发行包 bin 里的 exe 和 gz 复制到源码 bin 中。macOS 启动包通过 Python 3 运行 package.py mac 构建。Windows 完整打包运行 python package.py win。构建输出位于 dist。详细说明见[教程](docs/GUIDE.md)。

引擎与模型来自 [TinyASR](https://github.com/dkaraush/tinyasr) 和 [Silero VAD](https://github.com/snakers4/silero-vad)。媒体工具采用 [FFmpeg](https://ffmpeg.org/) 和 [yt-dlp](https://github.com/yt-dlp/yt-dlp)，脚本运行于 [Node.js](https://nodejs.org/)。第三方组件遵循各自许可，详见 bin 目录和[来源清单](使用说明.txt)。

开发者 [阿幸](https://a-xing.top) · [问题反馈](https://github.com/axing1234/Shisheng-AI/issues)
