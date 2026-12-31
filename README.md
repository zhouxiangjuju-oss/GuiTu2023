# 柜体绘图 GuiTu2023 · 全屋定制家具 CAD 快速绘图插件

![柜体绘图功能区](ribbon.png)

为全屋定制绘图而做的 AutoCAD 插件：衣柜、橱柜、鞋柜、书柜、酒柜等板式柜体，输入宽高快速建柜，点一下空间就贴合净空加层板、立板，门板预留、内抽挡板、顶视侧视投影、一键标注只标净空不标板厚。命令前缀 GTH，单位毫米；板件白色线条，标注和常用文字红色，侧板落地。详细功能与命令速查见 https://lab.tidysavvy.com/guitu.html

## 下载使用（不用编译）

1. 到 [Releases](https://github.com/zhouxiangjuju-oss/GuiTu2023/releases) 下载 v1.4 安装包 `GuiTu2023-v1.4-AutoCAD2023.zip` 并全部解压
2. 打开 AutoCAD，新建毫米制图纸，输入 `NETLOAD` 选择解压后 `GuiTu2023.bundle/Contents/GuiTu2023.dll`
3. 输入 `GTH` 打开面板

详细用法见仓库里的《使用说明.html》。

## 主要功能

- 建柜：输入宽高 / 逐项建柜 / 一键四视，侧板落地
- 层板分格：拾取空间或框选净空，均分层板、单块定高、均分竖板、单块立板定距
- 门板抽面：均分柜门（上下预留高度可填）、均分外抽、整柜门图
- 内抽挡板：点空间拾取净空
- 顶视侧视投影、指定横剖 / 竖剖
- 一键标注：框选结构后点选方向，只标该方向净空和总尺寸，板厚不标注

## 兼容

Windows x64 AutoCAD 2023 已实机测试，其他版本未验证（.NET Framework）。请勿将 Autodesk 程序集加入分发包。

## 从源码构建

在源码目录的 PowerShell 中运行（需要本机 .NET Framework 4.x 编译器和 AutoCAD 安装目录下的托管程序集）：

```powershell
.\make.ps1 -Tests
```

如 AutoCAD 路径不同，可传入 `-Acad` 参数。`make.ps1` 不安装或启动 AutoCAD，生成的库在 `output\GuiTu2023.dll`。

## 代码入口

- `code\Preferences.cs` 数值校验和本地 XML 保存
- `code\Layout.cs` 框架、饰板、面板均分、内抽和层板几何
- `code\Views.cs` 板件轴向投影、剖切点和四视图排布
- `code\Actions.cs` 应用入口、命令状态与取消
- `code\DrawingStore.cs` 图元、图层与文字样式创建
- `code\Tools.cs`、`Desk.cs`、`TopBar.cs`、`Workbench.cs` 命令说明、WPF 面板、功能区和宿主生命周期

## 说明

源码、界面图标、布局和示例为本项目实现。代码只引用本机开发接口，不分发 Autodesk 库、第三方插件或字体。产品名称仅用于说明兼容性。
