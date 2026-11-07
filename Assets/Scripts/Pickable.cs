using Unity.Netcode;
using UnityEngine;

public class Pickable : NetworkBehaviour
{
    public const ulong NoHolder = ulong.MaxValue;
    public string itemType = "Card";   // compatibility: which slots it physically fits
    public string itemId = "";            // identity: which exact item this is (e.g. "BrassKey")

    // Who is carrying it in their hand (NoHolder = nobody). Only the server writes this.
    public NetworkVariable<ulong> HolderId = new(NoHolder);
    public bool InHand => HolderId.Value != NoHolder;

    Rigidbody rb;
    Collider[] cols;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cols = GetComponentsInChildren<Collider>();
    }

    public override void OnNetworkSpawn()
    {
        HolderId.OnValueChanged += OnHolderChanged;
        ApplyState();   // covers late joiners
    }

    public override void OnNetworkDespawn() => HolderId.OnValueChanged -= OnHolderChanged;

    void OnHolderChanged(ulong prev, ulong next) => ApplyState();

    // Runs on every client: no colliders while held so it doesn't shove anyone
    void ApplyState()
    {
        foreach (var c in cols) c.enabled = !InHand;
    }

    // ---- SERVER ONLY ----
    public void ServerAttachToHand(NetworkObject player, Vector3 localPos)
    {
        rb.isKinematic = true;
        NetworkObject.TrySetParent(player, false);
        transform.localPosition = localPos;
        transform.localRotation = Quaternion.identity;
        HolderId.Value = player.OwnerClientId;
    }

    public void ServerAttachToSlot(NetworkObject slot, Transform snap)
    {
        rb.isKinematic = true;
        NetworkObject.TrySetParent(slot, false);
        transform.SetPositionAndRotation(snap.position, snap.rotation);
        HolderId.Value = NoHolder;
    }

    public void ServerRelease()   // e.g. holder disconnects
    {
        NetworkObject.TryRemoveParent();
        HolderId.Value = NoHolder;
        rb.isKinematic = false;
    }
}