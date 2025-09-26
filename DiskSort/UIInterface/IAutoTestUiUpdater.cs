using DiskSortMachine.APP.Models;

namespace DiskSortMachine.APP.UIInterface;

public interface IAutoTestUiUpdater
{
    void AddSubDataSafe(SubDiskData item);
    // 可以继续添加其他 UI 更新方法
}
