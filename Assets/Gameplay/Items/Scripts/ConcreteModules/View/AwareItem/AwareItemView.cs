using Bus;

namespace Gameplay.Items
{
    public class AwareItemView : ItemModuleView
    {
        protected ulong GetHostId()
        {
            ItemPickup pickup = GetComponentInParent<ItemPickup>();
            
            if (pickup != null) 
                return pickup.NetworkObjectId;

            ItemCore core = GetComponentInParent<ItemCore>();
            return core != null ? core.HostId : ulong.MaxValue;
        }
    }
}