using ApplicationCore.Commons.Repository;

namespace ApplicationCore.Models.University;

public abstract class EntityBase : IIdentity<Guid>
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int CompareTo(Guid other) => Id.CompareTo(other);
}
