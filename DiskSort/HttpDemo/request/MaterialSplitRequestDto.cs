using Newtonsoft.Json;

namespace DiskSortMachine.APP.HttpDemo.request
{
    /// <summary>
    /// 物料拆分请求DTO
    /// </summary>
    public class MaterialSplitRequestDto
    {
        /// <summary>
        /// 二维码大码
        /// </summary>
        [JsonProperty("Code")]
        public string Code { get; set; }

        /// <summary>
        /// 工号
        /// </summary>
        [JsonProperty("UserId")]
        public string UserId { get; set; }

        /// <summary>
        /// 是否已打印 (1表示已打印)
        /// </summary>
        [JsonProperty("IsPrinted")]
        public int IsPrinted { get; set; }

        /// <summary>
        /// 数据列表
        /// 获取子标签时为空数组[]
        /// 获取母标签时包含["子标签"]
        /// 作业完成时包含["子标签","新母标签"]
        /// </summary>
        [JsonProperty("Data")]
        public List<string> Data { get; set; }

        public MaterialSplitRequestDto()
        {
            Data = new List<string>();
            IsPrinted = 1;
        }
    }
}

