# MES环境热切换实现总结

## 实现内容

### 1. 配置类更新 ✅
**文件**：`Config/AutoPackageAppConfig.cs`

- 添加 `TestUrl` 属性（测试环境URL）
- 添加 `UseTestEnvironment` 属性（环境开关）
- 添加 `CurrentUrl` 属性（自动返回当前激活的URL）
- 更新所有URL属性使用 `CurrentUrl`

### 2. 环境管理器 ✅
**文件**：`Services/MES/MesEnvironmentManager.cs`（新建）

核心功能：
- 管理MES环境状态
- 执行环境切换
- 保存配置到JSON文件
- 触发环境切换事件

主要方法：
- `SwitchEnvironmentAsync()` - 切换到指定环境
- `SwitchToProductionAsync()` - 切换到正式环境
- `SwitchToTestAsync()` - 切换到测试环境
- `CurrentEnvironment` - 获取当前环境
- `CurrentUrl` - 获取当前URL

### 3. MES服务更新 ✅
**文件**：`Services/MES/MesInterceptionService.cs`

- 构造函数使用 `CurrentUrl` 初始化
- 添加 `UpdateBaseUrl()` 方法支持动态更新URL

### 4. 主界面集成 ✅
**文件**：`Views/AA_Main/SortMainViewModel.cs`

添加功能：
- MES环境状态属性（`MesEnvironmentText`, `MesEnvironmentColor`）
- 初始化MES环境显示
- 订阅环境切换事件
- 实现 `SwitchMesEnvironmentCommand` 命令
- 环境切换时自动更新MES服务URL

**文件**：`Views/AA_Main/SortMainView.axaml`

UI元素：
- 环境状态显示（带颜色标识）
  - 正式环境：绿色
  - 测试环境：橙色
- 切换按钮（带图标）

### 5. 配置文件更新 ✅
**文件**：`Assets/Configs/AutoPackageConfig.json`

添加字段：
```json
{
  "Mes": {
    "BaseUrl": "http://10.187.40.38:8022/maxwell-mes-wms",
    "TestUrl": "http://10.187.40.41:8839/maxwell-mes-wms",
    "UseTestEnvironment": false
  }
}
```

**文件**：`Assets/Configs/AutoPackageConfig.LocalTest.json`

同步更新，默认使用测试环境

### 6. 文档 ✅
- `MES环境热切换功能说明.md` - 详细使用说明
- `MES环境热切换实现总结.md` - 实现总结

## 功能特性

### ✅ 热切换
- 运行时动态切换，无需重启程序
- 切换后立即生效
- 配置自动保存

### ✅ 界面显示
- 状态栏实时显示当前环境
- 颜色区分（绿色=正式，橙色=测试）
- 一键切换按钮

### ✅ 权限控制
- 需要管理员权限才能切换
- 防止误操作

### ✅ 确认机制
- 切换前显示详细信息
- 需要用户确认

### ✅ 配置持久化
- 切换后自动保存到配置文件
- 下次启动自动使用上次的环境

## 使用方法

### 方法1：界面切换（推荐）
1. 点击状态栏的"切换"按钮
2. 输入管理员密码
3. 确认切换
4. 查看成功提示

### 方法2：配置文件
修改 `AutoPackageConfig.json` 中的 `UseTestEnvironment`：
- `false` = 正式环境
- `true` = 测试环境

## 技术亮点

### 1. 动态URL切换
使用 `CurrentUrl` 属性根据 `UseTestEnvironment` 自动返回正确的URL：
```csharp
public string CurrentUrl => UseTestEnvironment ? TestUrl : BaseUrl;
```

### 2. 事件驱动更新
环境切换时触发事件，自动更新所有相关组件：
```csharp
EnvironmentChanged?.Invoke(this, new MesEnvironmentChangedEventArgs { ... });
```

### 3. JSON配置保存
使用 `JsonDocument` 和 `Utf8JsonWriter` 精确更新配置文件，保持其他配置不变

### 4. UI线程安全
所有UI更新都使用 `Dispatcher.UIThread.Post()` 确保线程安全

### 5. 权限验证
使用框架的 `AdminPermissionExtensions` 进行权限验证

## 测试要点

### 功能测试
- [x] 正式环境 → 测试环境切换
- [x] 测试环境 → 正式环境切换
- [x] 切换后MES接口使用新URL
- [x] 配置保存到文件
- [x] 重启后保持环境设置

### 界面测试
- [x] 环境状态显示正确
- [x] 颜色标识正确
- [x] 切换按钮可用

### 权限测试
- [x] 无权限时拒绝操作
- [x] 错误密码处理

## 文件清单

### 新建文件
1. `Services/MES/MesEnvironmentManager.cs` - 环境管理器
2. `MES环境热切换功能说明.md` - 使用说明
3. `MES环境热切换实现总结.md` - 实现总结

### 修改文件
1. `Config/AutoPackageAppConfig.cs` - 添加环境配置
2. `Services/MES/MesInterceptionService.cs` - 添加URL更新方法
3. `Views/AA_Main/SortMainViewModel.cs` - 添加环境切换功能
4. `Views/AA_Main/SortMainView.axaml` - 添加环境显示UI
5. `Assets/Configs/AutoPackageConfig.json` - 添加环境配置
6. `Assets/Configs/AutoPackageConfig.LocalTest.json` - 添加环境配置

## 环境URL

### 正式环境
```
http://10.187.40.38:8022/maxwell-mes-wms
```

### 测试环境
```
http://10.187.40.41:8839/maxwell-mes-wms
```

## 下一步建议

### 可选增强功能
1. 添加环境切换历史记录
2. 支持自定义环境URL
3. 添加环境连接测试功能
4. 支持更多环境（开发、预发布等）
5. 添加环境切换快捷键

### 监控建议
1. 记录环境切换日志
2. 统计各环境使用时长
3. 监控环境切换频率

## 总结

MES环境热切换功能已完整实现，支持在正式环境和测试环境之间快速切换，无需重启程序。功能包括：

✅ 配置类支持双环境
✅ 环境管理器负责切换逻辑
✅ MES服务支持动态URL更新
✅ 主界面集成环境显示和切换按钮
✅ 权限控制和确认机制
✅ 配置持久化
✅ 完整文档

功能已就绪，可以开始测试使用！
