namespace NailsByLeah.Api.Domain;

/// <summary>A chart shade Leyah has run out of. One row per shade; clients can't pick it while it's listed.</summary>
public class OutOfStockColor
{
    public string Color { get; set; } = "";
}
