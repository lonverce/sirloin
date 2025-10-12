namespace Sirloin.WorkSchedules.Steps;

public class LorealImportRequest
{
    public required string Account { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }
    
    public required string StoreId { get; set; }
    
    public required string Brand { get; set; }
}