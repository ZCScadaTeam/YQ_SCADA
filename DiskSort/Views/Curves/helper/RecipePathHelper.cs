namespace DiskSortMachine.APP.Views.Curves.Model;

public static class RecipePathHelper
{
    //获取配方目录
    public static string GetRecipeDirectory()
    {
        // 获取当前调试程序目录
        string baseDir = AppContext.BaseDirectory;
        string recipeDir = Path.Combine(baseDir, "RecipeConfig");
        if (!Directory.Exists(recipeDir))
            Directory.CreateDirectory(recipeDir);
        return recipeDir;
    }
    
    //获取配方文件路径
    public static string GetRecipeFilePath(string productName)
    {
        string safeFileName = $"{productName}.json"; // 如有需要可做字符过滤
        return Path.Combine(GetRecipeDirectory(), safeFileName);
    }
}