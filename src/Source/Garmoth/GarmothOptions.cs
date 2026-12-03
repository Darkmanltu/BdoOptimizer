namespace BdoOptimizer.Source.Garmoth;

public sealed class GarmothOptions
{
    public string BaseUrl { get; set; } = "https://api.garmoth.com/";
    public string Region { get; set; } = "eu";
    public string CloudflareClearance { get; set; } = "";
    public long MinStock { get; set; } = 1;
}
