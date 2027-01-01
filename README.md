# PCL 自动补丁 | PCL Auto Patcher

[中文](#中文) | [English](#english)

**⚠️ PCL 2.100.0 及以上版本通常不再需要本补丁。** 根据 PCL 2.100.0 的更新说明，在 PCL 登录过正版账号后，即可正常下载 MC、安装整合包。请优先更新 PCL 并登录正版账号。本补丁未在 2.100.0 上测试过。

**⚠️ PCL 2.100.0 and later normally don't need this patch.** According to the PCL 2.100.0 update notes, Minecraft downloads and modpack installs work again once you have signed in to a genuine Minecraft account in PCL. Update PCL and sign in first. This patch has not been tested on 2.100.0.

## 中文

恢复 Plain Craft Launcher 2（PCL 2）自带的 Minecraft 下载和整合包安装功能。PCL 更新后，重新运行一次即可再次打上补丁。

**保留新版 PCL 的全部功能。** 补丁直接应用于你现有的 PCL 版本，只解除下载限制，不会降级，也不会换成旧版本。

这是非官方工具，与 PCL 开发者无关。关闭下载功能是 PCL 开发者自己的决定，请不要向他们反馈打过补丁的 PCL 的问题。这里不包含任何 PCL 文件，你需要自备 PCL，并且应当拥有正版 Minecraft。

### 使用方法

1. 在 Releases 中下载 `PCL.Auto.Patcher.exe`。
2. 把它放到 `Plain Craft Launcher 2.exe` 所在的文件夹。
3. 双击运行。它会打好补丁，然后启动 PCL。

**只需运行一次。** 打好补丁后，照常直接打开 PCL 2 即可。PCL 更新后补丁会失效，届时重新运行一次本工具就能恢复下载功能。

原版 PCL 会保存在同一文件夹，文件名为 `Plain Craft Launcher 2.original-<版本>.exe.bak`。

本程序没有数字签名，并且会修改另一个程序，因此 Windows 或杀毒软件可能会发出警告。你可以查看源代码并自行编译。程序默认显示中文，加上 `--en` 可切换为英文。

### 支持的版本

已在 PCL 2.99.2.0 上测试。只要之后的版本仍用同样的方式限制下载，就可以使用。遇到无法识别的版本时，它会报错，并且不会改动 PCL。不支持 PCL 2.99.0.0。

### 命令行选项

| 选项 | 作用 |
| --- | --- |
| `--restore` | 恢复原版 PCL |
| `--no-launch` | 只打补丁，不启动 PCL |
| `--quiet` | 不显示提示窗口 |
| `--en` | 提示窗口使用英文 |

### 原理

PCL 2.99.2.0 仍然包含下载代码，但只有设置了开发者密钥才会运行。本工具只移除下载和整合包安装代码中的这项检查，不改动其他位置的开发者密钥检查、登录和更新校验。替换文件之前，会先将结果与原版进行比对。

### 编译

需要 Windows 和 .NET SDK：

```
dotnet build -c Release
```

包含 [Mono.Cecil](https://github.com/jbevain/cecil)（MIT 许可），详见 `THIRD-PARTY-NOTICES.txt`。

## English

Re-enables the built-in Minecraft download and modpack install features in Plain Craft Launcher 2 (PCL 2). After a PCL update, run it once more to apply the patch again.

**You keep all the features of the new PCL version.** The patcher works on the PCL version you already have and only removes the download block. It does not downgrade PCL or replace it with an older version.

This is an unofficial tool. It is not made or supported by the PCL developers, who chose to turn this feature off. Please don't report problems with a patched PCL to them. No PCL files are included here. You need your own copy of PCL and should own Minecraft.

### Use

1. Download `PCL.Auto.Patcher.exe` from Releases.
2. Put it in the same folder as `Plain Craft Launcher 2.exe`.
3. Run it. It patches PCL, then starts it.

**You only need to run it once.** After that, open PCL 2 directly as usual. A PCL update removes the patch, so run this tool once more after each update to get downloads back.

The original PCL is kept beside it as `Plain Craft Launcher 2.original-<version>.exe.bak`.

The program is unsigned and modifies another program, so Windows or antivirus software may warn about it. You can read the source and build it yourself.

### Supported versions

Tested with PCL 2.99.2.0. Later versions work as long as PCL blocks downloads the same way. If it finds something it doesn't recognise, it shows an error and leaves PCL unchanged. PCL 2.99.0.0 is not supported.

### Options

| Option | Effect |
| --- | --- |
| `--restore` | Put the original PCL back |
| `--no-launch` | Patch without starting PCL |
| `--quiet` | Don't show message boxes |
| `--en` | Show messages in English (Chinese is the default) |

### How it works

PCL 2.99.2.0 still contains its download code, but only runs it when a developer key is set. The patcher removes that check in the download and modpack install code only. Other developer-key checks, sign-in and update checks are left alone. The result is compared with the original before it replaces anything.

### Build

Needs the .NET SDK on Windows:

```
dotnet build -c Release
```

Includes [Mono.Cecil](https://github.com/jbevain/cecil) (MIT). See `THIRD-PARTY-NOTICES.txt`.
