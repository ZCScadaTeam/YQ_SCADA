# MES物料拆分服务使用示例

## 📋 文件结构

### 已创建的文件

1. **请求DTO**
   - `DiskSort/HttpDemo/request/MaterialSplitRequestDto.cs` - 物料拆分请求数据传输对象

2. **响应DTO**
   - `DiskSort/HttpDemo/response/MaterialSplitResponseDto.cs` - 物料拆分响应数据传输对象（包含PrintConfigDto标签信息）
   - `DiskSort/HttpDemo/response/UserCheckResponseDto.cs` - 工号检查响应数据传输对象

3. **服务类**
   - `DiskSort/HttpDemo/MesMaterialSplitService.cs` - MES物料拆分服务类

4. **URL常量**
   - `DiskSort/HttpDemo/URLConstants.cs` - 更新了MES接口的URL常量

---

## 🎯 功能说明

### 1. 物料拆分接口（三种行为）

根据 `Data` 参数的不同，同一个接口可以实现三种不同的行为：

#### 行为1：获取子标签
- **参数**: `Data` 为空数组 `[]`
- **用途**: 扫描母盘码后，获取可拆分的子标签列表
- **方法**: `GetSubLabelsAsync(code, userId)`

#### 行为2：获取母标签
- **参数**: `Data` 包含 `["子标签"]`
- **用途**: 选择子标签后，获取对应的母标签信息
- **方法**: `GetMasterLabelAsync(code, userId, subLabel)`

#### 行为3：作业完成
- **参数**: `Data` 包含 `["子标签", "新母标签"]`
- **用途**: 完成拆分作业，提交子标签和新母标签
- **方法**: `CompleteJobAsync(code, userId, subLabel, newMasterLabel)`

### 2. 工号检查接口

- **用途**: 验证操作员工号和角色权限
- **方法**: `CheckUserAndRoleAsync(account, role)`

---

## 💻 使用示例

### 示例1：获取子标签

```csharp
using DiskSortMachine.APP.HttpDemo;
using ZC.IOC;

// 获取服务实例
var mesService = App.Core.IOC.Get<MesMaterialSplitService>();

// 扫描母盘二维码
string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
string userId = "EMP001"; // 操作员工号

// 获取子标签列表
var result = await mesService.GetSubLabelsAsync(masterCode, userId);

if (result.IsOk())
{
    var response = result.Data;
    if (response.Result?.PrintConfigs != null)
    {
        Console.WriteLine($"模板名称: {response.Result.TemplateName}");
        Console.WriteLine($"子标签数量: {response.Result.PrintConfigs.Count}");
        
        foreach (var config in response.Result.PrintConfigs)
        {
            Console.WriteLine($"子标签 - PN: {config.PN}, 数量: {config.Qty}, 卷号: {config.ReelNo}");
        }
    }
}
else
{
    Console.WriteLine($"获取子标签失败: {result.Message}");
}
```

### 示例2：获取母标签

```csharp
var mesService = App.Core.IOC.Get<MesMaterialSplitService>();

string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
string userId = "EMP001";
string subLabel = "CF821-04507-25251031000101"; // 选择的子标签

// 获取母标签信息
var result = await mesService.GetMasterLabelAsync(masterCode, userId, subLabel);

if (result.IsOk())
{
    var response = result.Data;
    if (response.Result?.PrintConfigs != null)
    {
        var masterConfig = response.Result.PrintConfigs.FirstOrDefault();
        if (masterConfig != null)
        {
            Console.WriteLine($"母标签 - PN: {masterConfig.PN}");
            Console.WriteLine($"剩余数量: {masterConfig.Qty}");
            Console.WriteLine($"新卷号: {masterConfig.ReelNo}");
            Console.WriteLine($"原卷号: {masterConfig.OldReelNo}");
        }
    }
}
else
{
    Console.WriteLine($"获取母标签失败: {result.Message}");
}
```

### 示例3：作业完成

```csharp
var mesService = App.Core.IOC.Get<MesMaterialSplitService>();

string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
string userId = "EMP001";
string subLabel = "CF821-04507-25251031000101";      // 子标签
string newMasterLabel = "CF821-04507-25251031000102"; // 新母标签

// 完成拆分作业
var result = await mesService.CompleteJobAsync(
    masterCode, 
    userId, 
    subLabel, 
    newMasterLabel);

if (result.IsOk())
{
    Console.WriteLine("作业完成成功！");
}
else
{
    Console.WriteLine($"作业完成失败: {result.Message}");
}
```

