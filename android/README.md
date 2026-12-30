# 拾声 AI 安卓版

[Android 下载](https://github.com/axing1234/Shisheng-AI/releases/tag/android-v1.0.0) · [下载离线 HTML 教程](https://github.com/axing1234/Shisheng-AI/releases/download/android-v1.0.0/Shisheng-Android-Guide.html)

面向 Android 8.0 及以上的 arm64-v8a 手机。Kotlin 和 Jetpack Compose 实现界面，TinyASR 通过 Rust 静态库和 JNI 接入。语音识别在本机执行。仅链接处理、模型下载、检查更新和调用远程 AI 接口需要网络。

## 从仓库构建

在完整仓库的 android 目录执行。使用 Linux x64、JDK 17、Gradle 8.11.1、Android SDK 35、NDK 28 或更新版本、Rust stable、Git 和 Python 3。配置 ANDROID_HOME、ANDROID_NDK_HOME，运行以下命令。

~~~sh
bash native.sh
gradle :app:assembleDebug
~~~

native.sh 根据上级目录 bin/catalog.json 的提交编号取得 TinyASR 源码和模型，编译 libshisheng.so 并准备资产。完成后可在 Android Studio 中打开 android 目录。调试签名不能覆盖安装正式版。Windows 开发者可在 WSL 环境中准备原生组件。

GitHub Actions 工作流位于 .github/workflows/android.yml。推送 android 目录到 main 或手动触发时，构建并验证 APK，输出至运行记录的 android-arm64 附件。独立仓库需要自行配置 SHISHENG_STORE（别名 shisheng 的 PKCS12 文件的 Base64）和 SHISHENG_PASSWORD（密钥和容器使用相同口令）。不要将签名材料提交到仓库。发布标签使用 android-v主版本.次版本.修订号，versionCode 对应主版本乘 10000 加次版本乘 100 再加修订号。安卓发布保留桌面端 latest 指向。

## 依赖

- [TinyASR 和 TinyLID](https://github.com/dkaraush/tinyasr/tree/c2e03f26442ab2e4b9e14c3919a85eede2f86d84) 和 [Silero VAD](https://github.com/snakers4/silero-vad)
- [youtubedl-android](https://github.com/yausername/youtubedl-android) 的 library 与 ffmpeg 0.18.1，包含 yt-dlp、Python 和 FFmpeg 组件。相关代码、构建说明和许可证见上游仓库及 bin/GPL-3.txt。
- [AndroidX Compose](https://developer.android.com/compose) 和 Kotlin 协程。
