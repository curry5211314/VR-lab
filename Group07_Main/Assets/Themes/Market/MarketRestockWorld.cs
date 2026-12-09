using System;
using System.Collections;
using UnityEngine;

public sealed class MarketRestockWorld : MonoBehaviour
{
    [Serializable]
    private sealed class Shelf
    {
        public Transform marker;
        public Material highlight;
        public Renderer[] trays;
        public Transform[] products;
        [NonSerialized] public int activeSlot = -1;
        [NonSerialized] public Vector3[] home;
        [NonSerialized] public Transform held;
        [NonSerialized] public Transform[] productParents;
        [NonSerialized] public Vector3[] productOffsets;
        [NonSerialized] public Quaternion[] productRotations;
        [NonSerialized] public Transform pickup;
        [NonSerialized] public int extended = -1;
    }

    [SerializeField] private Camera previewCamera;
    [SerializeField] private Material idleTray;
    [SerializeField] private Shelf[] shelves;
    [SerializeField] private GameObject recycleStation;

    private void Awake()
    {
        if (previewCamera != null) previewCamera.enabled = false;
        if (recycleStation != null) recycleStation.SetActive(false);
    }

    public bool HasShelfSlots(int count)
    {
        return shelves?.Length == 2 && Fits(shelves[0], count) && Fits(shelves[1], count);
    }

    private static bool Fits(Shelf shelf, int count)
    {
        return shelf != null && shelf.marker != null && shelf.highlight != null
            && shelf.trays?.Length == count && shelf.products?.Length == count
            && Array.TrueForAll(shelf.trays, tray => tray != null)
            && Array.TrueForAll(shelf.products, product => product != null);
    }

    public void AlignWithPlayer(Transform playerView)
    {
        transform.SetPositionAndRotation(playerView.position, playerView.rotation);
        for (int side = 0; side < shelves.Length; side++) InitializeShelf(shelves[side], side);
    }

    public Transform Marker(int side) => shelves[side].marker;
    public Vector3 ShelfPosition(int side, int slot) => shelves[side].trays[slot].bounds.center;

    public void SetShelfTarget(int side, int slot)
    {
        Shelf shelf = shelves[side];
        if (shelf.activeSlot == slot) return;

        if (shelf.activeSlot >= 0) shelf.trays[shelf.activeSlot].sharedMaterial = idleTray;
        if (slot >= 0) shelf.trays[slot].sharedMaterial = shelf.highlight;
        shelf.activeSlot = slot;
    }

    private void InitializeShelf(Shelf shelf, int side)
    {
        int count = shelf.products.Length;
        shelf.home = new Vector3[count];
        shelf.productParents = new Transform[count];
        shelf.productOffsets = new Vector3[count];
        shelf.productRotations = new Quaternion[count];
        for (int i = 0; i < count; i++)
        {
            shelf.productParents[i] = shelf.products[i].parent;
            shelf.productOffsets[i] = shelf.products[i].localPosition;
            shelf.productRotations[i] = shelf.products[i].localRotation;
            shelf.home[i] = shelf.productParents[i].localPosition;
        }
        shelf.pickup = MakeContainer(side == 0 ? "左取货筐" : "右取货筐", idleTray, shelf.highlight);
    }

    public void ShowWorkPoint(int side, bool active, Vector3 contact, int step, int slot)
    {
        Shelf shelf = shelves[side];
        bool showPickup = active && step == 0;
        shelf.pickup.gameObject.SetActive(showPickup);
        if (showPickup)
        {
            shelf.pickup.position = contact + transform.forward * .032f - transform.up * .085f;
            PutInBasket(shelf, slot, contact);
        }

        if (active && step > 0)
        {
            shelf.extended = slot;
            shelf.productParents[slot].position = contact + transform.forward * .045f - transform.up * .09f;
        }
    }

    private void PutInBasket(Shelf shelf, int slot, Vector3 contact)
    {
        if (shelf.extended == slot)
        {
            shelf.productParents[slot].localPosition = shelf.home[slot];
            shelf.extended = -1;
        }
        Transform product = shelf.products[slot];
        if (product.parent != transform)
        {
            product.SetParent(transform, false);
            product.gameObject.SetActive(true);
        }
        product.SetPositionAndRotation(contact - transform.up * .056f, transform.rotation);
    }

    public void MoveHeld(int side, Vector3 position, Quaternion rotation, Vector3 forwardOffset)
    {
        Shelf shelf = shelves[side];
        Transform item = shelf.held;
        if (item == null && shelf.activeSlot >= 0) item = shelf.products[shelf.activeSlot];
        if (item == null) return;

        shelf.held = item;
        if (item.parent != transform) item.SetParent(transform, false);
        item.SetPositionAndRotation(position - transform.up * .058f + forwardOffset, rotation);
    }

    public bool MousePointsAtPickup(int side, Ray ray)
    {
        Shelf shelf = shelves[side];
        if (!shelf.pickup.gameObject.activeSelf) return false;
        Transform item = shelf.products[shelf.activeSlot];
        foreach (MeshRenderer part in item.GetComponentsInChildren<MeshRenderer>())
            if (part.bounds.IntersectRay(ray)) return true;
        return false;
    }

    public void Stock(int side, int index)
    {
        Shelf shelf = shelves[side];
        Transform product = shelf.products[index];
        Transform socket = shelf.productParents[index];
        product.SetParent(socket, false);
        product.SetLocalPositionAndRotation(shelf.productOffsets[index], shelf.productRotations[index]);
        shelf.held = null;
        shelf.extended = -1;
        StartCoroutine(RetractSocket(socket, shelf.home[index]));
    }

    private static IEnumerator RetractSocket(Transform socket, Vector3 home)
    {
        Vector3 origin = socket.localPosition;
        const float duration = .45f;
        float start = Time.unscaledTime;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            socket.localPosition = Vector3.Lerp(origin, home, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
            elapsed = Time.unscaledTime - start;
        }
        socket.localPosition = home;
    }

    public void ReturnHeld(int side) => shelves[side].held = null;

    public void LeaveVacant(int side, int slot)
    {
        Shelf shelf = shelves[side];
        Transform product = shelf.products[slot];
        Transform socket = shelf.productParents[slot];
        product.gameObject.SetActive(false);
        product.SetParent(socket, false);
        product.SetLocalPositionAndRotation(shelf.productOffsets[slot], shelf.productRotations[slot]);
        socket.localPosition = shelf.home[slot];
        shelf.held = null;
        shelf.extended = -1;
    }

    private Transform MakeContainer(string label, Material material, Material rim)
    {
        var basket = new GameObject(label).transform;
        basket.SetParent(transform, false);
        const float height = .058f;
        AddBox(basket, "筐底", new Vector3(0, 0, 0), new Vector3(.19f, .022f, .16f), material);
        AddBox(basket, "后沿", new Vector3(0, height * .5f, .078f), new Vector3(.19f, height, .018f), rim);
        for (int side = -1; side <= 1; side += 2)
            AddBox(basket, "侧沿", new Vector3(side * .089f, height * .5f, 0), new Vector3(.017f, height, .16f), rim);
        basket.gameObject.SetActive(false);
        return basket;
    }

    private static void AddBox(Transform parent, string label, Vector3 center, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = label;
        Collider collider = box.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