### 示例4：工号检查

```csharp
var mesService = App.Core.IOC.Get<MesMaterialSplitService>();

string account = "EMP001"; // 工号
string role = "物料拆分";   // 角色

// 检查工号和角色
var result = await mesService.CheckUserAndRoleAsync(account, role);

if (result.IsOk())
{
    Console.WriteLine($"工号 {account} 验证通过，具有 {role} 权限");
}
else
{
    Console.WriteLine($"工号验证失败: {result.Message}");
}
```

### 示例5：完整的拆分流程

```csharp
public class MaterialSplitWorkflow
{
    private readonly MesMaterialSplitService _mesService;

    public MaterialSplitWorkflow(MesMaterialSplitService mesService)
    {
        _mesService = mesService;
    }

    /// <summary>
    /// 完整的物料拆分流程
    /// </summary>
    public async Task<bool> ExecuteSplitWorkflowAsync(
        string masterCode, 
        string userId)
    {
        // 步骤1：检查工号
        Console.WriteLine("步骤1：验证操作员工号...");
        var checkResult = await _mesService.CheckUserAndRoleAsync(userId, "物料拆分");
        if (!checkResult.IsOk())
        {
            Console.WriteLine($"❌ 工号验证失败: {checkResult.Message}");
            return false;
        }
        Console.WriteLine("✅ 工号验证通过");

        // 步骤2：获取子标签列表
        Console.WriteLine("\n步骤2：获取子标签列表...");
        var subLabelsResult = await _mesService.GetSubLabelsAsync(masterCode, userId);
        if (!subLabelsResult.IsOk())
        {
            Console.WriteLine($"❌ 获取子标签失败: {subLabelsResult.Message}");
            return false;
        }

        var subLabels = subLabelsResult.Data.Result?.PrintConfigs;
        if (subLabels == null || subLabels.Count == 0)
        {
            Console.WriteLine("❌ 没有可用的子标签");
            return false;
        }

        Console.WriteLine($"✅ 获取到 {subLabels.Count} 个子标签:");
        foreach (var label in subLabels)
        {
            Console.WriteLine($"   - {label.ReelNo} (数量: {label.Qty})");
        }

        // 步骤3：选择第一个子标签（实际应用中应该让用户选择）
        Console.WriteLine("\n步骤3：选择子标签...");
        var selectedSubLabel = subLabels[0].ReelNo;
        Console.WriteLine($"✅ 已选择子标签: {selectedSubLabel}");

        // 步骤4：获取母标签信息
        Console.WriteLine("\n步骤4：获取母标签信息...");
        var masterLabelResult = await _mesService.GetMasterLabelAsync(
            masterCode, 
            userId, 
            selectedSubLabel);

        if (!masterLabelResult.IsOk())
        {
            Console.WriteLine($"❌ 获取母标签失败: {masterLabelResult.Message}");
            return false;
        }

        var masterLabel = masterLabelResult.Data.Result?.PrintConfigs?.FirstOrDefault();
        if (masterLabel == null)
        {
            Console.WriteLine("❌ 母标签信息为空");
            return false;
        }

        Console.WriteLine($"✅ 母标签信息:");
        Console.WriteLine($"   新卷号: {masterLabel.ReelNo}");
        Console.WriteLine($"   剩余数量: {masterLabel.Qty}");

        // 步骤5：完成作业（实际应用中应该在打印完成后调用）
        Console.WriteLine("\n步骤5：完成拆分作业...");
        var completeResult = await _mesService.CompleteJobAsync(
            masterCode,
            userId,
            selectedSubLabel,
            masterLabel.ReelNo);

        if (!completeResult.IsOk())
        {
            Console.WriteLine($"❌ 作业完成失败: {completeResult.Message}");
            return false;
        }

        Console.WriteLine("✅ 拆分作业完成！");
        return true;
    }
}
```

### 示例6：使用通用方法

