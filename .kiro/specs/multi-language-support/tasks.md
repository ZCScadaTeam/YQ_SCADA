# 多语言切换功能实现任务列表

## 任务概述

本任务列表将多语言切换功能的实现分解为可执行的增量步骤。每个任务都包含明确的目标、相关需求引用和实现细节。

---

## 第一阶段：基础设施搭建

- [x] 1. 创建多语言核心类型和枚举





  - 创建`Models/Localization/Language.cs`枚举类型
  - 定义四种语言：ChineseSimplified, English, Thai, Malay
  - 为每种语言添加Description特性（语言代码）和Display特性（显示名称）
  - 创建`Models/Localization/LanguageChangedEventArgs.cs`事件参数类
  - _需求: 1.5, 5.1_

- [x] 2. 创建翻译键常量类





  - 创建`Models/Localization/TranslationKeys.cs`静态类
  - 定义嵌套静态类：Common, Navigation, Status, MesEnvironment, Language
  - 为每个类别添加常量字符串（如"Common.Save", "Navigation.MainPage"）
  - 确保键名与JSON资源文件结构一致
  - _需求: 10.2_

- [x] 3. 创建JSON资源文件





  - 在`Assets/Localization/`目录下创建四个JSON文件
  - 创建`zh-CN.json`（中文简体）
  - 创建`en-US.json`（英文）
  - 创建`th-TH.json`（泰语）
  - 创建`ms-MY.json`（马来语）
  - 每个文件包含Common, Navigation, Status, MesEnvironment, Language五个主要分类
  - 确保所有文件的键结构完全一致
  - _需求: 2.1, 2.4_

- [x] 4. 更新项目文件以包含资源文件





  - 修改`DiskSortMachine.APP.csproj`
  - 添加`<AvaloniaResource Include="Assets/Localization/**" />`
  - 确保资源文件被复制到输出目录
  - _需求: 2.4_

---

## 第二阶段：核心服务实现

- [x] 5. 实现LocalizationService核心功能





  - 创建`Services/Localization/LocalizationService.cs`
  - 实现INotifyPropertyChanged接口
  - 添加CurrentLanguage属性
  - 添加LanguageChanged事件
  - 实现资源缓存字典：`Dictionary<Language, Dictionary<string, string>>`
  - _需求: 1.1, 1.2_

- [x] 5.1 实现资源文件加载方法


  - 实现`LoadResourceFile(Language language)`私有方法
  - 使用JsonSerializer反序列化JSON文件
  - 支持嵌套JSON结构的扁平化（如{"Common": {"Save": "保存"}} → "Common.Save": "保存"）
  - 添加文件不存在和JSON格式错误的异常处理
  - 记录详细的加载日志（Info级别）
  - _需求: 2.2, 2.3, 8.1_

- [x] 5.2 实现翻译文本查询方法


  - 实现`GetString(string key, params object[] args)`公共方法
  - 从当前语言的资源字典中查找键值
  - 如果键不存在，记录警告日志并返回键名
  - 支持参数化翻译（使用string.Format）
  - 验证参数数量与占位符匹配，不匹配时记录警告
  - _需求: 1.3, 1.4, 8.2_

- [x] 5.3 实现语言切换方法


  - 实现`SwitchLanguageAsync(Language language)`公共方法
  - 使用锁机制防止并发切换
  - 调用LoadResourceFile加载新语言资源（使用缓存）
  - 更新CurrentLanguage属性
  - 触发PropertyChanged事件（通知UI更新）
  - 触发LanguageChanged事件（通知ViewModel）
  - 记录语言切换日志（Info级别）
  - _需求: 1.2, 9.2_

- [ ]* 5.4 编写LocalizationService单元测试
  - 测试加载有效资源文件
  - 测试加载不存在的资源文件（错误处理）
  - 测试GetString返回正确翻译
  - 测试GetString处理不存在的键（后备机制）
  - 测试参数化翻译
  - 测试SwitchLanguage触发事件
  - 测试资源缓存机制
  - _需求: 9.1, 9.3_

---

## 第三阶段：配置管理

- [x] 6. 实现LanguageConfigManager





  - 创建`Services/Localization/LanguageConfigManager.cs`
  - 实现`LoadLanguagePreference()`方法
  - 从`SystemConfig.json`读取Language字段
  - 如果字段不存在或无效，返回默认语言（ChineseSimplified）
  - _需求: 7.2, 7.3_

- [x] 6.1 实现配置保存方法


  - 实现`SaveLanguagePreferenceAsync(Language language)`方法
  - 读取现有的SystemConfig.json内容
  - 更新或添加Language字段
  - 保持其他配置项不变
  - 写回文件，使用异步IO
  - 添加文件IO异常处理
  - _需求: 7.1, 7.4_

- [x] 6.2 更新SystemConfigModel


  - 修改`Models/SystemConfigModel.cs`
  - 添加`Language`属性（类型为string，存储语言代码如"zh-CN"）
  - 添加默认值"zh-CN"
  - _需求: 7.4_

