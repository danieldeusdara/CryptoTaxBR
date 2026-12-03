namespace CryptoTaxBR.Domain.Common;

public abstract class Entity
{
    protected Entity(Guid id)
    {
        Id = Guard.Required(id, "IdRequired", "Entity id is required.");
    }

    protected Entity()
    {
    }

    public Guid Id { get; protected set; }
}
