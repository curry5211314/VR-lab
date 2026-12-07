using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

public sealed class MarketRestockTask : MonoBehaviour
{
    private enum Phase { Introduction, Restocking, Handoff, Recycling, Complete, Leaving }

    private sealed class Hand
    {
        public BoxCollider[] route;
        public Collider wrist;
        public int target;
        public bool gripping;
        public bool holding;
        public bool waitForRelease;
    }

    private readonly Hand[] hands = { new Hand(), new Hand() };
    private Camera playerCamera;
    private MarketRestockWorld world;
    private MarketRestockView view;
    private MarketRestockProgress restocked;
    private Func<bool, bool, Transform, BoxCollider[][]> startStage;
    private Action<int, int, int, bool> record;
    private Action returnToMenu;
    private Phase phase;
    private bool desktop;
    private int mouseHand = -1;
    private Mouse dragMouse;
    private int slotsPerSide;
    private int recycleCount;
    private float nextHint;

    public void Initialize(Camera camera, Font font, MarketRestockWorld market, int perSide, int armLength,
        Func<bool, bool, Transform, BoxCollider[][]> start, Action<int, int, int, bool> log, Action leave, Collider leftWrist, Collider rightWrist)
    {
        playerCamera = camera;
        world = market;
        slotsPerSide = perSide;
        restocked = new MarketRestockProgress(perSide);
        startStage = start;
        record = log;
        returnToMenu = leave;
#if UNITY_EDITOR
        desktop = Array.IndexOf(Environment.GetCommandLineArgs(), "-marketUseXR") < 0;
#endif
        hands[0].wrist = leftWrist;
        hands[1].wrist = rightWrist;
        view = new MarketRestockView(camera, font, world, perSide, desktop, Begin, BeginRecycling, Leave);
        view.ShowIntroduction(armLength, desktop);
        Begin();
    }

    private void Begin()
    {
        if (phase != Phase.Introduction) return;
        OpenStage(false);
    }

    private void BeginRecycling()
    {
        if (phase != Phase.Handoff) return;
        OpenStage(true);
    }

    private void OpenStage(bool recycling)
    {
        if (!desktop && !CanReadBody())
        {
            view.ShowTrackingNeeded(recycling);
            return;
        }

        phase = recycling ? Phase.Recycling : Phase.Restocking;
        BoxCollider[][] routes = startStage(recycling, desktop, world.transform);
        for (int side = 0; side < hands.Length; side++)
        {
            Hand hand = hands[side];
            if (hand.route != null) Destroy(hand.route[0].transform.parent.gameObject);
            hand.route = routes[side];
            hand.target = 0;
            hand.holding = false;
            hand.gripping = false;
            hand.waitForRelease = !desktop;
            SetTarget(side, 0);
        }
        view.ShowStage(recycling);
        Hint(recycling ? "从侧边拿空盒，沿亮点向身体内侧移动。" : "先从亮起的取货筐拿一件商品。");
    }

    private bool CanReadBody()
    {
        var tracking = DoubleSpace2Csv._instance;
        return tracking != null && tracking.tf_shoulderL != null && tracking.tf_shoulderR != null
            && tracking.tf_elbowL != null && tracking.tf_elbowR != null
            && (tracking.tf_shoulderL.position - tracking.tf_shoulderR.position).sqrMagnitude > .015f
            && (tracking.tf_elbowL.position - tracking.tf_elbowR.position).sqrMagnitude > .015f
            && (tracking.tf_shoulderL.position - playerCamera.transform.position).sqrMagnitude < .65f * .65f
            && hands[0].wrist != null && hands[1].wrist != null;
    }

    private void Leave()
    {
        if (phase == Phase.Leaving) return;
        phase = Phase.Leaving;
        view.Hide();
        returnToMenu();
    }

    private void LateUpdate()
    {
        if (phase != Phase.Restocking && phase != Phase.Recycling) return;

        if (desktop) UpdateMouse();
        else
        {
            for (int side = 0; side < hands.Length; side++)
            {
                if (phase != Phase.Restocking && phase != Phase.Recycling) return;
                UpdateWrist(side);
            }
        }

        if (phase != Phase.Restocking && phase != Phase.Recycling) return;
        for (int side = 0; side < hands.Length; side++) UpdateMarker(side);
        if (Time.unscaledTime < nextHint) return;
        view.SetFeedback(desktop ? "按住商品拖动，在目的位置松开。" : "放松手臂，可休息后继续。请按左右标记操作。");
        nextHint = float.PositiveInfinity;
    }

