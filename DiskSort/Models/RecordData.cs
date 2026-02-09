namespace DiskSortMachine.APP.Models;

public class RecordData
{
    
    public int Id { get; set; }
    
    public string Bin { get; set; }//bin号
    
    public string BinUid { get; set; }//binUid
    
    public string PipeLine { get; set; }//线别
    
    public string Side { get; set; }//侧边
    
    public int Qty{get;set;}//原数量
    
    public int InspectQty{get;set;}//视觉数片检测数量
    
    public DateTime RecordTime{get;set;}//记录时间
    
    public bool Result { get; set; }//检测结果 OK/NG 02.
    
    public string ErrMsg { get; set; }//NG原因  (碎片/突出/数片)
    
    public string ImagePathDir { get; set; }//图片路径  单个产品所有检测图片放到一个目录下方便查看
    
}