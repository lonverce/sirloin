using System;
using System.Text.Json.Serialization;

namespace Sirloin.Arrangements;

[Serializable]
[JsonPolymorphic]
[JsonDerivedType(typeof(CreateOffItemDto), "create")]
[JsonDerivedType(typeof(DeleteOffItemDto), "delete")]
public class UpsertOffItemDto
{
    public required string Name { get; set; }
}

[Serializable]
public class CreateOffItemDto : UpsertOffItemDto
{
}

[Serializable]
public class DeleteOffItemDto : UpsertOffItemDto
{
    public required Guid Id { get; set; }
}