    private void UpdateWrist(int side)
    {
        Hand hand = hands[side];
        if (hand.target < 0) return;

        Collider wrist = hand.wrist;
        if (!TryGrip(side, out bool down) || wrist == null || !wrist.enabled || !wrist.gameObject.activeInHierarchy)
        {
            InterruptHand(side);
            return;
        }

        if (hand.waitForRelease)
        {
            if (!down) hand.waitForRelease = false;
            return;
        }

        bool contact = Contact(hand.route[hand.target], wrist);
        Vector3 position = wrist.bounds.center;
        HandleGrip(side, down, contact, position, wrist.transform.rotation);
    }

    private void InterruptHand(int side)
    {
        Hand hand = hands[side];
        if (hand.target < 0) return;
        hand.waitForRelease = true;
        hand.gripping = false;
        if (!hand.holding) return;
        Drop(side);
        Hint("手部输入中断。恢复连接后，先松手再拿起物品。");
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused || (phase != Phase.Restocking && phase != Phase.Recycling)) return;
        for (int side = 0; side < hands.Length; side++) InterruptHand(side);
        mouseHand = -1;
        dragMouse = null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused || !desktop || mouseHand < 0) return;
        InterruptHand(mouseHand);
        mouseHand = -1;
        dragMouse = null;
    }

    private static bool TryGrip(int side, out bool down)
    {
        var controller = InputDevices.GetDeviceAtXRNode(side == 0 ? XRNode.LeftHand : XRNode.RightHand);
        if (controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out down)) return true;
        bool hasGripAxis = controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float grip);
        down = grip > 0.60f;
        return hasGripAxis;
    }

    private static bool Contact(Collider target, Collider wrist)
    {
        return Physics.ComputePenetration(target, target.transform.position, target.transform.rotation,
            wrist, wrist.transform.position, wrist.transform.rotation, out _, out _);
    }

    private void UpdateMouse()
    {
        Mouse mouse = dragMouse ?? Mouse.current;
        if (mouse == null || !mouse.added || !mouse.enabled)
        {
            if (mouseHand >= 0) InterruptHand(mouseHand);
            mouseHand = -1;
            dragMouse = null;
            return;
        }
        Vector2 cursor = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame && mouseHand < 0)
        {
            for (int side = 0; side < hands.Length; side++)
            {
                if (hands[side].target != 0 || !MouseHits(side, cursor)) continue;
                mouseHand = side;
                dragMouse = mouse;
                break;
            }
        }
        if (mouseHand < 0) return;

        int selected = mouseHand;
        Hand hand = hands[selected];
        Vector3 center = TargetCenter(hand.route[hand.target]);
        float depth = playerCamera.WorldToScreenPoint(center).z;
        Vector3 point = playerCamera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, depth));
        HandleGrip(selected, mouse.leftButton.isPressed, MouseHits(selected, cursor), point, world.transform.rotation);
        if (!mouse.leftButton.isPressed)
        {
            mouseHand = -1;
            dragMouse = null;
        }
    }

    private bool MouseHits(int side, Vector2 cursor)
    {
        int step = hands[side].target;
        BoxCollider target = hands[side].route[step];
        Vector3 position = playerCamera.WorldToScreenPoint(TargetCenter(target));
        float tolerance = Mathf.Max(22f, Screen.height * 0.038f);
        if (position.z > 0f && Vector2.Distance(position, cursor) <= tolerance) return true;
        return step == 0 && world.MousePointsAtPickup(side, phase == Phase.Recycling, playerCamera.ScreenPointToRay(cursor));
    }

    private void HandleGrip(int side, bool down, bool contact, Vector3 position, Quaternion rotation)
    {
        Hand hand = hands[side];
        bool pressed = down && !hand.gripping;
        bool released = !down && hand.gripping;
        hand.gripping = down;
        if (!hand.holding)
        {
            if (pressed && contact && hand.target == 0) PickUp(side, position, rotation);
            return;
        }

        world.MoveHeld(side, position, rotation, desktop ? world.transform.forward * 0.04f : Vector3.zero);
        bool recycling = phase == Phase.Recycling;
        if (released)
        {
            if (contact && (!recycling || hand.target == slotsPerSide)) Place(side);
            else Drop(side);
        }
        else if (down && contact && recycling && hand.target < slotsPerSide)
        {
            SetTarget(side, hand.target + 1);
            Hint(hand.target == slotsPerSide ? "到回收筐了，松手放入空盒。" : "保持握住，沿亮点向内转动前臂。");
        }
    }

    private void PickUp(int side, Vector3 position, Quaternion rotation)
    {
        Hand hand = hands[side];
        hand.holding = true;
        world.MoveHeld(side, position, rotation, desktop ? world.transform.forward * 0.04f : Vector3.zero);
        bool recycling = phase == Phase.Recycling;
        SetTarget(side, recycling ? 1 : NextStockSlot(side));
        Hint(recycling ? "手肘靠近身体，保持握紧，跟随亮点。" : "拿稳商品，抬臂到同编号托盘后松手。");
    }

    private void Place(int side)
    {
        Hand hand = hands[side];
        bool recycling = phase == Phase.Recycling;
        hand.holding = false;
        if (recycling)
        {
            recycleCount++;
            world.Deposit(side);
            view.RecordRecycle(recycleCount);
            SetTarget(side, -1);
            record(side, slotsPerSide, recycleCount, recycleCount == hands.Length);
            if (recycleCount == hands.Length)
            {
                phase = Phase.Complete;
                view.Hide();
                return;
            }
            Hint("空盒已入筐，请回收另一侧的空盒。");
            return;
        }

        int target = hand.target;
        if (!restocked.TryStock(side, target)) return;
        world.Stock(side, target - 1);
        view.RecordStock(side, target - 1, restocked.StockedCount);
        SetTarget(side, restocked.SideComplete(side) ? -1 : 0);
        record(side, target, restocked.StockedCount, restocked.IsComplete);
        if (restocked.IsComplete)
        {
            phase = Phase.Handoff;
            world.ShowRecyclingStation();
            view.ShowHandoff();
            return;
        }
        Hint(restocked.SideComplete(side) ? "这一侧已补齐，继续补另一侧。" : "已上架。回到取货筐拿下一件。");
    }

    private void Drop(int side)
    {
        hands[side].holding = false;
        world.ReturnHeld(side, phase == Phase.Recycling);
        SetTarget(side, 0);
        Hint("物品已放回取货筐。重新拿起后再试。");
    }

    private int NextStockSlot(int side) => restocked.StockedOnSide(side) + 1;

    private void SetTarget(int side, int index)
    {
        Hand hand = hands[side];
        if (hand.target >= 0) hand.route[hand.target].enabled = false;
        hand.target = index;
        if (index >= 0) hand.route[index].enabled = true;
        world.SetShelfTarget(side, phase == Phase.Restocking && index >= 0 ? NextStockSlot(side) - 1 : -1);
        UpdateMarker(side);
    }

    private void UpdateMarker(int side)
    {
        Hand hand = hands[side];
        bool active = hand.target >= 0;
        bool recycling = phase == Phase.Recycling;
        int index = hand.target;
        var point = active ? TargetCenter(hand.route[index]) : Vector3.zero;
        string label = index == 0 ? "取货" : recycling ? (index == slotsPerSide ? "入筐" : $"内旋 {index}") : $"货位 {index:00}";
        view.SetMarker(side, active, point, label);
        world.ShowWorkPoint(side, active, point, index, recycling, index == slotsPerSide,
            !recycling && active ? NextStockSlot(side) - 1 : 0);
    }

    private void Hint(string message)
    {
        view.SetFeedback(message);
        nextHint = Time.unscaledTime + 10f;
    }

    private static Vector3 TargetCenter(BoxCollider target) => target.transform.TransformPoint(target.center);

    private void OnDestroy()
    {
        foreach (Hand hand in hands)
        {
            if (hand.route != null && hand.route[0] != null)
                Destroy(hand.route[0].transform.parent.gameObject);
        }
        view?.Dispose();
    }
}
