using System;
using System.Collections.Generic;

namespace Sirloin.Loreals;

[Serializable]
public class EmployeeArrangementRequest : StoreArrangementRequest
{
    public required string[] NotInWorkList { get; set; }

    public required string[] InWorkList { get; set; }
}

[Serializable]
public class AddStep1CommitRequest : StoreArrangementRequest
{
    public required Dictionary<string, string[]> Data { get; set; }
}

[Serializable]
public class AddStep2CommitRequest : StoreArrangementRequest
{
    public required List<string> Employees { get; set; }
}