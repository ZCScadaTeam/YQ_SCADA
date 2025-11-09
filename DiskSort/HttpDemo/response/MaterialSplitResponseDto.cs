using Newtonsoft.Json;

namespace DiskSortMachine.APP.HttpDemo.response
{
    /// <summary>
    /// 物料拆分响应DTO
    /// </summary>
    public class MaterialSplitResponseDto
    {
        /// <summary>
        /// 状态码 (200表示成功, -1表示失败)
        /// </summary>
        [JsonProperty("code")]
        public int Code { get; set; }

        /// <summary>
        /// 错误码
        /// </summary>
        [JsonProperty("errorCode")]
        public double ErrorCode { get; set; }

        /// <summary>
        /// 是否有分页
        /// </summary>
        [JsonProperty("hasPage")]
        public bool HasPage { get; set; }

        /// <summary>
        /// 消息
        /// </summary>
        [JsonProperty("message")]
        public string Message { get; set; }

        /// <summary>
        /// 耗时（毫秒）
        /// </summary>
        [JsonProperty("elapsedMilliseconds")]
        public int ElapsedMilliseconds { get; set; }

        /// <summary>
        /// 结果数据
        /// </summary>
        [JsonProperty("result")]
        public MaterialSplitResultDto Result { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        [JsonIgnore]
        public bool IsSuccess => Code == 200;
    }

    /// <summary>
    /// 物料拆分结果DTO
    /// </summary>
    public class MaterialSplitResultDto
    {
        /// <summary>
        /// 打印配置列表
        /// </summary>
        [JsonProperty("printConfigs")]
        public List<PrintConfigDto> PrintConfigs { get; set; }

        /// <summary>
        /// 模板名称
        /// </summary>
        [JsonProperty("templateName")]
        public string TemplateName { get; set; }
    }

    /// <summary>
    /// 打印配置DTO - 标签信息
    /// </summary>
    public class PrintConfigDto
    {
        /// <summary>
        /// 料号 PN
        /// </summary>
        [JsonProperty("pn")]
        public string PN { get; set; }

        /// <summary>
        /// 规格1
        /// </summary>
        [JsonProperty("spec1")]
        public string Spec1 { get; set; }

        /// <summary>
        /// 完整标签信息（管道符分隔）
        /// 格式：PN|DateCode|Qty|VC|Lot|LotNo|ReelNo|OldReelNo|BinCode|Xout|?|MSD
        /// </summary>
        [JsonProperty("total")]
        public string Total { get; set; }

        /// <summary>
        /// 日期代码
        /// </summary>
        [JsonProperty("datecode")]
        public string DateCode { get; set; }

        /// <summary>
        /// 到期日期代码
        /// </summary>
        [JsonProperty("expdatecode")]
        public string ExpDateCode { get; set; }

        /// <summary>
        /// 版本控制码 VC
        /// </summary>
        [JsonProperty("vc")]
        public string VC { get; set; }

        /// <summary>
        /// 批号
        /// </summary>
        [JsonProperty("lotno")]
        public string LotNo { get; set; }

        /// <summary>
        /// 批次
        /// </summary>
        [JsonProperty("lot")]
        public string Lot { get; set; }

        /// <summary>
        /// 卷号 (新标签)
        /// </summary>
        [JsonProperty("reelno")]
        public string ReelNo { get; set; }

        /// <summary>
        /// 原卷号 (旧标签)
        /// </summary>
        [JsonProperty("oldreelno")]
        public string OldReelNo { get; set; }

        /// <summary>
        /// Bin代码
        /// </summary>
        [JsonProperty("bincode")]
        public string BinCode { get; set; }

        /// <summary>
        /// X-Out标记
        /// </summary>
        [JsonProperty("xout")]
        public string Xout { get; set; }

        /// <summary>
        /// 湿度敏感等级 MSD
        /// </summary>
        [JsonProperty("msd")]
        public string MSD { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        [JsonProperty("qty")]
        public string Qty { get; set; }

        /// <summary>
        /// 获取数量的整数值
        /// </summary>
        [JsonIgnore]
        public int QtyValue
        {
            get
            {
                if (int.TryParse(Qty, out int result))
                    return result;
                return 0;
            }
        }
    }
}

