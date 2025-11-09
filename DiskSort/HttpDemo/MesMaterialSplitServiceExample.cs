using DiskSortMachine.APP.HttpDemo.request;
using ZC;

namespace DiskSortMachine.APP.HttpDemo
{
    /// <summary>
    /// MES物料拆分服务使用示例
    /// </summary>
    public class MesMaterialSplitServiceExample
    {
        private readonly MesMaterialSplitService _mesService;

        public MesMaterialSplitServiceExample(MesMaterialSplitService mesService)
        {
            _mesService = mesService;
        }

        /// <summary>
        /// 示例1：简单的获取子标签
        /// </summary>
        public async Task Example1_GetSubLabelsAsync()
        {
            string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
            string userId = "EMP001";

            var result = await _mesService.GetSubLabelsAsync(masterCode, userId);

            if (result.IsOk())
            {
                var response = result.Value;
                Console.WriteLine($"✅ 成功获取子标签");
                Console.WriteLine($"模板名称: {response.Result?.TemplateName}");
                Console.WriteLine($"子标签数量: {response.Result?.PrintConfigs?.Count ?? 0}");

                if (response.Result?.PrintConfigs != null)
                {
                    foreach (var config in response.Result.PrintConfigs)
                    {
                        Console.WriteLine($"  - PN: {config.PN}, 卷号: {config.ReelNo}, 数量: {config.Qty}");
                    }
                }
            }
            else
            {
                Console.WriteLine($"❌ 获取子标签失败: {result.Message}");
            }
        }

        /// <summary>
        /// 示例2：获取母标签
        /// </summary>
        public async Task Example2_GetMasterLabelAsync()
        {
            string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
            string userId = "EMP001";
            string subLabel = "CF821-04507-25251031000101";

            var result = await _mesService.GetMasterLabelAsync(masterCode, userId, subLabel);

            if (result.IsOk())
            {
                var response = result.Value;
                var masterConfig = response.Result?.PrintConfigs?.FirstOrDefault();

                if (masterConfig != null)
                {
                    Console.WriteLine($"✅ 成功获取母标签");
                    Console.WriteLine($"PN: {masterConfig.PN}");
                    Console.WriteLine($"新卷号: {masterConfig.ReelNo}");
                    Console.WriteLine($"原卷号: {masterConfig.OldReelNo}");
                    Console.WriteLine($"剩余数量: {masterConfig.Qty}");
                }
            }
            else
            {
                Console.WriteLine($"❌ 获取母标签失败: {result.Message}");
            }
        }

        /// <summary>
        /// 示例3：完成作业
        /// </summary>
        public async Task Example3_CompleteJobAsync()
        {
            string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
            string userId = "EMP001";
            string subLabel = "CF821-04507-25251031000101";
            string newMasterLabel = "CF821-04507-25251031000102";

            var result = await _mesService.CompleteJobAsync(
                masterCode,
                userId,
                subLabel,
                newMasterLabel);

            if (result.IsOk())
            {
                Console.WriteLine($"✅ 作业完成成功！");
            }
            else
            {
                Console.WriteLine($"❌ 作业完成失败: {result.Message}");
            }
        }

        /// <summary>
        /// 示例4：检查工号
        /// </summary>
        public async Task Example4_CheckUserAsync()
        {
            string account = "EMP001";
            string role = "物料拆分";

            var result = await _mesService.CheckUserAndRoleAsync(account, role);

            if (result.IsOk())
            {
                Console.WriteLine($"✅ 工号 {account} 验证通过，具有 {role} 权限");
            }
            else
            {
                Console.WriteLine($"❌ 工号验证失败: {result.Message}");
            }
        }

