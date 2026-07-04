namespace BlazorApp.Models;

public class ChartDataset
{
    public string Label { get; set; } = string.Empty;
    public List<decimal> Data { get; set; } = [];
    public string? BorderColor { get; set; }
    public object? BackgroundColor { get; set; }
    public bool Fill { get; set; }
    public double Tension { get; set; } = 0.4;
    public int BorderWidth { get; set; } = 2;
    public int PointRadius { get; set; }
}
