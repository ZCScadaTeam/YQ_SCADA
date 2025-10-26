# MessageDialog 使用说明

通用的消息提示对话框，支持自定义内容、标题和不同的消息类型风格。

## 功能特性

- ✅ 支持 4 种消息类型：信息（蓝色）、成功（绿色）、警告（橙色）、错误（红色）
- ✅ 自定义标题和内容
- ✅ 自动匹配图标和颜色
- ✅ UI 线程安全调用
- ✅ 支持长文本自动滚动
- ✅ 美观的现代化设计
- ✅ 悬停动画效果

## 快速使用

### 1. 引入命名空间

```csharp
using DiskSortMachine.APP.Views.Dialogs;
```

### 2. 基本用法

#### 信息提示（蓝色）
```csharp
await MessageDialogExtensions.ShowInfoAsync("这是一条信息提示");
await MessageDialogExtensions.ShowInfoAsync("操作完成！", "提示");
```

#### 成功提示（绿色）
```csharp
await MessageDialogExtensions.ShowSuccessAsync("保存成功！");
await MessageDialogExtensions.ShowSuccessAsync("数据已成功导入", "操作成功");
```

#### 警告提示（橙色）
```csharp
await MessageDialogExtensions.ShowWarningAsync("请注意数据格式！");
await MessageDialogExtensions.ShowWarningAsync("配置文件版本过旧", "警告");
```

#### 错误提示（红色）
```csharp
await MessageDialogExtensions.ShowErrorAsync("操作失败，请重试！");
await MessageDialogExtensions.ShowErrorAsync("数据库连接失败", "错误");
```

### 3. 自定义类型

```csharp
await MessageDialogExtensions.ShowMessageAsync(
    message: "这是自定义消息",
    title: "自定义标题",
    messageType: MessageType.Warning
);
```

### 4. 在指定窗口上显示

```csharp
// 使用扩展方法
await this.ShowMessageAsync("保存成功", "成功", MessageType.Success);

// 或者
await myWindow.ShowMessageAsync("操作完成", "提示", MessageType.Info);
```

## 消息类型说明

| 类型 | 枚举值 | 颜色 | 图标 | 适用场景 |
|------|--------|------|------|----------|
| 信息 | `MessageType.Info` | 蓝色 (#0078D4) | ℹ️ | 一般性信息提示 |
| 成功 | `MessageType.Success` | 绿色 (#28A745) | ✓ | 操作成功反馈 |
| 警告 | `MessageType.Warning` | 橙色 (#FF6B00) | ⚠️ | 需要注意的提示 |
| 错误 | `MessageType.Error` | 红色 (#DC3545) | ✕ | 错误或异常信息 |

## 完整示例

### 示例 1：保存操作反馈

```csharp
try
{
    // 执行保存操作
    SaveData();
    
    // 显示成功提示
    await MessageDialogExtensions.ShowSuccessAsync(
        "配方保存成功！\n\n文件路径：C:\\Data\\recipe.json",
        "保存成功"
    );
}
catch (Exception ex)
{
    // 显示错误提示
    await MessageDialogExtensions.ShowErrorAsync(
        $"保存失败！\n\n错误信息：{ex.Message}",
        "保存失败"
    );
}
```

### 示例 2：数据验证

```csharp
if (string.IsNullOrEmpty(userName))
{
    await MessageDialogExtensions.ShowWarningAsync(
        "用户名不能为空！",
        "输入验证"
    );
    return;
}
```

### 示例 3：在后台线程中使用

```csharp
Task.Run(async () =>
{
    // 执行耗时操作
    ProcessData();
    
    // 显示完成提示（自动在 UI 线程执行）
    await MessageDialogExtensions.ShowInfoAsync(
        "数据处理完成！",
        "处理完成"
    );
});
```

### 示例 4：PLC 连接状态提示

```csharp
// 连接成功
if (plc.IsConnected)
{
    await MessageDialogExtensions.ShowSuccessAsync(
        $"PLC 连接成功！\n\nIP: {plc.IpAddress}\nPort: {plc.Port}",
        "连接成功"
    );
}
else
{
    await MessageDialogExtensions.ShowErrorAsync(
        $"PLC 连接失败！\n\nIP: {plc.IpAddress}\n错误: {errorMessage}",
        "连接失败"
    );
}
```

## 高级用法

### 自定义 ViewModel

```csharp
var vm = new MessageDialogViewModel(
    message: "自定义消息内容",
    title: "自定义标题",
    messageType: MessageType.Warning
);

var dialog = new MessageDialog
{
    DataContext = vm
};

vm.CloseAction = () => dialog.Close();

await dialog.ShowDialog(mainWindow);
```

## 注意事项

1. **线程安全**：所有静态方法都自动在 UI 线程上执行，可以在任何线程中安全调用
2. **异常处理**：如果对话框显示失败，会输出到控制台，不会抛出异常
3. **长文本**：支持最大高度 300px 的滚动区域，适合显示长文本
4. **模态对话框**：`ShowDialog` 会阻塞父窗口，直到用户点击确定

## API 参考

### MessageDialogExtensions 静态方法

| 方法 | 参数 | 返回值 | 说明 |
|------|------|--------|------|
| `ShowInfoAsync` | message, title? | Task | 显示信息提示 |
| `ShowSuccessAsync` | message, title? | Task | 显示成功提示 |
| `ShowWarningAsync` | message, title? | Task | 显示警告提示 |
| `ShowErrorAsync` | message, title? | Task | 显示错误提示 |
| `ShowMessageAsync` | message, title?, type? | Task | 显示自定义类型消息 |

### Window 扩展方法

| 方法 | 参数 | 返回值 | 说明 |
|------|------|--------|------|
| `ShowMessageAsync` | message, title?, type? | Task | 在指定窗口上显示消息 |

## 界面预览

```
┌─────────────────────────────────────┐
│  [图标] 标题              [类型]     │
│  ─────────────────────────────────  │
│                                     │
│  消息内容文本...                     │
│  支持多行显示                        │
│                                     │
│         [ 确定 ]                    │
└─────────────────────────────────────┘
```

## 更新日志

- v1.0.0 (2025-01-26)
  - 初始版本
  - 支持 4 种消息类型
  - UI 线程安全
  - 现代化设计

