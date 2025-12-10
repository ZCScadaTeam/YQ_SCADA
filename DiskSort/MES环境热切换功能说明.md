# MES环境热切换功能说明

## 功能概述

实现了MES环境（正式环境/测试环境）的热切换功能，支持在程序运行时动态切换MES接口地址，无需重启程序。

## 功能特性

### 1. 双环境支持
- **正式环境**：`http://10.187.40.38:8022/maxwell-mes-wms`
- **测试环境**：`http://10.187.40.41:8839/maxwell-mes-wms`

### 2. 热切换
- 运行时动态切换，无需重启程序
- 切换后立即生效
- 配置自动保存到文件

### 3. 界面显示
- 主界面状态栏实时显示当前环境
- 颜色区分：
  - 正式环境：绿色 (#4CAF50)
  - 测试环境：橙色 (#FF9800)

### 4. 权限控制
- 切换环境需要管理员权限
- 防止误操作

### 5. 确认机制
- 切换前显示详细信息
- 需要用户确认才执行

## 使用方法

### 方法1：通过界面切换

1. 在主界面右下角状态栏找到"MES环境"显示区域
2. 点击"切换"按钮
3. 输入管理员密码（默认：admin）
4. 在确认对话框中查看切换信息
5. 点击"是"确认切换
6. 切换成功后会显示成功提示

### 方法2：通过配置文件切换

编辑配置文件 `Assets/Configs/AutoPackageConfig.json`：

```json
{
  "Mes": {
    "BaseUrl": "http://10.187.40.38:8022/maxwell-mes-wms",
    "TestUrl": "http://10.187.40.41:8839/maxwell-mes-wms",
    "UseTestEnvironment": false,  // false=正式环境, true=测试环境
    "Timeout": 30000,
    "RetryCount": 3,
    "RetryDelay": 1000
  }
}
```

修改 `UseTestEnvironment` 的值：
- `false`：使用正式环境
- `true`：使用测试环境

**注意**：通过配置文件修改需要重启程序才能生效。

## 技术实现

### 1. 配置类更新

**文件**：`Config/AutoPackageAppConfig.cs`

```csharp
public class MesApiConfig
{
    /// <summary>
    /// 正式环境URL
    /// </summary>
    public string BaseUrl { get; set; } = "http://10.187.40.38:8022/maxwell-mes-wms";
    
    /// <summary>
    /// 测试环境URL
    /// </summary>
    public string TestUrl { get; set; } = "http://10.187.40.41:8839/maxwell-mes-wms";
    
    /// <summary>
    /// 是否使用测试环境（true=测试环境, false=正式环境）
    /// </summary>
    public bool UseTestEnvironment { get; set; } = false;
    
    /// <summary>
    /// 获取当前激活的URL（根据UseTestEnvironment自动选择）
    /// </summary>
    public string CurrentUrl => UseTestEnvironment ? TestUrl : BaseUrl;
}
```

### 2. 环境管理器

**文件**：`Services/MES/MesEnvironmentManager.cs`

核心功能：
- 管理MES环境状态
- 执行环境切换
- 保存配置到文件
- 触发环境切换事件

主要方法：
```csharp
// 切换到指定环境
Task<bool> SwitchEnvironmentAsync(MesEnvironment environment)

// 切换到正式环境
Task<bool> SwitchToProductionAsync()

// 切换到测试环境
Task<bool> SwitchToTestAsync()

// 获取当前环境
MesEnvironment CurrentEnvironment

// 获取当前URL
string CurrentUrl
```

### 3. MES服务更新

**文件**：`Services/MES/MesInterceptionService.cs`

添加了动态更新BaseUrl的方法：
```csharp
/// <summary>
/// 更新MES服务的BaseUrl（用于环境切换）
/// </summary>
public void UpdateBaseUrl(string newBaseUrl)
{
    _logger.Info($"更新MES BaseUrl: {_client.Options.BaseUrl} -> {newBaseUrl}");
    _client.Options.BaseUrl = new Uri(newBaseUrl);
}
```

### 4. 主界面集成

**文件**：`Views/AA_Main/SortMainViewModel.cs`

添加的功能：
- MES环境状态显示
- 环境切换命令
- 环境切换事件处理
- 自动更新MES服务URL

**文件**：`Views/AA_Main/SortMainView.axaml`

UI元素：
- 环境状态显示（带颜色标识）
- 切换按钮

## 切换流程

```
用户点击切换按钮
    ↓
验证管理员权限
    ↓
显示确认对话框
    ↓
用户确认
    ↓
MesEnvironmentManager.SwitchEnvironmentAsync()
    ├─ 更新内存配置
    ├─ 保存到配置文件
    └─ 触发EnvironmentChanged事件
        ↓
SortMainViewModel.OnMesEnvironmentChanged()
    ├─ 更新界面显示
    └─ 调用MesInterceptionService.UpdateBaseUrl()
        ↓
MES服务使用新URL
```

## 配置文件示例

### 正式环境配置

```json
{
  "Mes": {
    "BaseUrl": "http://10.187.40.38:8022/maxwell-mes-wms",
    "TestUrl": "http://10.187.40.41:8839/maxwell-mes-wms",
    "UseTestEnvironment": false,
    "Timeout": 30000,
    "RetryCount": 3,
    "RetryDelay": 1000
  }
}
```

### 测试环境配置

```json
{
  "Mes": {
    "BaseUrl": "http://10.187.40.38:8022/maxwell-mes-wms",
    "TestUrl": "http://10.187.40.41:8839/maxwell-mes-wms",
    "UseTestEnvironment": true,
    "Timeout": 30000,
    "RetryCount": 3,
    "RetryDelay": 1000
  }
}
```

## 日志输出

切换环境时会输出详细日志：

```
[INFO] 开始切换MES环境: Production -> Test
[INFO] MES配置已保存到文件
[INFO] MES环境切换成功: Test (http://10.187.40.41:8839/maxwell-mes-wms)
[INFO] MES环境已切换: Production -> Test
[INFO] URL变更: http://10.187.40.38:8022/maxwell-mes-wms -> http://10.187.40.41:8839/maxwell-mes-wms
[INFO] MES环境显示已更新: 测试环境 (http://10.187.40.41:8839/maxwell-mes-wms)
[INFO] 更新MES BaseUrl: http://10.187.40.38:8022/maxwell-mes-wms -> http://10.187.40.41:8839/maxwell-mes-wms
```

## 注意事项

### 1. 权限要求
- 切换环境需要管理员权限
- 默认管理员密码：admin
- 可在系统配置中修改密码

### 2. 配置持久化
- 切换后配置自动保存到文件
- 下次启动程序会自动使用上次的环境设置
- 配置文件路径：`Assets/Configs/AutoPackageConfig.json`

### 3. 即时生效
- 切换后立即生效，无需重启程序
- 所有后续的MES接口调用都会使用新URL
- 正在进行的请求不受影响

### 4. 环境识别
- 正式环境：绿色标识
- 测试环境：橙色标识
- 状态栏实时显示当前环境

### 5. 错误处理
- 切换失败会显示错误提示
- 详细错误信息记录在日志中
- 切换失败不影响当前环境

## 扩展功能

### 添加更多环境

如需添加更多环境（如开发环境），可以：

1. 在 `MesApiConfig` 中添加新的URL属性：
```csharp
public string DevUrl { get; set; } = "http://dev-server:8022/maxwell-mes-wms";
```

2. 在 `MesEnvironment` 枚举中添加新值：
```csharp
public enum MesEnvironment
{
    Production,
    Test,
    Development  // 新增
}
```

3. 更新 `CurrentUrl` 属性的逻辑

### 自定义环境URL

可以在配置文件中直接修改URL：
```json
{
  "Mes": {
    "BaseUrl": "http://your-production-server:port/path",
    "TestUrl": "http://your-test-server:port/path",
    "UseTestEnvironment": false
  }
}
```

## 相关文件

- `Config/AutoPackageAppConfig.cs` - 配置类定义
- `Services/MES/MesEnvironmentManager.cs` - 环境管理器
- `Services/MES/MesInterceptionService.cs` - MES拦截服务
- `Views/AA_Main/SortMainViewModel.cs` - 主界面ViewModel
- `Views/AA_Main/SortMainView.axaml` - 主界面UI
- `Assets/Configs/AutoPackageConfig.json` - 配置文件

## 测试建议

### 1. 功能测试
- 测试正式环境 → 测试环境切换
- 测试测试环境 → 正式环境切换
- 验证切换后MES接口调用是否使用新URL

### 2. 权限测试
- 测试无权限时的拒绝提示
- 测试错误密码的处理

### 3. 持久化测试
- 切换环境后重启程序
- 验证是否保持上次的环境设置

### 4. 界面测试
- 验证环境状态显示是否正确
- 验证颜色标识是否正确
- 验证切换按钮是否可用

## 故障排查

### 问题1：切换后仍使用旧URL

**原因**：MES服务未正确更新BaseUrl

**解决**：
1. 查看日志确认是否调用了 `UpdateBaseUrl`
2. 检查 `MesInterceptionService` 是否正确注入
3. 重启程序

### 问题2：配置未保存

**原因**：配置文件写入失败

**解决**：
1. 检查配置文件路径是否正确
2. 检查文件是否有写入权限
3. 查看日志中的错误信息

### 问题3：界面显示不更新

**原因**：UI线程同步问题

**解决**：
1. 确认使用了 `Dispatcher.UIThread.Post`
2. 检查属性变更通知是否正确触发
3. 重启程序

## 总结

MES环境热切换功能提供了灵活的环境管理能力，支持在生产和测试环境之间快速切换，提高了开发和测试效率。通过界面操作简单直观，配置持久化确保设置不丢失，权限控制保证了操作安全性。
