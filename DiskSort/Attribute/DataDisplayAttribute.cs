namespace DiskSortMachine.APP.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class DataDisplayAttribute : System.Attribute
{
    public string Name { get; }
    public string Address { get; }
    public string Description { get; }
    
    public string? Format { get; }

    public DataDisplayAttribute(string name, string address, string description = "",string? format = null)
    {
        Name = name;
        Address = address;
        Description = description;
        Format = format;
    }
    
    public DataDisplayAttribute(string name)
    {
        Name = name;
        Address = "";
        Description = "";
        Format = null;
    }
}