```csharp
var mesService = App.Core.IOC.Get<MesMaterialSplitService>();

// 方式1：获取子标签
var request1 = new MaterialSplitRequestDto
{
    Code = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5",
    UserId = "EMP001",
    IsPrinted = 1,
    Data = new List<string>() // 空数组
};
var result1 = await mesService.MaterialSplitAsync(request1);

// 方式2：获取母标签
var request2 = new MaterialSplitRequestDto
{
    Code = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5",
    UserId = "EMP001",
    IsPrinted = 1,
    Data = new List<string> { "CF821-04507-25251031000101" } // 包含1个元素
};
var result2 = await mesService.MaterialSplitAsync(request2);

// 方式3：作业完成
var request3 = new MaterialSplitRequestDto
{
    Code = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5",
    UserId = "EMP001",
    IsPrinted = 1,
    Data = new List<string> { "CF821-04507-25251031000101", "CF821-04507-25251031000102" } // 包含2个元素
};
var result3 = await mesService.MaterialSplitAsync(request3);
```

---

## 📊 数据结构说明

### PrintConfigDto（标签信息）

```csharp
public class PrintConfigDto
{
    public string PN { get; set; }           // 料号
    public string Spec1 { get; set; }        // 规格
    public string Total { get; set; }        // 完整标签信息（管道符分隔）
    public string DateCode { get; set; }     // 日期代码
    public string ExpDateCode { get; set; }  // 到期日期代码
    public string VC { get; set; }           // 版本控制码
    public string LotNo { get; set; }        // 批号
    public string Lot { get; set; }          // 批次
    public string ReelNo { get; set; }       // 卷号（新标签）
    public string OldReelNo { get; set; }    // 原卷号（旧标签）
    public string BinCode { get; set; }      // Bin代码
    public string Xout { get; set; }         // X-Out标记
    public string MSD { get; set; }          // 湿度敏感等级
    public string Qty { get; set; }          // 数量
    public int QtyValue { get; }             // 数量的整数值（只读属性）
}
```

### 响应结构示例

**成功响应**:
```json
{
    "code": 200,
    "message": null,
    "result": {
        "printConfigs": [
            {
                "pn": "821-04507-25",
                "reelno": "CF821-04507-25251031000101",
                "qty": "3000",
                // ... 其他字段
            }
        ],
        "templateName": "REEL_DEFAULT_SPLIT.btw"
    }
}
```

**失败响应**:
```json
{
    "code": -1,
    "message": "无未开始的任务",
    "result": {
        "printConfigs": null,
        "templateName": null
    }
}
```

---

## 🔧 配置说明

### 1. 配置MES服务器地址

在 `AppConfig` 或配置文件中设置：

```json
{
  "UrlBase": "http://10.32.44.33:8088"
}
```

### 2. 注册服务（如果需要）

在IoC容器中注册服务：

```csharp
// 在服务注册处
services.AddSingleton<MesMaterialSplitService>();
```

---

## ⚠️ 注意事项

1. **网络请求异常处理**: 所有方法都会捕获异常并返回 `Result<T>` 类型，调用时务必检查 `IsOk()`

2. **日志记录**: 服务内部已集成日志记录，会自动记录请求和响应信息

3. **Data参数规则**:
   - 空数组 `[]` → 获取子标签
   - 1个元素 `["子标签"]` → 获取母标签
   - 2个元素 `["子标签", "新母标签"]` → 作业完成

4. **工号验证**: 建议在进行拆分操作前先调用工号检查接口验证权限

5. **错误处理**: 
   - `code == 200` 表示成功
   - `code == -1` 表示失败，需要查看 `message` 字段了解原因

---

## 📞 接口地址

- **物料拆分**: `POST /api/materialcenter/anonymous/v1/MaterialSplitDetailAnonymous/add`
- **工号检查**: `GET /api/usercenter/anonymous/v1/AnonymousUser/usercheckandrolecheck`

---

## 🎉 快速开始

1. **配置服务器地址** - 在 AppConfig 中设置 MES 服务器地址
2. **注册服务** - 在 IoC 容器中注册 `MesMaterialSplitService`
3. **调用方法** - 按照上述示例调用相应的方法
4. **处理结果** - 检查返回的 `Result<T>` 对象，处理成功或失败情况

祝你使用愉快！ 🚀

