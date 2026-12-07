using Bus;

namespace Gameplay.Items
{
    public class ItemModuleView : MonoBusListener
    {
        protected ItemInstance GetInstance()
        {
            ItemPickup pickup = GetComponentInParent<ItemPickup>();
            
            if (pickup != null) 
                return pickup.Instance;

            ItemCore core = GetComponentInParent<ItemCore>();
            return core != null ? core.Instance : null;
        }
        
        protected ulong GetClientId()
        {
            ItemPickup pickup = GetComponentInParent<ItemPickup>();
            
            if (pickup != null) 
                return pickup.OwnerClientId;

            ItemCore core = GetComponentInParent<ItemCore>();
            return core != null ? core.OwnerClientId : ulong.MaxValue;
        }
    }
}