        /// <summary>
        /// 示例5：完整的拆分流程
        /// </summary>
        public async Task<bool> Example5_FullWorkflowAsync(string masterCode, string userId)
        {
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("开始物料拆分流程");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

            try
            {
                // 步骤1：验证工号
                Console.WriteLine("\n【步骤1】验证操作员工号...");
                var checkResult = await _mesService.CheckUserAndRoleAsync(userId, "物料拆分");
                if (!checkResult.IsOk())
                {
                    Console.WriteLine($"❌ 工号验证失败: {checkResult.Message}");
                    return false;
                }
                Console.WriteLine("✅ 工号验证通过");

                // 步骤2：获取子标签
                Console.WriteLine("\n【步骤2】扫描母盘码，获取子标签列表...");
                Console.WriteLine($"母盘码: {masterCode}");
                var subLabelsResult = await _mesService.GetSubLabelsAsync(masterCode, userId);
                if (!subLabelsResult.IsOk())
                {
                    Console.WriteLine($"❌ 获取子标签失败: {subLabelsResult.Message}");
                    return false;
                }

                var subLabels = subLabelsResult.Value.Result?.PrintConfigs;
                if (subLabels == null || subLabels.Count == 0)
                {
                    Console.WriteLine("❌ 没有可用的子标签");
                    return false;
                }

                Console.WriteLine($"✅ 获取到 {subLabels.Count} 个子标签:");
                int index = 1;
                foreach (var label in subLabels)
                {
                    Console.WriteLine($"   {index}. 卷号: {label.ReelNo}, 数量: {label.Qty}");
                    index++;
                }

                // 步骤3：选择子标签（这里选择第一个）
                Console.WriteLine("\n【步骤3】选择子标签进行拆分...");
                var selectedSubLabel = subLabels[0];
                Console.WriteLine($"✅ 已选择: {selectedSubLabel.ReelNo} (数量: {selectedSubLabel.Qty})");

                // 步骤4：获取母标签
                Console.WriteLine("\n【步骤4】获取新母标签信息...");
                var masterLabelResult = await _mesService.GetMasterLabelAsync(
                    masterCode,
                    userId,
                    selectedSubLabel.ReelNo);

                if (!masterLabelResult.IsOk())
                {
                    Console.WriteLine($"❌ 获取母标签失败: {masterLabelResult.Message}");
                    return false;
                }

                var masterLabel = masterLabelResult.Value.Result?.PrintConfigs?.FirstOrDefault();
                if (masterLabel == null)
                {
                    Console.WriteLine("❌ 母标签信息为空");
                    return false;
                }

                Console.WriteLine($"✅ 新母标签信息:");
                Console.WriteLine($"   卷号: {masterLabel.ReelNo}");
                Console.WriteLine($"   剩余数量: {masterLabel.Qty}");
                Console.WriteLine($"   模板: {masterLabelResult.Value.Result?.TemplateName}");

                // 步骤5：打印标签（模拟）
                Console.WriteLine("\n【步骤5】打印标签...");
                Console.WriteLine($"   子标签: {selectedSubLabel.ReelNo} ({selectedSubLabel.Qty}个)");
                Console.WriteLine($"   母标签: {masterLabel.ReelNo} ({masterLabel.Qty}个)");
                Console.WriteLine("✅ 标签打印完成（模拟）");

                // 步骤6：完成作业
                Console.WriteLine("\n【步骤6】提交作业完成...");
                var completeResult = await _mesService.CompleteJobAsync(
                    masterCode,
                    userId,
                    selectedSubLabel.ReelNo,
                    masterLabel.ReelNo);

                if (!completeResult.IsOk())
                {
                    Console.WriteLine($"❌ 作业完成失败: {completeResult.Message}");
                    return false;
                }

                Console.WriteLine("✅ 作业完成成功！");

                Console.WriteLine("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                Console.WriteLine("拆分流程执行完毕！");
                Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ 流程执行异常: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 示例6：使用通用方法实现三种行为
        /// </summary>
        public async Task Example6_UseGenericMethodAsync()
        {
            string masterCode = "821-04507-25|20251031|5000|0000101010||ABCD|821-04507-25251031000097JX|||| |5";
            string userId = "EMP001";

            // 行为1：获取子标签（Data为空数组）
            Console.WriteLine("【行为1】获取子标签...");
            var request1 = new MaterialSplitRequestDto
            {
                Code = masterCode,
                UserId = userId,
                IsPrinted = 1,
                Data = new List<string>()
            };
            var result1 = await _mesService.MaterialSplitAsync(request1);
            Console.WriteLine(result1.IsOk() ? "✅ 成功" : $"❌ 失败: {result1.Message}");

            if (result1.IsOk() && result1.Value.Result?.PrintConfigs?.Count > 0)
            {
                var subLabel = result1.Value.Result.PrintConfigs[0].ReelNo;

                // 行为2：获取母标签（Data包含1个元素）
                Console.WriteLine("\n【行为2】获取母标签...");
                var request2 = new MaterialSplitRequestDto
                {
                    Code = masterCode,
                    UserId = userId,
                    IsPrinted = 1,
                    Data = new List<string> { subLabel }
                };
                var result2 = await _mesService.MaterialSplitAsync(request2);
                Console.WriteLine(result2.IsOk() ? "✅ 成功" : $"❌ 失败: {result2.Message}");

                if (result2.IsOk() && result2.Value.Result?.PrintConfigs?.Count > 0)
                {
                    var masterLabel = result2.Value.Result.PrintConfigs[0].ReelNo;

                    // 行为3：作业完成（Data包含2个元素）
                    Console.WriteLine("\n【行为3】作业完成...");
                    var request3 = new MaterialSplitRequestDto
                    {
                        Code = masterCode,
                        UserId = userId,
                        IsPrinted = 1,
                        Data = new List<string> { subLabel, masterLabel }
                    };
                    var result3 = await _mesService.MaterialSplitAsync(request3);
                    Console.WriteLine(result3.IsOk() ? "✅ 成功" : $"❌ 失败: {result3.Message}");
                }
            }
        }

        /// <summary>
        /// 示例7：错误处理
        /// </summary>
        public async Task Example7_ErrorHandlingAsync()
        {
            Console.WriteLine("【错误处理示例】");

            // 场景1：工号不存在
            Console.WriteLine("\n场景1：工号不存在");
            var result1 = await _mesService.CheckUserAndRoleAsync("INVALID_USER", "物料拆分");
            if (!result1.IsOk())
            {
                Console.WriteLine($"预期的错误: {result1.Message}");
            }

            // 场景2：无效的母盘码
            Console.WriteLine("\n场景2：无效的母盘码");
            var result2 = await _mesService.GetSubLabelsAsync("INVALID_CODE", "EMP001");
            if (!result2.IsOk())
            {
                Console.WriteLine($"预期的错误: {result2.Message}");
            }

            // 场景3：网络超时处理
            Console.WriteLine("\n场景3：网络问题处理");
            // 这个示例展示了如何处理网络异常
            try
            {
                var result3 = await _mesService.GetSubLabelsAsync("", "");
                if (!result3.IsOk())
                {
                    Console.WriteLine($"捕获的错误: {result3.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"异常处理: {ex.Message}");
            }
        }

        /// <summary>
        /// 示例8：批量处理
        /// </summary>
        public async Task Example8_BatchProcessAsync(List<string> masterCodes, string userId)
        {
            Console.WriteLine($"【批量处理】处理 {masterCodes.Count} 个母盘...\n");

            int successCount = 0;
            int failCount = 0;

            foreach (var code in masterCodes)
            {
                Console.WriteLine($"处理母盘: {code}");

                var result = await _mesService.GetSubLabelsAsync(code, userId);

                if (result.IsOk())
                {
                    var count = result.Value.Result?.PrintConfigs?.Count ?? 0;
                    Console.WriteLine($"  ✅ 成功 - 获取到 {count} 个子标签");
                    successCount++;
                }
                else
                {
                    Console.WriteLine($"  ❌ 失败 - {result.Message}");
                    failCount++;
                }

                Console.WriteLine();
            }

            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine($"批量处理完成: 成功 {successCount}, 失败 {failCount}");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }
    }
}

