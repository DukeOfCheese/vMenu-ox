using System;
using System.Collections;
using System.Linq;

using CitizenFX.Core;

using static CitizenFX.Core.Native.API;

namespace vMenuServer
{
    /// <summary>
    /// Deletes props from the Prop Sets menu when their owner asks for it or leaves, so nothing is left behind.
    /// </summary>
    public class PropSets : BaseScript
    {
        private const string OwnerStateKey = "vMenu:propOwner";

        [EventHandler("vMenu:PropSets:DeleteMine")]
        internal void DeleteMine([FromSource] Player source)
        {
            if (source != null && !MainServer.RateLimiter.IsLimited(source, "DeleteProps", 1000))
            {
                DeletePropsOf(source.Handle);
            }
        }

        [EventHandler("vMenu:PropSets:Delete")]
        internal void Delete([FromSource] Player source, int networkId)
        {
            var handle = source != null ? NetworkGetEntityFromNetworkId(networkId) : 0;
            if (handle != 0 && DoesEntityExist(handle) && IsOwnedBy(handle, source.Handle))
            {
                DeleteEntity(handle);
            }
        }

        [EventHandler("playerDropped")]
        internal void OnPlayerDropped([FromSource] Player source, string reason)
        {
            if (source != null)
            {
                DeletePropsOf(source.Handle);
            }
        }

        private static void DeletePropsOf(string playerHandle)
        {
            // Boxed as object so the call doesn't go through the dynamic binder.
            object handles = GetAllObjects();
            foreach (var entry in (handles as IEnumerable ?? new object[0]).Cast<object>().ToList())
            {
                var handle = Convert.ToInt32(entry);
                if (DoesEntityExist(handle) && IsOwnedBy(handle, playerHandle))
                {
                    DeleteEntity(handle);
                }
            }
        }

        private static bool IsOwnedBy(int handle, string playerHandle)
        {
            object owner = Entity.FromHandle(handle)?.State.Get(OwnerStateKey);
            return owner != null && owner.ToString() == playerHandle;
        }
    }
}
