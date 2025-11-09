using Newtonsoft.Json;

namespace DiskSortMachine.APP.HttpDemo.response
{
    /// <summary>
    /// 工号检查响应DTO
    /// </summary>
    public class UserCheckResponseDto
    {
        /// <summary>
        /// 状态码 (200表示成功)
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
        public object Result { get; set; }

        /// <summary>
        /// 是否成功
        /// </summary>
        [JsonIgnore]
        public bool IsSuccess => Code == 200;
    }
}

