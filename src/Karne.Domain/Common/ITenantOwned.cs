namespace Karne.Domain.Common;

/// <summary>Bir kuruma ait her varlık; kiracı filtresi bu arayüze uygulanır (docs/architecture.md).</summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}