- [ ]* 6.3 编写LanguageConfigManager单元测试
  - 测试保存语言偏好
  - 测试读取语言偏好
  - 测试配置文件不存在时的默认行为
  - 测试配置文件损坏时的错误处理
  - 测试往返一致性（保存后读取）
  - _需求: 7.1, 7.2_

---

## 第四阶段：XAML绑定支持

- [x] 7. 实现LocalizeExtension标记扩展




  - 创建`Extensions/LocalizeExtension.cs`
  - 继承自MarkupExtension
  - 添加Key属性（string类型）
  - 实现`ProvideValue(IServiceProvider serviceProvider)`方法
  - 创建绑定到LocalizationService的Binding对象
  - 使用索引器语法绑定到翻译文本：`Source=LocalizationService.Instance, Path=[Key]`
  - _需求: 3.1, 3.4_

- [x] 7.1 在LocalizationService中实现索引器

  - 在LocalizationService中添加索引器：`public string this[string key] { get; }`
  - 索引器内部调用GetString方法
  - 确保索引器变更时触发PropertyChanged（使用Indexer[]作为属性名）
  - _需求: 3.2_

- [ ]* 7.2 编写LocalizeExtension单元测试
  - 测试ProvideValue返回正确的Binding对象
  - 测试Binding的Source和Path属性
  - 测试绑定模式为OneWay
  - _需求: 3.1_

---

## 第五阶段：ViewModel支持

- [x] 8. 创建LocalizableViewModel基类





  - 创建`ViewModels/Base/LocalizableViewModel.cs`
  - 继承自ViewModelBase
  - 注入LocalizationService依赖
  - 在构造函数中订阅LanguageChanged事件
  - 实现`GetString(string key, params object[] args)`保护方法
  - 实现虚方法`OnLanguageChanged(object? sender, LanguageChangedEventArgs e)`
  - 在Dispose方法中取消订阅事件
  - _需求: 4.1, 4.4, 4.5_

- [x] 8.1 创建LocalizedProperty特性（可选）


  - 创建`Attributes/LocalizedPropertyAttribute.cs`
  - 用于标记需要多语言支持的属性
  - 在OnLanguageChanged中自动更新标记的属性
  - _需求: 4.3_

- [ ]* 8.2 编写LocalizableViewModel单元测试
  - 测试GetString方法返回正确翻译
  - 测试OnLanguageChanged被正确调用
  - 测试Dispose时取消订阅事件
  - 测试事件订阅不会导致内存泄漏
  - _需求: 4.1, 4.5_

---

## 第六阶段：服务注册和初始化

- [x] 9. 在IOC容器中注册多语言服务





  - 修改`Program.cs`
  - 注册LocalizationService为单例
  - 注册LanguageConfigManager为单例
  - 确保LocalizationService在应用启动时初始化
  - _需求: 1.1_

- [x] 9.1 实现应用启动时的语言加载


  - 在AppCore.Initialize方法中
  - 调用LanguageConfigManager.LoadLanguagePreference()
  - 调用LocalizationService.SwitchLanguageAsync加载用户偏好的语言
  - 记录初始化日志
  - _需求: 5.5, 7.2_

---

## 第七阶段：主界面集成

- [x] 10. 更新SortMainViewModel支持多语言





  - 修改`Views/AA_Main/SortMainViewModel.cs`
  - 继承自LocalizableViewModel（而不是ViewModelBase）
  - 注入LocalizationService依赖
  - 添加CurrentLanguageName属性（用于显示当前语言名称）
  - 添加SwitchLanguageCommand命令
  - _需求: 5.1, 5.2_

- [x] 10.1 实现语言切换命令


  - 实现`SwitchLanguageCommand`的Execute方法
  - 显示语言选择对话框或菜单
  - 调用LocalizationService.SwitchLanguageAsync切换语言
  - 调用LanguageConfigManager.SaveLanguagePreferenceAsync保存偏好
  - 显示切换成功的提示消息
  - 添加异常处理和错误提示
  - _需求: 5.2, 5.3, 7.1_



- [x] 10.2 重写OnLanguageChanged方法




  - 更新CurrentLanguageName属性
  - 更新StatusMessage等动态文本属性
  - 触发所有多语言属性的PropertyChanged通知
  - _需求: 4.2_

- [x] 11. 更新SortMainView.axaml使用多语言绑定





  - 修改`Views/AA_Main/SortMainView.axaml`
  - 添加xmlns引用：`xmlns:loc="clr-namespace:DiskSortMachine.APP.Extensions"`
  - 将顶部标题文本替换为：`{loc:Localize Key=Navigation.Title}`
  - 将所有导航按钮文本替换为多语言绑定
  - 将状态栏文本替换为多语言绑定
  - _需求: 6.1, 6.2_

- [x] 11.1 添加语言切换按钮


  - 在左侧导航栏的"操作"区域添加语言切换按钮
  - 按钮图标使用`PackIconMaterial.Kind="Translate"`
  - 按钮文本绑定到`{loc:Localize Key=Language.Switch}`
  - 按钮命令绑定到`{Binding SwitchLanguageCommand}`
  - 添加当前语言显示（如"当前: 中文"）
  - _需求: 5.1, 5.4_

