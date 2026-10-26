using Unity.Netcode;
using UnityEngine;

public class Slot : NetworkBehaviour
{
    public string acceptedType = "";
    public Transform snapPoint;

    Pickable occupant;   // server only

    public bool ServerCanAccept(Pickable p) =>
        occupant == null && (acceptedType.Length == 0 || p.itemType == acceptedType);

    public void ServerPlace(Pickable p)
    {
        occupant = p;
        p.ServerAttachToSlot(NetworkObject, snapPoint ? snapPoint : transform);
    }

    public void ServerClear(Pickable p)
    {
        if (occupant == p) occupant = null;
    }
}
