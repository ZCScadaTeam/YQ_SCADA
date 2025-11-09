
namespace DiskSortMachine.APP.HttpDemo
{
    public static class UrlConstants
    {
        

        /// <summary>
        /// 上传过站数据路径 
        /// </summary>
        public const string PassStationUpload = "/mes/pcsapi/buildcontrol/passStationUpload";

        /// <summary>
        /// 进站请求路径
        /// </summary>
        public const string EntryUrl = "mes/pcsapi/buildcontrol/checkinStation";


        /// <summary>
        /// 获取工单请求路径
        /// </summary>
        public const string GetWorkOrderUrl = "mes/pcsapi/processData/getWorkOrder";


        /// <summary>
        /// 获取机种参数请求路径
        /// </summary>
        public const string GetModelParamUrl = "mes/pcsapi/processData/getWorkOrder";

        #region MES物料拆分接口

        /// <summary>
        /// 物料拆分详情添加接口
        /// POST: http://10.32.44.33:8088/api/materialcenter/anonymous/v1/MaterialSplitDetailAnonymous/add
        /// </summary>
        public const string MaterialSplitAdd = "/api/materialcenter/anonymous/v1/MaterialSplitDetailAnonymous/add";

        /// <summary>
        /// 工号检查和角色检查接口
        /// GET: http://10.32.44.33:8088/api/usercenter/anonymous/v1/AnonymousUser/usercheckandrolecheck
        /// </summary>
        public const string UserCheckAndRoleCheck = "/api/usercenter/anonymous/v1/AnonymousUser/usercheckandrolecheck";

        #endregion

    }

}