- [x] 11.2 创建语言选择对话框


  - 创建`Views/Dialogs/LanguageSelectionDialog.axaml`
  - 显示四种语言的选项（中文、English、ไทย、Bahasa Melayu）
  - 使用RadioButton或ListBox选择
  - 高亮显示当前语言
  - 添加确认和取消按钮
  - _需求: 5.1, 5.2_

---

## 第八阶段：其他界面适配

- [x] 12. 适配UnifiedModeView多语言





  - 修改`Views/AA_Main/UnifiedModeView.axaml`
  - 将Tab标题替换为多语言绑定
  - 将按钮文本替换为多语言绑定
  - 更新UnifiedModeViewModel继承LocalizableViewModel
  - _需求: 6.1_

- [ ] 13. 适配SystemConfigView多语言
  - 修改`Views/SystemConfig/SystemConfigPage.axaml`
  - 将所有标签和按钮文本替换为多语言绑定
  - 更新SystemConfigViewModel继承LocalizableViewModel
  - _需求: 6.1_

- [ ] 14. 适配对话框多语言
  - 修改所有对话框（ConfirmDialog, PasswordInputDialog等）
  - 将对话框标题、消息、按钮文本替换为多语言绑定
  - 更新对话框ViewModel继承LocalizableViewModel
  - _需求: 6.3_

- [ ] 15. 适配动态消息多语言
  - 在所有ViewModel中查找硬编码的消息字符串
  - 将MessageBox.ShowAsync的消息参数替换为GetString调用
  - 将日志消息替换为多语言文本（可选）
  - 支持带参数的消息格式化（如"已删除 {0} 条记录"）
  - _需求: 6.3, 6.4_

---

## 第九阶段：测试和优化

- [ ] 16. 集成测试
  - 测试完整的语言切换流程（从UI按钮到所有文本更新）
  - 测试应用启动时加载用户偏好的语言
  - 测试多个ViewModel同时响应语言切换
  - 测试XAML绑定在语言切换后自动更新
  - _需求: 3.2, 4.2_

- [ ]* 17. 属性测试
  - **属性 1: 语言切换一致性** - 验证所有UI元素同步更新
  - **属性 2: 资源键后备机制** - 验证不存在的键返回键名
  - **属性 3: 配置持久化往返** - 验证保存和读取的一致性
  - **属性 4: 资源文件加载幂等性** - 验证缓存机制
  - _需求: 9.1, 9.3_

- [ ]* 18. 性能测试
  - 测试语言切换响应时间（目标<500ms）
  - 测试翻译键查询性能（目标<1ms per query）
  - 测试内存占用（目标<10MB）
  - 使用性能分析工具识别瓶颈
  - _需求: 9.2, 9.3_

- [ ] 19. 检查点 - 确保所有测试通过
  - 确保所有测试通过，询问用户是否有问题

---

## 第十阶段：文档和部署

- [ ] 20. 完善资源文件翻译
  - 审查所有四种语言的翻译内容
  - 确保翻译准确、专业、符合当地习惯
  - 补充缺失的翻译条目
  - 统一术语翻译（如"PLC"、"MES"等专业术语）
  - _需求: 2.1_

- [ ] 21. 创建多语言使用文档
  - 编写开发者指南：如何添加新翻译文本
  - 编写开发者指南：如何添加新语言
  - 编写维护指南：如何更新现有翻译
  - 创建翻译键索引文档
  - _需求: 10.1, 10.2_

- [ ] 22. 用户验收测试
  - 邀请用户测试语言切换功能
  - 验证所有四种语言的显示效果
  - 收集用户反馈和改进建议
  - 修复发现的问题
  - _需求: 5.1, 5.2, 5.3_

- [ ] 23. 最终检查点 - 功能完成验收
  - 确保所有需求都已实现
  - 确保所有测试通过
  - 确保文档完整
  - 询问用户是否满意

---

## 任务执行说明

### 执行顺序
- 任务按照阶段顺序执行，每个阶段完成后再进入下一阶段
- 同一阶段内的任务可以并行执行（如果没有依赖关系）
- 标记为`*`的任务为可选任务（主要是测试相关）

### 依赖关系
- 第二阶段依赖第一阶段（需要类型定义和资源文件）
- 第三阶段依赖第二阶段（需要LocalizationService）
- 第四、五阶段依赖第二、三阶段（需要核心服务）
- 第六阶段依赖前面所有阶段（集成所有组件）
- 第七、八阶段依赖第六阶段（需要服务已注册）
- 第九阶段依赖第七、八阶段（需要界面已适配）
- 第十阶段依赖第九阶段（需要功能已完成）

### 验证标准
每个任务完成后应验证：
- 代码编译无错误
- 相关单元测试通过（如果有）
- 功能符合需求描述
- 日志输出正确
- 无明显性能问题

### 回滚策略
如果某个任务失败：
1. 检查错误日志和异常信息
2. 回滚到上一个稳定状态
3. 分析失败原因
4. 修复问题后重新执行
5. 如果问题复杂，可以拆分任务为更小的子任务
