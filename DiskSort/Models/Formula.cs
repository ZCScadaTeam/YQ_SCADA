
using ZC.Config;

namespace CurveCollect.APP.Models;

public class Formula : ConfigBase
{
    public string Name { get; set; } = null!;
    public int ID { get; set; }
    public PrintRecipe PrintFormula { get; set; } = null!;
	
    public PrintRecipe RePrintFormula { get; set; } = null!;

    /// <summary>
    /// 同步所有Name属性，确保Formula.Name、PrintRecipe.Name、CurveRecipe.ProductName保持一致
    /// </summary>
    /// <param name="newName">新的配方名称</param>
    public void SyncNames(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("配方名称不能为空", nameof(newName));
        }

        // 同步Formula的Name
        this.Name = newName;

        // 同步PrintFormula的Name
        if (this.PrintFormula != null)
        {
            this.PrintFormula.Name = newName;
        }

        // 同步RePrintFormula的Name
        if (this.RePrintFormula != null)
        {
            this.RePrintFormula.Name = newName;
        }
    }

    /// <summary>
    /// 验证所有Name属性的一致性，如不一致则自动同步
    /// </summary>
    public void ValidateAndSyncNames()
    {
        // 如果主Name为空，则不进行同步
        if (string.IsNullOrWhiteSpace(this.Name))
        {
            return;
        }

        // 检查并同步PrintFormula
        if (this.PrintFormula != null && this.PrintFormula.Name != this.Name)
        {
            this.PrintFormula.Name = this.Name;
        }

        // 检查并同步RePrintFormula
        if (this.RePrintFormula != null && this.RePrintFormula.Name != this.Name)
        {
            this.RePrintFormula.Name = this.Name;
        }
    }
}