using Arena.Cell;

namespace Core
{
    public interface IResourceStorage
    {
        int GetAmount(ResourceType type);
        int GetCapacity(ResourceType type);
        int GetFreeSpace(ResourceType type);
        int AddUpTo(ResourceType type, int amount);
    }
}
